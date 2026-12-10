namespace Mau.Models
{
    public class Dish
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public int CookTime { get; set; } // total time in minutes (our estimate from the steps, includes marinating)
        public int? Servings { get; set; } // null if the recipe card does not say
        public string SourceUrl { get; set; } = "";
        public string Notes { get; set; } = "";
        public string Method { get; set; } = ""; // main cooking method, ex. "Braise", "Stir-fry"
        public List<Ingredient> Ingredients { get; set; } = new List<Ingredient>();
        public List<string> Steps { get; set; } = new List<string>();

        // short name used in the diagrams, ex. d1, d2
        public string Code
        {
            get { return "d" + Id; }
        }

        // ingredients that are not optional (these are counted in "You have 4 of 6")
        public List<Ingredient> Required
        {
            get { return Ingredients.Where(i => !i.Optional).ToList(); }
        }

        public bool HasIngredient(string name)
        {
            foreach (Ingredient ing in Ingredients)
            {
                if (ing.Name == name)
                    return true;
            }
            return false;
        }
    }
}
