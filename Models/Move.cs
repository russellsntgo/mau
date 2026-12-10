namespace Mau.Models
{
    // one move of the machine M (one symbol read)
    public class Move
    {
        public int Number;          // move 1, 2, 3...
        public int Position;        // where the symbol is in the text box
        public char Symbol;
        public int FromQ;           // state of R before
        public int ToQ;             // state of R after
        public ulong FromC;         // state of N before (set of dishes)
        public ulong ToC;           // state of N after
        public string? Ingredient;  // the ingredient accepted in this move (if any)
        public string? Rejected;    // the unknown word rejected in this move (if any)
    }

    // an ingredient that R accepted, ex. the user typed "bawang" so the rule is "garlic"
    public class Rule
    {
        public string Ingredient = "";
        public string Word = "";    // what the user actually typed
        public int Start;           // position of the word in the text box
        public int End;             // position of the comma / enter
    }

    // a dish in the result list with the ingredients the user still needs
    public class DishResult
    {
        public Dish Dish = new Dish();
        public List<string> Missing = new List<string>();
    }
}
