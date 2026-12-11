using Mau.Models;

namespace Mau.DFA
{
    // machine N. input = an ingredient, state = set C of dishes still possible
    // C is a ulong, bit i is dish d(i+1). delta(C, x) = C & Dish(x)
    public class DishNarrowingMachine
    {
        public List<Dish> Dishes;
        public ulong AllDishes;

        // ingredient -> bits of the dishes that use it
        private Dictionary<string, ulong> dishesWith = new Dictionary<string, ulong>();

        public DishNarrowingMachine(List<Dish> dishes)
        {
            Dishes = dishes;

            AllDishes = 0;
            for (int i = 0; i < dishes.Count; i++)
            {
                ulong bit = 1UL << i;
                AllDishes = AllDishes | bit;

                foreach (Ingredient ing in dishes[i].Ingredients)
                {
                    if (!dishesWith.ContainsKey(ing.Name))
                        dishesWith[ing.Name] = 0;
                    dishesWith[ing.Name] = dishesWith[ing.Name] | bit;
                }
            }
        }

        public ulong DishesWith(string ingredient)
        {
            if (dishesWith.ContainsKey(ingredient))
                return dishesWith[ingredient];
            return 0;
        }

        // delta
        public ulong NextState(ulong c, string ingredient)
        {
            return c & DishesWith(ingredient);
        }

        public static bool IsAccepting(ulong c)
        {
            return c != 0;
        }

        // count the 1 bits
        public static int CountDishes(ulong c)
        {
            int count = 0;
            while (c != 0)
            {
                count += (int)(c & 1);
                c = c >> 1;
            }
            return count;
        }

        public List<Dish> GetDishes(ulong c)
        {
            List<Dish> list = new List<Dish>();
            for (int i = 0; i < Dishes.Count; i++)
            {
                if ((c & (1UL << i)) != 0)
                    list.Add(Dishes[i]);
            }
            return list;
        }

        // prints it like {d1,d2,d5}
        public string SetToString(ulong c, int max)
        {
            if (c == 0)
                return "∅";

            List<Dish> list = GetDishes(c);
            if (c == AllDishes)
                return "D (all " + list.Count + ")";

            string text = "{";
            for (int i = 0; i < list.Count && i < max; i++)
            {
                if (i > 0) text += ",";
                text += list[i].Code;
            }
            if (list.Count > max)
                text += ",...";
            return text + "}";
        }
    }
}
