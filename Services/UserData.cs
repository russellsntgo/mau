using System.Text.Json;
using Mau.Data;
using Microsoft.JSInterop;

namespace Mau.Services
{
    // one saved search (for Search History and to keep the current search after a refresh)
    public class SavedSearch
    {
        public long Id { get; set; }
        public DateTime Time { get; set; }
        public List<string> Included { get; set; } = new List<string>();
        public List<string> Excluded { get; set; } = new List<string>();
        public int MaxMinutes { get; set; }
        public string Method { get; set; } = "";
    }

    public class DishFeedback
    {
        public int DishId { get; set; }
        public int Vote { get; set; }         // 1 = thumbs up, -1 = thumbs down, 0 = none
        public bool Cooked { get; set; }
        public DateTime? CookedOn { get; set; }
    }

    // a dish the user opened (clicked)
    public class OpenedDish
    {
        public int DishId { get; set; }
        public DateTime Time { get; set; }
    }

    // everything we save in the browser
    public class SavedData
    {
        public int Version { get; set; } = UserData.VERSION;
        public List<SavedSearch> History { get; set; } = new List<SavedSearch>();
        public List<DishFeedback> Feedback { get; set; } = new List<DishFeedback>();
        public List<OpenedDish> Opened { get; set; } = new List<OpenedDish>();
        public SavedSearch? Current { get; set; }
    }

    // Search history, dishes opened and feedback.
    // There is no server database, so this is saved in the browser's localStorage.
    // It stays on this browser only (not synced to other devices) and is gone if the
    // browser data is cleared.
    public class UserData
    {
        public const int VERSION = 2; // 2 = the dishes from mau_recipes.json
        const string KEY = "mau-user-data";
        const int MAX_HISTORY = 30;

        IJSRuntime js;
        SavedData data = new SavedData();

        public bool Loaded = false;
        public string Error = "";
        public event Action? Changed;

        public UserData(IJSRuntime js)
        {
            this.js = js;
        }

        public List<SavedSearch> History { get { return data.History; } }
        public List<OpenedDish> Opened { get { return data.Opened; } }
        public SavedSearch? Current { get { return data.Current; } }

        // ---------- load and save ----------

        public async Task LoadAsync()
        {
            if (Loaded)
                return;
            try
            {
                string? json = await js.InvokeAsync<string?>("localStorage.getItem", KEY);
                string problem;
                data = Parse(json, out problem);
                if (problem != "")
                    Error = problem;
            }
            catch (Exception)
            {
                Error = "Could not read saved data from this browser. Your history will only last until you close the tab.";
            }
            Loaded = true;
            Changed?.Invoke();
        }

        public async Task SaveAsync()
        {
            Changed?.Invoke();
            if (!Loaded)
                return; // don't overwrite saved data that we did not read yet
            try
            {
                data.Feedback.RemoveAll(f => f.Vote == 0 && !f.Cooked); // don't save empty feedback
                string json = JsonSerializer.Serialize(data);
                await js.InvokeVoidAsync("localStorage.setItem", KEY, json);
            }
            catch (Exception)
            {
                Error = "Could not save to this browser's storage. Your changes will only last until you close the tab.";
                Changed?.Invoke();
            }
        }

        // reads the saved json. bad or old data is thrown away so the app never crashes
        public static SavedData Parse(string? json, out string problem)
        {
            problem = "";
            if (string.IsNullOrWhiteSpace(json))
                return new SavedData();

            SavedData? saved;
            try
            {
                saved = JsonSerializer.Deserialize<SavedData>(json);
            }
            catch (JsonException)
            {
                saved = null;
            }

            if (saved == null || saved.Version != VERSION)
            {
                problem = "Your saved data was old or could not be read, so it was reset.";
                return new SavedData();
            }

            // fix missing lists
            if (saved.History == null) saved.History = new List<SavedSearch>();
            if (saved.Feedback == null) saved.Feedback = new List<DishFeedback>();
            if (saved.Opened == null) saved.Opened = new List<OpenedDish>();

            // remove ingredients and dishes that do not exist anymore
            saved.Feedback.RemoveAll(f => f == null || f.DishId < 1 || f.DishId > DishList.Dishes.Count);
            saved.Opened.RemoveAll(o => o == null || o.DishId < 1 || o.DishId > DishList.Dishes.Count);
            saved.History.RemoveAll(h => h == null);
            foreach (SavedSearch h in saved.History)
                FixSearch(h);
            if (saved.Current != null)
                FixSearch(saved.Current);

            return saved;
        }

        static void FixSearch(SavedSearch s)
        {
            if (s.Included == null) s.Included = new List<string>();
            if (s.Excluded == null) s.Excluded = new List<string>();
            if (s.Method == null) s.Method = "";
            s.Included.RemoveAll(i => !IngredientList.MainNames.Contains(i));
            s.Excluded.RemoveAll(i => !IngredientList.MainNames.Contains(i));
        }

        // ---------- feedback ----------

        // the feedback of a dish (a new one is added if there is none yet)
        public DishFeedback GetFeedback(int dishId)
        {
            foreach (DishFeedback f in data.Feedback)
            {
                if (f.DishId == dishId)
                    return f;
            }
            DishFeedback added = new DishFeedback();
            added.DishId = dishId;
            data.Feedback.Add(added);
            return added;
        }

        // click the same vote again to remove it
        public async Task SetVote(int dishId, int vote)
        {
            DishFeedback f = GetFeedback(dishId);
            if (f.Vote == vote)
                f.Vote = 0;
            else
                f.Vote = vote;
            await SaveAsync();
        }

        public async Task ToggleCooked(int dishId)
        {
            DishFeedback f = GetFeedback(dishId);
            f.Cooked = !f.Cooked;
            if (f.Cooked)
                f.CookedOn = DateTime.Now;
            else
                f.CookedOn = null;
            await SaveAsync();
        }

        // small score used only to break ties in the ranking
        // thumbs up = +2, thumbs down = -2, cooked = +1
        public Dictionary<int, int> FeedbackScores()
        {
            Dictionary<int, int> scores = new Dictionary<int, int>();
            foreach (DishFeedback f in data.Feedback)
            {
                int score = f.Vote * 2;
                if (f.Cooked) score += 1;
                scores[f.DishId] = score;
            }
            return scores;
        }

        // ---------- dishes opened and cooked ----------

        // newest first, each dish only once
        public async Task AddOpened(int dishId)
        {
            data.Opened.RemoveAll(o => o.DishId == dishId);
            OpenedDish o = new OpenedDish();
            o.DishId = dishId;
            o.Time = DateTime.Now;
            data.Opened.Insert(0, o);
            if (data.Opened.Count > MAX_HISTORY)
                data.Opened.RemoveAt(data.Opened.Count - 1);
            await SaveAsync();
        }

        public async Task ClearOpened()
        {
            data.Opened.Clear();
            await SaveAsync();
        }

        // dishes marked "I cooked this", newest first
        public List<DishFeedback> CookedDishes()
        {
            return data.Feedback.Where(f => f.Cooked).OrderByDescending(f => f.CookedOn).ToList();
        }

        // ---------- search history ----------

        // saves the search to the history. if id is the entry we saved last time, that
        // entry is updated, so typing 5 ingredients does not make 5 history entries.
        // returns the id of the entry (0 = nothing saved)
        public async Task<long> SaveSearch(SavedSearch search, long id)
        {
            data.Current = search;
            data.History.RemoveAll(h => h.Id == id);

            if (search.Included.Count == 0 && search.Excluded.Count == 0)
            {
                await SaveAsync();
                return 0;
            }

            if (id == 0)
                id = DateTime.Now.Ticks;

            SavedSearch entry = new SavedSearch();
            entry.Id = id;
            entry.Time = DateTime.Now;
            entry.Included = new List<string>(search.Included);
            entry.Excluded = new List<string>(search.Excluded);
            entry.MaxMinutes = search.MaxMinutes;
            entry.Method = search.Method;

            // the same search again: remove the older one
            data.History.RemoveAll(h => SameSearch(h, entry));
            data.History.Insert(0, entry);
            if (data.History.Count > MAX_HISTORY)
                data.History.RemoveAt(data.History.Count - 1);

            await SaveAsync();
            return id;
        }

        public async Task DeleteHistory(SavedSearch entry)
        {
            data.History.Remove(entry);
            await SaveAsync();
        }

        public async Task ClearHistory()
        {
            data.History.Clear();
            await SaveAsync();
        }

        public static bool SameSearch(SavedSearch a, SavedSearch b)
        {
            return a.Included.OrderBy(x => x).SequenceEqual(b.Included.OrderBy(x => x))
                && a.Excluded.OrderBy(x => x).SequenceEqual(b.Excluded.OrderBy(x => x))
                && a.MaxMinutes == b.MaxMinutes
                && a.Method == b.Method;
        }
    }
}
