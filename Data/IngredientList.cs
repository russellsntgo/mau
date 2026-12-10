namespace Mau.Data
{
    // The ingredient words (lexicon) that the recognizer knows.
    // Each word, English or Filipino, points to one main ingredient name.
    // Example: "bawang" -> "garlic", "garlic" -> "garlic"
    //
    // The main names are the ingredients used in Data/mau_recipes.json (50 recipes
    // from Panlasang Pinoy). DishList reads every ingredient line of a recipe and
    // finds the words from this list in it, ex. "2 lbs pork belly" -> pork.
    public static class IngredientList
    {
        // key = word the user types, value = main ingredient name
        public static Dictionary<string, string> Words = new Dictionary<string, string>();

        // the main ingredient names only
        public static List<string> MainNames = new List<string>();

        static IngredientList()
        {
            // meat
            Add("chicken", "manok", "chicken breast", "chicken leg");
            // all pork cuts are counted as pork
            Add("pork", "baboy", "karneng baboy", "pork belly", "liempo", "pork shoulder", "kasim",
                "ground pork", "giniling", "minced pork", "pork chop", "pig leg", "pata",
                "pig ear", "pork ear", "pig snout", "maskara", "bagnet");
            Add("beef", "baka", "karneng baka", "beef shank", "kenchi", "beef sirloin", "beef chuck");
            Add("oxtail", "buntot ng baka");
            Add("liver", "atay", "pig liver", "pork liver");
            Add("pork blood", "dugo", "dugo ng baboy");
            Add("pork rind", "chicharon", "chicharron", "sitsaron");
            Add("hotdog", "hot dog");
            Add("luncheon meat", "spam");
            Add("chinese sausage", "lap cheong", "chorizo");

            // fish, seafood and eggs
            Add("milkfish", "bangus");
            Add("fish", "isda", "tilapia", "red snapper", "pompano");
            Add("shrimp", "hipon");
            Add("egg", "itlog");
            Add("quail egg", "itlog ng pugo", "pugo");

            // sauces and condiments
            Add("soy sauce", "toyo");
            Add("vinegar", "suka", "white vinegar", "cane vinegar", "sukang iloco", "sukang paombong");
            Add("fish sauce", "patis");
            Add("shrimp paste", "bagoong", "bagoong alamang", "alamang", "balaw");
            Add("anchovy sauce", "bagoong isda", "bagoong balayan");
            Add("oyster sauce");
            Add("tomato sauce", "salsa de tomate");
            Add("spaghetti sauce");
            Add("banana ketchup", "ketchup");
            Add("liver spread", "reno");
            Add("peanut butter");
            Add("mayonnaise", "mayo");
            Add("liquid seasoning");
            Add("magic sarap");
            Add("bouillon cube", "pork cube", "beef cube", "chicken cube", "pork bouillon cube", "chicken powder", "broth cube");
            Add("beef broth", "beef stock");
            Add("chicken broth", "chicken stock");
            Add("coconut milk", "gata", "ginataang gulay mix");
            Add("coconut cream", "kakang gata");
            Add("milk", "gatas", "evaporated milk", "fresh milk", "evap");
            Add("butter", "mantikilya", "margarine");
            Add("cheese", "keso", "cheddar");
            Add("chicken oil");
            Add("cooking oil", "mantika", "oil", "vegetable oil");
            Add("sesame oil");
            Add("sesame seeds", "linga");
            Add("lemon lime soda", "sprite", "soda");
            Add("pineapple juice");

            // spices and seasonings
            Add("garlic", "bawang");
            Add("garlic powder");
            Add("onion", "sibuyas");
            Add("ginger", "luya");
            Add("green onion", "dahon ng sibuyas", "spring onion", "scallion");
            Add("lemongrass", "tanglad");
            Add("black pepper", "paminta", "pepper", "peppercorn", "pamintang buo");
            Add("bay leaf", "laurel", "dahon ng laurel");
            Add("star anise", "sanke");
            Add("annatto", "atsuete", "achuete");
            Add("curry powder", "curry");
            Add("turmeric", "luyang dilaw");
            Add("safflower", "kasubha");
            Add("chili", "sili", "siling labuyo", "chili pepper", "serrano pepper", "chili flakes", "cayenne", "cayenne pepper");
            Add("long green chili", "siling haba", "siling pansigang", "finger chili", "long green pepper", "long green chili pepper");
            Add("chili leaves", "dahon ng sili", "hot pepper leaves");
            Add("salt", "asin");
            Add("sugar", "asukal", "white sugar");
            Add("brown sugar", "asukal na pula", "muscovado");
            Add("calamansi", "kalamansi");
            Add("lemon", "limon");
            Add("lime", "dayap");
            Add("tamarind", "sampalok", "sampaloc", "sinigang mix", "sinigang sa sampaloc mix",
                "tamarind leaves", "young tamarind leaves", "dahon ng sampalok");
            Add("black beans", "tausi");
            Add("olives", "olive");
            Add("ice", "yelo", "ice cube");

            // vegetables
            Add("tomato", "kamatis");
            Add("potato", "patatas");
            Add("sweet potato", "kamote");
            Add("carrot", "karot");
            Add("bell pepper", "capsicum");
            Add("string beans", "sitaw", "snake beans");
            Add("eggplant", "talong");
            Add("broccoli");
            Add("tofu", "tokwa", "tofu cubes");
            Add("kangkong", "water spinach");
            Add("spinach", "alugbati");
            Add("bok choy", "pechay");
            Add("cabbage", "repolyo");
            Add("radish", "labanos", "daikon");
            Add("okra");
            Add("squash", "kalabasa", "calabaza");
            Add("bitter gourd", "ampalaya", "bitter melon");
            Add("chayote", "sayote");
            Add("green papaya", "papaya");
            Add("malunggay", "moringa");
            Add("taro leaves", "dahon ng gabi", "gabi leaves");
            Add("banana blossom", "puso ng saging");
            Add("saba banana", "saging na saba", "saba");
            Add("corn", "mais");
            Add("baby corn");
            Add("green peas", "gisantes", "peas");
            Add("snow peas", "sitsaro", "snap peas");
            Add("cauliflower");
            Add("celery", "kintsay");
            Add("parsley", "perehil");
            Add("mung beans", "munggo", "monggo", "mongo");
            Add("peanuts", "mani", "peanut");

            // noodles, rice and others
            Add("lumpia wrapper", "spring roll wrapper");
            Add("rice noodles", "bihon", "pancit bihon");
            Add("canton noodles", "pancit canton", "canton", "egg noodles", "flour stick noodles");
            Add("spaghetti noodles", "spaghetti", "spaghetti pasta");
            Add("macaroni", "elbow macaroni");
            Add("rice", "bigas", "jasmine rice", "ground rice");
            Add("glutinous rice", "malagkit", "malagkit na bigas", "sweet rice");
            Add("cornstarch", "gawgaw");
            Add("water", "tubig", "rice wash", "hugas bigas");
        }

        // first name is the main name, the rest are other names for it
        private static void Add(string mainName, params string[] otherNames)
        {
            MainNames.Add(mainName);
            Words.Add(mainName, mainName); // Add() will crash if a word is added twice
            foreach (string word in otherNames)
            {
                Words.Add(word, mainName);
            }
        }
    }
}
