using System.Text.Json;
using System.Text.Json.Serialization;
using Mau.Models;

namespace Mau.Data
{
    // what one recipe looks like in mau_recipes.json
    public class RecipeJson
    {
        [JsonPropertyName("id")] public int Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("description")] public string Description { get; set; } = "";
        [JsonPropertyName("servings")] public int? Servings { get; set; }
        [JsonPropertyName("ingredients")] public List<string> Ingredients { get; set; } = new List<string>();
        [JsonPropertyName("steps")] public List<string> Steps { get; set; } = new List<string>();
        [JsonPropertyName("source_url")] public string SourceUrl { get; set; } = "";
        [JsonPropertyName("notes")] public string Notes { get; set; } = "";
    }

    public class RecipeFile
    {
        [JsonPropertyName("source")] public string Source { get; set; } = "";
        [JsonPropertyName("dishes")] public List<RecipeJson> Dishes { get; set; } = new List<RecipeJson>();
    }

    // List of the dishes (D) that the program can recommend.
    // The dishes come from Data/mau_recipes.json (50 recipes from Panlasang Pinoy).
    // Every ingredient line, ex. "2 lbs pork belly", is turned into a main
    // ingredient name from IngredientList, ex. "pork".
    public static class DishList
    {
        public static List<Dish> Dishes = new List<Dish>();
        public static string Source = "";

        // the recipe cards do not have a total time, so these are our own estimates
        // from the steps (marinating and boiling included), in the same order as the
        // json file (d1 to d50)
        static int[] minutes = {
            30, 90, 100, 135, 100,      // d1 - d5
            20, 30, 30, 110, 110,       // d6 - d10
            110, 70, 120, 45, 80,       // d11 - d15
            75, 75, 80, 125, 25,        // d16 - d20
            25, 45, 50, 75, 80,         // d21 - d25
            35, 45, 50, 55, 60,         // d26 - d30
            220, 115, 120, 200, 35,     // d31 - d35
            35, 30, 45, 110, 135,       // d36 - d40
            60, 35, 110, 45, 60,        // d41 - d45
            490, 20, 210, 45, 35,       // d46 - d50 (d46 is marinated overnight)
        };

        // main cooking method of each dish (d1 to d50)
        static string[] methods = {
            "Pan-fry", "Pan-fry", "Braise", "Braise", "Deep-fry",       // d1 - d5
            "Sauté", "Sauté", "Simmer", "Braise", "Deep-fry",          // d6 - d10
            "Soup", "Stew", "Pan-fry", "Soup", "Stew",                 // d11 - d15
            "Stew", "Simmer", "Braise", "Soup", "Simmer",              // d16 - d20
            "Soup", "Simmer", "Simmer", "Stew", "Grill",               // d21 - d25
            "Stir-fry", "Soup", "Stew", "Stew", "Soup",                // d26 - d30
            "Grill", "Soup", "Stew", "Stew", "Pan-fry",                // d31 - d35
            "Stir-fry", "Simmer", "Stir-fry", "Stew", "Stew",          // d36 - d40
            "Deep-fry", "Sauté", "Deep-fry", "Simmer", "Stew",         // d41 - d45
            "Pan-fry", "Sauté", "Grill", "Soup", "Simmer",             // d46 - d50
        };

        static DishList()
        {
            // the json file is inside the program (see Mau.csproj)
            Stream? stream = typeof(DishList).Assembly.GetManifestResourceStream("mau_recipes.json");
            if (stream == null)
                throw new Exception("mau_recipes.json is missing");
            RecipeFile? file = JsonSerializer.Deserialize<RecipeFile>(stream);
            if (file == null)
                throw new Exception("Could not read mau_recipes.json");
            Source = file.Source;

            if (file.Dishes.Count != minutes.Length || file.Dishes.Count != methods.Length)
                throw new Exception("minutes and methods must have one value for each dish");

            for (int i = 0; i < file.Dishes.Count; i++)
            {
                RecipeJson r = file.Dishes[i];
                if (r.Id != i + 1)
                    throw new Exception("Dish ids in the json must be 1, 2, 3, ... (" + r.Name + ")");

                Dish dish = new Dish();
                dish.Id = r.Id;
                dish.Name = r.Name;
                dish.Description = r.Description;
                dish.Servings = r.Servings;
                dish.SourceUrl = r.SourceUrl;
                dish.Notes = r.Notes;
                dish.Steps = r.Steps;
                dish.CookTime = minutes[i];
                dish.Method = methods[i];

                foreach (string line in r.Ingredients)
                {
                    List<string> names = FindIngredients(line);
                    if (names.Count == 0)
                        throw new Exception(dish.Name + ": no known ingredient in \"" + line + "\"");

                    bool optional = line.ToLower().Contains("optional");
                    foreach (string name in names)
                    {
                        Ingredient? old = dish.Ingredients.FirstOrDefault(x => x.Name == name);
                        if (old == null)
                        {
                            Ingredient ing = new Ingredient(name, line);
                            ing.Optional = optional;
                            dish.Ingredients.Add(ing);
                        }
                        else
                        {
                            // same ingredient twice, ex. salt in the marinade and in the brine
                            old.Amount += "; " + line;
                            old.Optional = old.Optional && optional;
                        }
                    }
                }

                Dishes.Add(dish);
            }

            // the set of dishes is saved in a ulong (64 bits) so we can only have 64 dishes
            if (Dishes.Count > 64)
                throw new Exception("Too many dishes, max is 64");
        }

        // finds the ingredients in one line of a recipe card.
        // ex. "2 lbs pork belly, skin on"          -> pork
        //     "Salt and ground black pepper"       -> salt, black pepper
        //     "4 pieces calamansi or 1 lemon"      -> calamansi (the first choice)
        public static List<string> FindIngredients(string line)
        {
            string text = line.ToLower();

            // remove the parts in ( ), ex. "(optional)", "(bagoong alamang)"
            while (text.Contains('('))
            {
                int start = text.IndexOf('(');
                int end = text.IndexOf(')', start);
                if (end == -1)
                    text = text.Substring(0, start);
                else
                    text = text.Substring(0, start) + " " + text.Substring(end + 1);
            }

            // the ingredient is before the first comma, ex. "1 onion, chopped"
            if (text.Contains(','))
                text = text.Substring(0, text.IndexOf(','));

            // "calamansi or lemon": use the first one.
            // but "fresh or evaporated milk" has nothing before "or", so use the rest
            int or = text.IndexOf(" or ");
            if (or != -1)
            {
                List<string> first = FindWords(text.Substring(0, or));
                if (first.Count > 0)
                    return first;
                return FindWords(text.Substring(or + 4));
            }
            return FindWords(text);
        }

        // looks for the longest known word at every position, ex. "pork blood" before "pork"
        static List<string> FindWords(string text)
        {
            // keep only letters, everything else becomes a space
            string letters = "";
            foreach (char c in text)
            {
                if ((c >= 'a' && c <= 'z') || c == 'ñ')
                    letters += c;
                else
                    letters += ' ';
            }
            string[] tokens = letters.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            List<string> found = new List<string>();
            int i = 0;
            while (i < tokens.Length)
            {
                bool matched = false;
                for (int n = Math.Min(5, tokens.Length - i); n >= 1; n--)
                {
                    string phrase = string.Join(" ", tokens, i, n);
                    string? name = Lookup(phrase);
                    if (name != null)
                    {
                        if (!found.Contains(name))
                            found.Add(name);
                        i += n;
                        matched = true;
                        break;
                    }
                }
                if (!matched)
                    i++;
            }
            return found;
        }

        // the word itself or its singular form (eggs -> egg, bay leaves -> bay leaf)
        static string? Lookup(string phrase)
        {
            List<string> forms = new List<string>();
            forms.Add(phrase);
            if (phrase.EndsWith("ves")) forms.Add(phrase.Substring(0, phrase.Length - 3) + "f");
            if (phrase.EndsWith("ies")) forms.Add(phrase.Substring(0, phrase.Length - 3) + "y");
            if (phrase.EndsWith("es")) forms.Add(phrase.Substring(0, phrase.Length - 2));
            if (phrase.EndsWith("s")) forms.Add(phrase.Substring(0, phrase.Length - 1));

            foreach (string f in forms)
            {
                if (IngredientList.Words.ContainsKey(f))
                    return IngredientList.Words[f];
            }
            return null;
        }
    }
}
