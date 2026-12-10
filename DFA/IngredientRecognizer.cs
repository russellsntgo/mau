using Mau.Data;

namespace Mau.DFA
{
    // one state of the trie. the state number is its index in the Nodes list
    public class TrieNode
    {
        public string Prefix = "";                                  // letters read so far
        public Dictionary<char, int> Next = new Dictionary<char, int>(); // transitions
        public string? Ingredient;                                  // not null if the prefix is a full word
        public List<string> Words = new List<string>();             // words that start with this prefix (for suggestions)
    }

    // Ingredient Recognizer R
    // It is a trie DFA that reads one character at a time.
    // States: q_e (start), one state per prefix, dead, q_acc and q_rej.
    // A comma or Enter after a full word goes to q_acc, otherwise to q_rej.
    public class IngredientRecognizer
    {
        public const int START = 0;
        public int DEAD;
        public int ACCEPT;
        public int REJECT;

        public List<TrieNode> Nodes = new List<TrieNode>();

        public IngredientRecognizer()
        {
            Nodes.Add(new TrieNode()); // state 0 = q_e

            // sort the words so the state numbers are always the same
            List<string> words = IngredientList.Words.Keys.ToList();
            words.Sort(StringComparer.Ordinal);

            foreach (string word in words)
            {
                AddWord(word, IngredientList.Words[word]);
            }

            // the last 3 states come after all the trie states
            DEAD = Nodes.Count;
            ACCEPT = Nodes.Count + 1;
            REJECT = Nodes.Count + 2;
        }

        // adds one word to the trie, making new states if needed
        private void AddWord(string word, string ingredient)
        {
            int q = START;
            Nodes[q].Words.Add(word);

            foreach (char c in word)
            {
                if (!Nodes[q].Next.ContainsKey(c))
                {
                    TrieNode node = new TrieNode();
                    node.Prefix = Nodes[q].Prefix + c;
                    Nodes.Add(node);
                    Nodes[q].Next[c] = Nodes.Count - 1;
                }
                q = Nodes[q].Next[c];
                Nodes[q].Words.Add(word);
            }

            Nodes[q].Ingredient = ingredient;
        }

        public int TotalStates()
        {
            return Nodes.Count + 3; // + dead, q_acc, q_rej
        }

        // ---- the alphabet ----

        public static bool IsLetter(char c)
        {
            return (c >= 'a' && c <= 'z') || c == 'ñ';
        }

        public static bool IsDelimiter(char c)
        {
            return c == ',' || c == '\n';
        }

        // all the symbols of the alphabet in order: a-z, ñ, space, hyphen, comma, Enter
        public static List<char> Alphabet()
        {
            List<char> sigma = new List<char>();
            for (char c = 'a'; c <= 'z'; c++)
                sigma.Add(c);
            sigma.Add('ñ');
            sigma.Add(' ');
            sigma.Add('-');
            sigma.Add(',');
            sigma.Add('\n');
            return sigma;
        }

        public static bool IsInAlphabet(char c)
        {
            return IsLetter(c) || c == ' ' || c == '-' || IsDelimiter(c);
        }

        // ---- checking states ----

        public bool IsPrefixState(int q)
        {
            return q >= 0 && q < Nodes.Count;
        }

        public bool IsFullWord(int q)
        {
            return IsPrefixState(q) && Nodes[q].Ingredient != null;
        }

        // states where a new word starts
        public bool IsBetweenWords(int q)
        {
            return q == START || q == ACCEPT || q == REJECT;
        }

        // the transition function delta(q, c)
        public int NextState(int q, char c)
        {
            // after q_acc or q_rej we start again like in q_e
            if (q == ACCEPT || q == REJECT)
                q = START;

            if (q == START)
            {
                // skip spaces and empty items like ",,"
                if (c == ' ' || c == '-' || IsDelimiter(c))
                    return START;
                if (Nodes[START].Next.ContainsKey(c))
                    return Nodes[START].Next[c];
                return DEAD;
            }

            if (q == DEAD)
            {
                if (IsDelimiter(c))
                    return REJECT;
                return DEAD;
            }

            // q is a prefix state
            if (IsDelimiter(c))
            {
                if (Nodes[q].Ingredient != null)
                    return ACCEPT;
                return REJECT;
            }

            if (Nodes[q].Next.ContainsKey(c))
                return Nodes[q].Next[c];
            return DEAD;
        }

        public string StateName(int q)
        {
            if (q == START) return "q_ε";
            if (q == DEAD) return "dead";
            if (q == ACCEPT) return "q_acc";
            if (q == REJECT) return "q_rej";
            return "q_" + Nodes[q].Prefix.Replace(' ', '␣');
        }

        public List<string> GetSuggestions(int q)
        {
            if (IsPrefixState(q))
                return Nodes[q].Words;
            return new List<string>();
        }
    }
}
