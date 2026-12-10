using Mau.Data;
using Mau.DFA;
using Mau.Models;

namespace Mau.Tests
{
    // Test cases from the "Testing the machine" part of our proposal.
    // To run: dotnet run -- --test
    public static class Tester
    {
        static int failed = 0;

        static void Check(bool ok, string name)
        {
            if (!ok)
            {
                failed++;
                Console.WriteLine("  FAILED: " + name);
            }
        }

        static List<string> DishNames(string text)
        {
            List<string> names = new List<string>();
            foreach (Dish d in MauMachine.N.GetDishes(MauMachine.RunText(text).C))
                names.Add(d.Name);
            return names;
        }

        // the folder with Mau.csproj (the tests can be run from the main folder or from Tests)
        public static string ProjectFolder()
        {
            string folder = Directory.GetCurrentDirectory();
            if (!File.Exists(Path.Combine(folder, "Mau.csproj")))
                folder = Path.GetFullPath(Path.Combine(folder, ".."));
            return folder;
        }

        public static int RunTests()
        {
            IngredientRecognizer R = MauMachine.R;
            DishNarrowingMachine N = MauMachine.N;

            // Test 1: every word in the list should be accepted
            foreach (string word in IngredientList.Words.Keys)
            {
                string[] endings = { ",", "\n", " ," };
                foreach (string end in endings)
                {
                    MauMachine m = MauMachine.RunText(word + end);
                    bool ok = m.Q == R.ACCEPT && m.Rules.Count == 1 && m.Rules[0].Ingredient == IngredientList.Words[word];
                    Check(ok, "test 1: " + word);
                }
            }
            Console.WriteLine("Test 1 done: all " + IngredientList.Words.Count + " words are accepted");

            // Test 2: unknown words should be rejected and the dishes should not change
            string[] badWords = { "chiken", "xyz", "bawan", "pork bely", "soy", "ba" };
            foreach (string word in badWords)
            {
                MauMachine before = MauMachine.RunText("garlic, ");
                MauMachine after = MauMachine.RunText("garlic, " + word + ",");
                Check(after.Q == R.REJECT && after.C == before.C && after.Warnings.Contains(word), "test 2: " + word);
            }
            Console.WriteLine("Test 2 done: unknown words are rejected");

            // Test 3 and 4: the order of ingredients should not matter,
            // and the result should be the same as a normal search
            Random random = new Random(302);
            for (int t = 0; t < 500; t++)
            {
                List<string> picked = new List<string>();
                int howMany = random.Next(1, 5);
                for (int i = 0; i < howMany; i++)
                    picked.Add(IngredientList.MainNames[random.Next(IngredientList.MainNames.Count)]);

                List<string> shuffled = picked.OrderBy(x => random.Next()).ToList();
                MauMachine a = MauMachine.RunText(string.Join(", ", picked) + ",");
                MauMachine b = MauMachine.RunText(string.Join("\n", shuffled) + "\n");
                Check(a.C == b.C, "test 3: " + string.Join(", ", picked));

                // normal search
                List<int> expected = new List<int>();
                foreach (Dish d in DishList.Dishes)
                {
                    bool hasAll = true;
                    foreach (string ing in picked)
                    {
                        if (!d.HasIngredient(ing))
                            hasAll = false;
                    }
                    if (hasAll)
                        expected.Add(d.Id);
                }
                List<int> actual = N.GetDishes(a.C).Select(d => d.Id).ToList();
                Check(expected.SequenceEqual(actual), "test 4: " + string.Join(", ", picked));
            }
            Console.WriteLine("Test 3 and 4 done: 500 random tests");

            // Test 5: deleting text then running again = typing the shorter text
            string text = "Manok, bawang, toyo, suka\nchiken, sibuyas,";
            for (int k = 0; k <= text.Length; k++)
            {
                MauMachine edited = MauMachine.RunText(text.Substring(0, k));
                MauMachine typed = new MauMachine();
                for (int i = 0; i < k; i++)
                    typed.ReadChar(text[i], i);
                Check(edited.Q == typed.Q && edited.C == typed.C, "test 5: length " + k);
            }
            Console.WriteLine("Test 5 done: editing works");

            // pork and beef cuts should count as pork and beef
            Check(DishNames("baboy,").Contains("Pork Adobo"), "baboy finds Pork Adobo");
            Check(DishNames("baboy,").Contains("Crispy Pata"), "baboy finds Crispy Pata");
            Check(DishNames("baboy, toyo, suka,").Contains("Pork Adobo"), "baboy, toyo, suka finds Pork Adobo");
            Check(DishNames("liempo,").SequenceEqual(DishNames("pork,")), "liempo is pork");
            Check(DishNames("baka,").Contains("Bulalo"), "baka finds Bulalo");
            Console.WriteLine("Pork and beef test done");

            // sample trace (Table 5)
            MauMachine trace = MauMachine.RunText("chicken, garlic, soy sauce\n");
            List<string> rules = trace.Rules.Select(r => r.Ingredient).ToList();
            Check(rules.SequenceEqual(new List<string> { "chicken", "garlic", "soy sauce" }), "Table 5 trace");

            // Test 6: R, N and M are strict DFAs (every state has a move for every symbol)
            failed += StrictDfaTest.Run();
            Console.WriteLine("Test 6 done: strict DFA check");

            // Test 7: the Dish Finder app on top of the machine
            failed += FinderTest.Run();

            Console.WriteLine();
            if (failed == 0)
                Console.WriteLine("All tests passed!");
            else
                Console.WriteLine(failed + " tests failed");
            Console.WriteLine("R has " + R.TotalStates() + " states, " + DishList.Dishes.Count + " dishes, "
                + IngredientList.Words.Count + " words for " + IngredientList.MainNames.Count + " ingredients");

            return failed == 0 ? 0 : 1;
        }
    }
}
