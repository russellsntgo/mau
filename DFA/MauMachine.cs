using Mau.Data;
using Mau.Models;

namespace Mau.DFA
{
    // The whole machine M = R x N (product of the two machines).
    // The state of M is (q, C).
    // Every symbol moves R. When R goes to q_acc, N also reads the ingredient.
    public class MauMachine
    {
        // R and N are only made once
        public static IngredientRecognizer R = new IngredientRecognizer();
        public static DishNarrowingMachine N = new DishNarrowingMachine(DishList.Dishes);

        public int Q = IngredientRecognizer.START;  // state of R
        public ulong C = N.AllDishes;               // state of N

        public List<Move> Moves = new List<Move>();
        public List<Rule> Rules = new List<Rule>();
        public List<string> Warnings = new List<string>();

        public int WordStart = -1;   // where the current word starts in the text (-1 = no word)
        public string Word = "";     // the current word

        public bool HasSpace = false; // a space we are holding until we see the next char (part of the state of M)

        // runs the machine on the whole text from the start
        public static MauMachine RunText(string text, int maxMoves = 100000)
        {
            MauMachine m = new MauMachine();
            for (int i = 0; i < text.Length; i++)
            {
                if (m.Moves.Count >= maxMoves)
                    break;
                m.ReadChar(text[i], i);
            }
            return m;
        }

        // reads one character from the text box
        // - makes it lowercase
        // - ignores characters that are not in the alphabet
        // - removes the space before a comma, ex. "salt ," is the same as "salt,"
        public void ReadChar(char ch, int position)
        {
            char c = char.ToLower(ch);
            if (!IngredientRecognizer.IsInAlphabet(c))
                return;

            if (c == ' ')
            {
                HasSpace = true;
                return;
            }

            if (IngredientRecognizer.IsDelimiter(c))
            {
                HasSpace = false; // drop the space
            }
            else if (HasSpace)
            {
                HasSpace = false;
                Step(' ', position - 1); // space inside a word like "soy sauce"
            }

            Step(c, position);
        }

        // one move of M
        private void Step(char c, int position)
        {
            Move move = new Move();
            move.Number = Moves.Count + 1;
            move.Position = position;
            move.Symbol = c;
            move.FromQ = Q;
            move.FromC = C;
            move.ToQ = R.NextState(Q, c);
            move.ToC = C;

            // a new word starts
            if (R.IsBetweenWords(move.FromQ) && !R.IsBetweenWords(move.ToQ))
            {
                WordStart = position;
                Word = "";
            }
            if (!R.IsBetweenWords(move.ToQ))
                Word += c;

            if (move.ToQ == R.ACCEPT)
            {
                // R found a full ingredient so N reads it
                TrieNode node = R.Nodes[move.FromQ];
                move.Ingredient = node.Ingredient;
                move.ToC = N.NextState(C, node.Ingredient!);

                Rule rule = new Rule();
                rule.Ingredient = node.Ingredient!;
                rule.Word = node.Prefix;
                rule.Start = WordStart;
                rule.End = position;
                Rules.Add(rule);
            }
            else if (move.ToQ == R.REJECT)
            {
                // unknown word, N does not move
                move.Rejected = Word;
                Warnings.Add(Word);
            }

            if (R.IsBetweenWords(move.ToQ))
                WordStart = -1;

            Q = move.ToQ;
            C = move.ToC;
            Moves.Add(move);
        }

        // the moves of the word being typed (or the last finished word)
        // used to draw the diagram of R
        public List<Move> GetCurrentWordMoves()
        {
            List<Move> result = new List<Move>();

            // find the move where the word started
            int start = -1;
            for (int i = Moves.Count - 1; i >= 0; i--)
            {
                if (R.IsBetweenWords(Moves[i].FromQ) && !R.IsBetweenWords(Moves[i].ToQ))
                {
                    start = i;
                    break;
                }
            }
            if (start == -1)
                return result;

            for (int i = start; i < Moves.Count; i++)
            {
                result.Add(Moves[i]);
                if (Moves[i].ToQ == R.ACCEPT || Moves[i].ToQ == R.REJECT)
                    break;
            }
            return result;
        }

        public List<string> GetSuggestions()
        {
            return R.GetSuggestions(Q);
        }

        // the dishes left, sorted by how many ingredients are still missing
        public List<DishResult> GetResults()
        {
            List<string> typed = new List<string>();
            foreach (Rule r in Rules)
                typed.Add(r.Ingredient);

            List<DishResult> results = new List<DishResult>();
            foreach (Dish dish in N.GetDishes(C))
            {
                DishResult res = new DishResult();
                res.Dish = dish;
                foreach (Ingredient ing in dish.Ingredients)
                {
                    if (!typed.Contains(ing.Name))
                        res.Missing.Add(ing.Name);
                }
                results.Add(res);
            }

            results.Sort((a, b) =>
            {
                if (a.Missing.Count != b.Missing.Count)
                    return a.Missing.Count - b.Missing.Count;
                return a.Dish.Name.CompareTo(b.Dish.Name);
            });
            return results;
        }
    }
}
