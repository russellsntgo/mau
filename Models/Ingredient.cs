namespace Mau.Models
{
    // one ingredient of a dish, ex. ("garlic", "5 cloves garlic, crushed")
    public class Ingredient
    {
        public string Name { get; set; }     // main name from IngredientList
        public string Amount { get; set; }   // the line(s) from the recipe card
        public bool Optional { get; set; }   // the recipe says "(optional)"

        public Ingredient(string name, string amount)
        {
            Name = name;
            Amount = amount;
        }
    }
}
