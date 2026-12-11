using Mau.Data;
using Mau.DFA;

namespace Mau.Finder
{
    // one thing the user typed in the Dish Finder, ex. "toyo" or "no pork"
    public class ParsedEntry
    {
        public string Typed = ""; // cleaned text the user typed
        public string Word = ""; // the ingredient word without "no" / "without"
        public string? Ingredient; // main ingredient name if R accepted it, else null
        public bool Excluded; // true for "no pork", "without pork", "-pork"
        public string? Suggestion; // "did you mean" word if it is a typo (never used automatically)
    }

    // cleans what the user typed and gives it to R.
    // the typo suggestion (edit distance) is extra, not part of the dfa
    public static class IngredientParser
    {
        static string[] excludeWords = { "no ", "without ", "avoid ", "walang " };

        public static ParsedEntry Parse(string text)
        {
            ParsedEntry entry = new ParsedEntry();
            entry.Typed = Clean(text);
            entry.Word = entry.Typed;

            // "no pork" or "-pork" means the user does not want pork
            foreach (string start in excludeWords)
            {
                if (entry.Word.StartsWith(start))
                {
                    entry.Excluded = true;
                    entry.Word = entry.Word.Substring(start.Length).Trim();
                }
            }
            if (entry.Word.StartsWith("-"))
            {
                entry.Excluded = true;
                entry.Word = entry.Word.TrimStart('-').Trim();
            }

            if (entry.Word == "")
                return entry;

            entry.Ingredient = Recognize(entry.Word);

            // try the singular / plural form, ex. "eggs" -> "egg", "bay leaves" -> "bay leaf"
            if (entry.Ingredient == null)
            {
                foreach (string form in OtherForms(entry.Word))
                {
                    entry.Ingredient = Recognize(form);
                    if (entry.Ingredient != null)
                        break;
                }
            }

            if (entry.Ingredient == null)
                entry.Suggestion = ClosestWord(entry.Word);

            return entry;
        }

        // add a comma and run R. q_acc = its an ingredient
        public static string? Recognize(string word)
        {
            MauMachine m = MauMachine.RunText(word + ",");
            if (m.Rules.Count == 1 && m.Warnings.Count == 0)
                return m.Rules[0].Ingredient;
            return null;
        }

        // lowercase, only R's symbols, single spaces
        public static string Clean(string text)
        {
            string result = "";
            foreach (char ch in text.ToLower())
            {
                char c = ch;
                if (c == '\t') c = ' ';
                if (IngredientRecognizer.IsLetter(c) || c == ' ' || c == '-')
                {
                    if (c == ' ' && (result == "" || result.EndsWith(" ")))
                        continue;
                    result += c;
                }
            }
            return result.Trim();
        }

        static List<string> OtherForms(string word)
        {
            List<string> forms = new List<string>();
            if (word.EndsWith("ves")) forms.Add(word.Substring(0, word.Length - 3) + "f");
            if (word.EndsWith("ies")) forms.Add(word.Substring(0, word.Length - 3) + "y");
            if (word.EndsWith("es")) forms.Add(word.Substring(0, word.Length - 2));
            if (word.EndsWith("s")) forms.Add(word.Substring(0, word.Length - 1));
            forms.Add(word + "s");
            return forms;
        }

        // autocomplete: run R, use the words saved in the state it stops at
        public static List<string> Autocomplete(string text, int max)
        {
            string word = Clean(text);
            foreach (string start in excludeWords)
            {
                if (word.StartsWith(start))
                    word = word.Substring(start.Length);
            }
            word = word.TrimStart('-');

            List<string> result = new List<string>();
            if (word == "")
                return result;

            MauMachine m = MauMachine.RunText(word);
            List<string> words = new List<string>(MauMachine.R.GetSuggestions(m.Q));

            // shortest words first so "egg" comes before "eggplant"
            words.Sort((a, b) =>
            {
                if (a.Length != b.Length) return a.Length - b.Length;
                return a.CompareTo(b);
            });

            // skip a word if the same ingredient is already in the list
            List<string> seen = new List<string>();
            foreach (string w in words)
            {
                string main = IngredientList.Words[w];
                if (seen.Contains(main))
                    continue;
                seen.Add(main);
                result.Add(w);
                if (result.Count == max)
                    break;
            }
            return result;
        }

        // closest word for typos like "chiken", null if nothing is close
        public static string? ClosestWord(string word)
        {
            if (word.Length < 3)
                return null;

            int maxDistance = 1;
            if (word.Length >= 5) maxDistance = 2;
            if (word.Length >= 9) maxDistance = 3;

            string? best = null;
            int bestDistance = 1000;
            foreach (string w in IngredientList.Words.Keys)
            {
                if (Math.Abs(w.Length - word.Length) > maxDistance)
                    continue;
                int d = Distance(word, w);
                // smaller distance wins, if same distance the main name wins, then a-z
                bool better = d < bestDistance;
                if (d == bestDistance && best != null)
                {
                    bool wMain = IngredientList.MainNames.Contains(w);
                    bool bestMain = IngredientList.MainNames.Contains(best);
                    if (wMain && !bestMain) better = true;
                    else if (wMain == bestMain && w.CompareTo(best) < 0) better = true;
                }
                if (better)
                {
                    best = w;
                    bestDistance = d;
                }
            }

            if (bestDistance <= maxDistance)
                return best;
            return null;
        }

        // edit distance, a swap counts as 1
        public static int Distance(string a, string b)
        {
            int[,] d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                        d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
                }
            }
            return d[a.Length, b.Length];
        }

        // ex. "toyo" -> "toyo → soy sauce", "garlic" -> "garlic"
        public static string Label(string typed, string ingredient)
        {
            if (typed == ingredient || typed == "")
                return ingredient;
            return typed + " → " + ingredient;
        }
    }
}
