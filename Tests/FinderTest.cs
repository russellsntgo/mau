using Mau.Data;
using Mau.DFA;
using Mau.Finder;
using Mau.Models;
using Mau.Services;

namespace Mau.Tests
{
    // Test 7: the Dish Finder (parser, search, ranking, saved data)
    public static class FinderTest
    {
        static int failed = 0;

        static void Check(bool ok, string name)
        {
            if (!ok)
            {
                failed++;
                Console.WriteLine("  FAILED: " + name);
            }
        }

        static SearchInput Input(string[] included, string[] excluded)
        {
            SearchInput input = new SearchInput();
            input.Included = included.ToList();
            input.Excluded = excluded.ToList();
            return input;
        }

        static List<string> Names(List<FinderResult> results)
        {
            return results.Select(r => r.Dish.Name).ToList();
        }

        public static int Run()
        {
            failed = 0;

            // ---------- parser (uses R) ----------
            Check(IngredientParser.Parse("toyo").Ingredient == "soy sauce", "toyo is soy sauce");
            Check(IngredientParser.Parse("  Soy   SAUCE  ").Ingredient == "soy sauce", "spaces and capitals");
            Check(IngredientParser.Parse("garlic.").Ingredient == "garlic", "punctuation removed");
            Check(IngredientParser.Parse("eggs").Ingredient == "egg", "plural eggs");
            Check(IngredientParser.Parse("tomatoes").Ingredient == "tomato", "plural tomatoes");
            Check(IngredientParser.Parse("bay leaves").Ingredient == "bay leaf", "plural bay leaves");
            Check(IngredientParser.Parse("mung bean").Ingredient == "mung beans", "singular mung bean");
            Check(IngredientParser.Parse("Bawang").Ingredient == "garlic", "Filipino word");

            ParsedEntry no = IngredientParser.Parse("no pork");
            Check(no.Ingredient == "pork" && no.Excluded, "no pork is excluded");
            Check(IngredientParser.Parse("without baboy").Excluded, "without baboy");
            Check(IngredientParser.Parse("-pork").Excluded, "-pork");

            // typo: suggested but NOT accepted
            ParsedEntry typo = IngredientParser.Parse("chiken");
            Check(typo.Ingredient == null, "chiken is not accepted automatically");
            Check(typo.Suggestion == "chicken", "chiken suggests chicken");
            Check(IngredientParser.Parse("galric").Suggestion == "garlic", "swapped letters suggest garlic");
            Check(IngredientParser.Parse("xyzzyq").Suggestion == null, "no suggestion for nonsense");
            Check(IngredientParser.Parse("ab").Suggestion == null, "no suggestion for very short words");
            Check(IngredientParser.Parse("").Word == "", "empty input");

            // autocomplete comes from R's state
            List<string> auto = IngredientParser.Autocomplete("gar", 6);
            Check(auto.Count > 0 && auto[0] == "garlic", "gar -> garlic");
            Check(IngredientParser.Autocomplete("toy", 6).Contains("toyo"), "toy -> toyo");
            Check(IngredientParser.Autocomplete("no gar", 6).Contains("garlic"), "no gar -> garlic");
            Check(IngredientParser.Autocomplete("qqq", 6).Count == 0, "no autocomplete for qqq");
            Check(IngredientParser.Autocomplete("", 6).Count == 0, "no autocomplete for empty");

            // ---------- recipes from mau_recipes.json ----------
            Check(DishList.Dishes.Count == 50, "50 dishes in the json");
            Check(DishList.Dishes.All(d => d.Ingredients.Count > 0 && d.Steps.Count > 0 && d.SourceUrl.StartsWith("https://panlasangpinoy.com/")), "every dish has ingredients, steps and a source");
            Check(DishList.FindIngredients("2 lbs pork belly, skin on").SequenceEqual(new[] { "pork" }), "pork belly is pork");
            Check(DishList.FindIngredients("20 oz pork blood").SequenceEqual(new[] { "pork blood" }), "longest word wins");
            Check(DishList.FindIngredients("Salt and ground black pepper to taste").SequenceEqual(new[] { "salt", "black pepper" }), "two ingredients in one line");
            Check(DishList.FindIngredients("4 pieces calamansi or 1 lemon").SequenceEqual(new[] { "calamansi" }), "first choice of or");
            Check(DishList.FindIngredients("3/4 cup fresh or evaporated milk").SequenceEqual(new[] { "milk" }), "or with nothing before it");
            Check(DishList.FindIngredients("5 dried bay leaves").SequenceEqual(new[] { "bay leaf" }), "plural in a recipe line");
            Check(DishList.FindIngredients("1 cup warm water (for soaking annatto)").SequenceEqual(new[] { "water" }), "words in ( ) are skipped");
            // every dish has a photo in wwwroot/images/dishes
            foreach (Dish d in DishList.Dishes)
                Check(File.Exists(Path.Combine(Tester.ProjectFolder(), "wwwroot", Mau.Components.Shared.DishImage.Photo(d))), "no photo for " + d.Name);

            // every ingredient the recognizer knows is used by at least one dish
            foreach (string ing in IngredientList.MainNames)
                Check(DishList.Dishes.Any(d => d.HasIngredient(ing)), "no dish uses " + ing);

            // optional ingredients are not counted in "X of Y"
            Dish pata = DishList.Dishes.First(d => d.Name == "Crispy Pata");
            Check(pata.HasIngredient("star anise") && pata.Ingredients.First(i => i.Name == "star anise").Optional, "star anise is optional");
            FinderResult pataResult = DishFinder.MakeResult(pata, new List<string> { "pork" });
            Check(pataResult.Total == pata.Ingredients.Count - 1 && !pataResult.Missing.Contains("star anise"), "optional is not missing");

            // ---------- search ----------
            // with no ingredients, all dishes are shown
            Check(DishFinder.Search(Input(new string[0], new string[0])).Count == DishList.Dishes.Count, "empty search shows all");

            // direct results are exactly the dishes in N's final state
            string[] inc = { "chicken", "garlic" };
            List<FinderResult> res = DishFinder.Search(Input(inc, new string[0]));
            ulong c = DishFinder.RunN(inc.ToList());
            Check(res.Count == DishNarrowingMachine.CountDishes(c), "same count as N");
            Check(res.All(r => r.Dish.HasIngredient("chicken") && r.Dish.HasIngredient("garlic")), "all have chicken and garlic");
            Check(c == MauMachine.RunText("chicken, garlic,").C, "same as the simulator machine M");

            // excluded
            List<FinderResult> noPork = DishFinder.Search(Input(new[] { "garlic" }, new[] { "pork" }));
            Check(noPork.Count > 0 && noPork.All(r => !r.Dish.HasIngredient("pork")), "no dish with pork");
            Check(DishFinder.Search(Input(new string[0], new[] { "garlic", "onion", "cooking oil", "water" }))
                .All(r => !r.Dish.HasIngredient("garlic")), "only excluded ingredients");

            // empty result
            Check(DishFinder.Search(Input(new[] { "chicken", "okra" }, new string[0])).Count == 0, "chicken + okra has no dish");

            // avoided ingredients remove dishes
            List<FinderResult> noSoy = DishFinder.Search(Input(new[] { "chicken" }, new[] { "soy sauce" }));
            Check(!Names(noSoy).Contains("Chicken Adobo") && noSoy.All(r => !r.Dish.HasIngredient("soy sauce")), "no soy sauce at all");

            // ---------- ranking ----------
            List<FinderResult> a = DishFinder.Search(Input(new[] { "garlic" }, new string[0]));
            List<FinderResult> b = DishFinder.Search(Input(new[] { "garlic" }, new string[0]));
            Check(Names(a).SequenceEqual(Names(b)), "ranking is always the same");
            bool sorted = true;
            for (int i = 1; i < a.Count; i++)
            {
                if (DishFinder.Compare(a[i - 1], a[i]) > 0)
                    sorted = false;
            }
            Check(sorted, "results are sorted");

            // feedback only breaks ties: a liked dish with less of the ingredients stays lower
            SearchInput liked = Input(new[] { "garlic", "onion", "pork" }, new string[0]);
            List<FinderResult> before = DishFinder.Search(liked);
            FinderResult top = before[0];
            FinderResult bottom = before[before.Count - 1];
            if (DishFinder.Compare(top, bottom) < 0 && top.Have.Count * bottom.Total > bottom.Have.Count * top.Total)
            {
                liked.Feedback[bottom.Dish.Id] = 3;
                liked.Feedback[top.Dish.Id] = -2;
                List<FinderResult> after = DishFinder.Search(liked);
                Check(after.FindIndex(r => r.Dish.Id == top.Dish.Id) < after.FindIndex(r => r.Dish.Id == bottom.Dish.Id), "feedback does not beat ingredients");
            }

            // feedback breaks a real tie
            FinderResult x = DishFinder.MakeResult(DishList.Dishes[0], new List<string>());
            FinderResult y = DishFinder.MakeResult(DishList.Dishes[0], new List<string>());
            x.FeedbackScore = 2;
            Check(DishFinder.Compare(x, y) < 0, "liked dish wins a tie");

            // filters
            SearchInput quick = Input(new string[0], new string[0]);
            quick.MaxMinutes = 30;
            Check(DishFinder.Search(quick).All(r => r.Dish.CookTime <= 30), "time filter");
            quick.MaxMinutes = 0;
            quick.Method = "Soup";
            Check(DishFinder.Search(quick).All(r => r.Dish.Method == "Soup") && DishFinder.Search(quick).Count > 0, "method filter");
            Check(DishList.Dishes.All(d => d.Method != ""), "every dish has a method");

            // ---------- saved data ----------
            string problem;
            Check(UserData.Parse(null, out problem).History.Count == 0 && problem == "", "no saved data");
            UserData.Parse("not json {", out problem);
            Check(problem != "", "bad json is reset");
            UserData.Parse("{\"Version\": 999}", out problem);
            Check(problem != "", "old version is reset");
            SavedData stale = UserData.Parse("{\"Version\":2,\"Pantry\":[{\"Ingredient\":\"garlic\"}],\"Favorites\":[1,999],\"History\":null,\"Feedback\":[{\"DishId\":999,\"Vote\":1}]}", out problem);
            Check(problem == "" && stale.History != null && stale.Feedback.Count == 0, "stale items removed, old pantry and favorites ignored");
            SavedData opened = UserData.Parse("{\"Version\":2,\"Opened\":[{\"DishId\":3},{\"DishId\":999}]}", out problem);
            Check(opened.Opened.Count == 1 && opened.Opened[0].DishId == 3, "opened dishes kept, unknown dish removed");
            Check(UserData.Parse("{\"Version\":2}", out problem).Opened != null, "old data without opened dishes");

            SavedSearch s1 = new SavedSearch { Included = new List<string> { "garlic", "pork" } };
            SavedSearch s2 = new SavedSearch { Included = new List<string> { "pork", "garlic" } };
            Check(UserData.SameSearch(s1, s2), "same search in another order");

            Console.WriteLine("Test 7 done: Dish Finder");
            return failed;
        }
    }
}
