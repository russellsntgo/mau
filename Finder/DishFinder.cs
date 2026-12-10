using Mau.DFA;
using Mau.Models;

namespace Mau.Finder
{
    // what the user is searching for
    public class SearchInput
    {
        public List<string> Included = new List<string>();   // ingredients the user has
        public List<string> Excluded = new List<string>();   // ingredients the user does not want
        public int MaxMinutes = 0;                            // 0 = any time
        public string Method = "";                            // "" = any method
        public Dictionary<int, int> Feedback = new Dictionary<int, int>(); // dish id -> feedback score
    }

    // one dish in the results
    public class FinderResult
    {
        public Dish Dish = new Dish();
        public List<string> Have = new List<string>();        // recipe ingredients the user has
        public List<string> Missing = new List<string>();     // recipe ingredients the user still needs
        public int FeedbackScore;

        public int Total
        {
            get { return Dish.Required.Count; }
        }

        public string Reason()
        {
            return "You have " + Have.Count + " of " + Total + " ingredients";
        }
    }

    // The Dish Finder search.
    // 1. DFA part: the included ingredients are read by N (Dish Narrowing Machine).
    //    N starts in D (all dishes) and every ingredient x moves it to C ∩ Dish(x).
    //    The dishes in the final state C are the matches.
    // 2. After N: avoided ingredients and the time/method filters remove dishes,
    //    then the list is sorted.
    public static class DishFinder
    {
        // runs N on the included ingredients and returns its final state C
        public static ulong RunN(List<string> included)
        {
            ulong c = MauMachine.N.AllDishes;
            foreach (string ing in included)
                c = MauMachine.N.NextState(c, ing);
            return c;
        }

        public static List<FinderResult> Search(SearchInput input)
        {
            ulong c = RunN(input.Included);

            List<FinderResult> results = new List<FinderResult>();
            foreach (Dish dish in MauMachine.N.GetDishes(c))
            {
                if (Keep(dish, input))
                    results.Add(MakeResult(dish, input));
            }
            results.Sort(Compare);
            return results;
        }

        // every dish (not only the ones N accepted), used for "Browse all dishes"
        // and the "More dishes you can try" panel
        public static List<FinderResult> BrowseAll(SearchInput input)
        {
            List<FinderResult> results = new List<FinderResult>();
            foreach (Dish dish in MauMachine.N.Dishes)
            {
                if (Keep(dish, input))
                    results.Add(MakeResult(dish, input));
            }
            results.Sort(Compare);
            return results;
        }

        // false if the dish has an avoided ingredient or does not fit the filters
        static bool Keep(Dish dish, SearchInput input)
        {
            foreach (string ing in input.Excluded)
            {
                if (dish.HasIngredient(ing))
                    return false;
            }
            if (input.MaxMinutes > 0 && dish.CookTime > input.MaxMinutes)
                return false;
            if (input.Method != "" && dish.Method != input.Method)
                return false;
            return true;
        }

        static FinderResult MakeResult(Dish dish, SearchInput input)
        {
            FinderResult r = MakeResult(dish, input.Included);
            if (input.Feedback.ContainsKey(dish.Id))
                r.FeedbackScore = input.Feedback[dish.Id];
            return r;
        }

        // which ingredients the user has or still needs for one dish.
        // optional ingredients (ex. "star anise (optional)") are not counted
        public static FinderResult MakeResult(Dish dish, List<string> included)
        {
            FinderResult r = new FinderResult();
            r.Dish = dish;
            foreach (Ingredient ing in dish.Required)
            {
                if (included.Contains(ing.Name))
                    r.Have.Add(ing.Name);
                else
                    r.Missing.Add(ing.Name);
            }
            return r;
        }

        // ranking:
        // 1. bigger part of the recipe you have (have / total)
        // 2. fewer missing ingredients
        // 3. shorter cooking time
        // 4. feedback (thumbs up / cooked) only breaks ties
        // 5. name a-z so the order is always the same
        public static int Compare(FinderResult a, FinderResult b)
        {
            // compare a.Have / a.Total with b.Have / b.Total without decimals
            int left = a.Have.Count * b.Total;
            int right = b.Have.Count * a.Total;
            if (left != right)
                return right - left;

            if (a.Missing.Count != b.Missing.Count)
                return a.Missing.Count - b.Missing.Count;

            if (a.Dish.CookTime != b.Dish.CookTime)
                return a.Dish.CookTime - b.Dish.CookTime;

            if (a.FeedbackScore != b.FeedbackScore)
                return b.FeedbackScore - a.FeedbackScore;

            return a.Dish.Name.CompareTo(b.Dish.Name);
        }

        // the "Sort by" box on the results page.
        //   "best"    = normal ranking (Compare)
        //   "missing" = fewest missing ingredients first
        //   "time"    = quickest first
        public static void SortBy(List<FinderResult> results, string mode)
        {
            results.Sort((a, b) =>
            {
                if (mode == "missing" && a.Missing.Count != b.Missing.Count)
                    return a.Missing.Count - b.Missing.Count;
                if (mode == "time" && a.Dish.CookTime != b.Dish.CookTime)
                    return a.Dish.CookTime - b.Dish.CookTime;
                return Compare(a, b);
            });
        }

        // methods that are in the data, for the filter
        public static List<string> AllMethods()
        {
            List<string> list = new List<string>();
            foreach (Dish d in MauMachine.N.Dishes)
            {
                if (!list.Contains(d.Method))
                    list.Add(d.Method);
            }
            list.Sort();
            return list;
        }

        // allergen notes that come only from the ingredient list of the recipe
        public static List<string> AllergenNotes(Dish dish)
        {
            Dictionary<string, string[]> groups = new Dictionary<string, string[]>();
            groups["Shellfish"] = new string[] { "shrimp", "shrimp paste", "oyster sauce" };
            groups["Fish"] = new string[] { "milkfish", "fish", "fish sauce", "anchovy sauce" };
            groups["Egg"] = new string[] { "egg", "quail egg", "mayonnaise" };
            groups["Milk"] = new string[] { "cheese", "butter", "milk" };
            groups["Peanut"] = new string[] { "peanuts", "peanut butter" };
            groups["Soy"] = new string[] { "soy sauce", "black beans", "liquid seasoning" };
            groups["Wheat"] = new string[] { "canton noodles", "spaghetti noodles", "macaroni", "soy sauce" };

            List<string> notes = new List<string>();
            foreach (string group in groups.Keys)
            {
                List<string> found = new List<string>();
                foreach (string ing in groups[group])
                {
                    if (dish.HasIngredient(ing))
                        found.Add(ing);
                }
                if (found.Count > 0)
                    notes.Add(group + " (" + string.Join(", ", found) + ")");
            }
            return notes;
        }
    }
}
