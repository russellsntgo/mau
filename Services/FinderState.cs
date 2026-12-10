using Mau.Finder;

namespace Mau.Services
{
    // an ingredient chip in the Dish Finder
    public class Chip
    {
        public string Ingredient = "";   // main name, ex. "soy sauce"
        public string Typed = "";        // what the user typed, ex. "toyo"
        public bool Excluded;            // true = avoid this ingredient

        public string Label()
        {
            return IngredientParser.Label(Typed, Ingredient);
        }
    }

    // something the user typed that R did not accept
    public class UnknownEntry
    {
        public string Typed = "";
        public string? Suggestion;      // "did you mean" word, null if none or dismissed
        public bool Excluded;           // typed as "no ..."
    }

    // The current search of the Dish Finder.
    // It is kept for the whole visit (one per browser tab), so the search is still
    // there after opening a recipe and going back.
    public class FinderState
    {
        public List<Chip> Chips = new List<Chip>();
        public List<UnknownEntry> Unknown = new List<UnknownEntry>();
        public int MaxMinutes = 0;
        public string Method = "";
        public string InputText = "";
        public string Sort = "best";      // "best", "missing" or "time"
        public bool ShowAll = false;      // "Browse all dishes"

        // "chiken -> chicken" suggestions the user closed, so we don't show them again

        public bool Touched = false;     // the user changed something in this visit
        public long HistoryId = 0;       // history entry that is being updated

        public List<string> Included()
        {
            return Chips.Where(c => !c.Excluded).Select(c => c.Ingredient).ToList();
        }

        public List<string> Excluded()
        {
            return Chips.Where(c => c.Excluded).Select(c => c.Ingredient).ToList();
        }

        public Chip? FindChip(string ingredient)
        {
            return Chips.FirstOrDefault(c => c.Ingredient == ingredient);
        }

        public SavedSearch ToSaved()
        {
            SavedSearch s = new SavedSearch();
            s.Included = Included();
            s.Excluded = Excluded();
            s.MaxMinutes = MaxMinutes;
            s.Method = Method;
            return s;
        }

        public void LoadFrom(SavedSearch s)
        {
            Chips.Clear();
            foreach (string ing in s.Included)
                Chips.Add(new Chip { Ingredient = ing, Typed = ing });
            foreach (string ing in s.Excluded)
                Chips.Add(new Chip { Ingredient = ing, Typed = ing, Excluded = true });
            Unknown.Clear();
            MaxMinutes = s.MaxMinutes;
            Method = s.Method ?? "";
            InputText = "";
        }

        public SearchInput ToInput(Dictionary<int, int> feedback)
        {
            SearchInput input = new SearchInput();
            input.Included = Included();
            input.Excluded = Excluded();
            input.MaxMinutes = MaxMinutes;
            input.Method = Method;
            input.Feedback = feedback;
            return input;
        }
    }
}
