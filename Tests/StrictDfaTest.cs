using Mau.Data;
using Mau.DFA;

namespace Mau.Tests
{
    // Checks that R, N and M are strict (complete) DFAs:
    // - one start state
    // - for EVERY state and EVERY input symbol there is exactly one next state
    // - the next state is always a real state of the machine (no missing transitions)
    // - every state can be reached from the start state
    public static class StrictDfaTest
    {
        public static int Run()
        {
            int failed = 0;
            IngredientRecognizer R = MauMachine.R;
            DishNarrowingMachine N = MauMachine.N;
            List<char> sigma = IngredientRecognizer.Alphabet();

            // ---------------- R ----------------
            int total = R.TotalStates();

            // every word in the lexicon only uses letters, space and hyphen from the alphabet
            foreach (string word in IngredientList.Words.Keys)
            {
                foreach (char c in word)
                {
                    if (!(IngredientRecognizer.IsLetter(c) || c == ' ' || c == '-'))
                    {
                        failed++;
                        Console.WriteLine("  R: '" + word + "' has a symbol outside the alphabet");
                    }
                }
            }

            // delta(q, c) must be a real state for every q and every c
            int transitions = 0;
            for (int q = 0; q < total; q++)
            {
                foreach (char c in sigma)
                {
                    int next = R.NextState(q, c);
                    transitions++;
                    if (next < 0 || next >= total)
                    {
                        failed++;
                        Console.WriteLine("  R: missing transition from " + R.StateName(q) + " on '" + c + "'");
                    }

                    // only a comma or Enter right after a complete name may go to q_acc
                    if (next == R.ACCEPT)
                    {
                        int from = (q == R.ACCEPT || q == R.REJECT) ? IngredientRecognizer.START : q;
                        if (!IngredientRecognizer.IsDelimiter(c) || !R.IsFullWord(from))
                        {
                            failed++;
                            Console.WriteLine("  R: wrong move to q_acc from " + R.StateName(q));
                        }
                    }
                }
            }

            // every state of R can be reached from q_e (BFS)
            bool[] seenR = new bool[total];
            Queue<int> queueR = new Queue<int>();
            seenR[IngredientRecognizer.START] = true;
            queueR.Enqueue(IngredientRecognizer.START);
            int reachedR = 1;
            while (queueR.Count > 0)
            {
                int q = queueR.Dequeue();
                foreach (char c in sigma)
                {
                    int next = R.NextState(q, c);
                    if (!seenR[next])
                    {
                        seenR[next] = true;
                        reachedR++;
                        queueR.Enqueue(next);
                    }
                }
            }
            if (reachedR != total)
            {
                failed++;
                Console.WriteLine("  R: only " + reachedR + " of " + total + " states can be reached");
            }

            Console.WriteLine("R: " + total + " states x " + sigma.Count + " symbols = " + transitions
                + " transitions, all defined; " + reachedR + " states reachable");

            // ---------------- N ----------------
            // BFS from D over all the ingredients
            HashSet<ulong> seenN = new HashSet<ulong>();
            Queue<ulong> queueN = new Queue<ulong>();
            seenN.Add(N.AllDishes);
            queueN.Enqueue(N.AllDishes);
            long transitionsN = 0;
            while (queueN.Count > 0)
            {
                ulong c = queueN.Dequeue();
                foreach (string x in IngredientList.MainNames)
                {
                    ulong next = N.NextState(c, x);
                    transitionsN++;

                    // the new set must be part of the old set (N can only remove dishes)
                    if ((next & ~c) != 0)
                    {
                        failed++;
                        Console.WriteLine("  N: a dish was added on " + x);
                    }
                    // the empty set is a trap
                    if (c == 0 && next != 0)
                    {
                        failed++;
                        Console.WriteLine("  N: left the empty set on " + x);
                    }
                    if (seenN.Add(next))
                        queueN.Enqueue(next);
                }
            }

            int accepting = 0;
            foreach (ulong c in seenN)
            {
                if (DishNarrowingMachine.IsAccepting(c))
                    accepting++;
            }

            Console.WriteLine("N: " + seenN.Count + " reachable states x " + IngredientList.MainNames.Count
                + " ingredients = " + transitionsN + " transitions, all defined; "
                + accepting + " accepting, 1 trap state (∅)");

            // ---------------- M = R x N ----------------
            // the state of M is (q, C, held space). BFS over every reachable state and every symbol.
            HashSet<(int, ulong, bool)> seenM = new HashSet<(int, ulong, bool)>();
            Queue<(int, ulong, bool)> queueM = new Queue<(int, ulong, bool)>();
            var startM = (IngredientRecognizer.START, N.AllDishes, false);
            seenM.Add(startM);
            queueM.Enqueue(startM);
            long transitionsM = 0;
            while (queueM.Count > 0)
            {
                var (q, c, space) = queueM.Dequeue();
                foreach (char ch in sigma)
                {
                    MauMachine m = new MauMachine();
                    m.Q = q;
                    m.C = c;
                    m.HasSpace = space;
                    m.ReadChar(ch, 0);
                    transitionsM++;

                    if (m.Q < 0 || m.Q >= total || !seenN.Contains(m.C))
                    {
                        failed++;
                        Console.WriteLine("  M: bad move from (" + R.StateName(q) + ", ...) on '" + ch + "'");
                    }

                    var next = (m.Q, m.C, m.HasSpace);
                    if (seenM.Add(next))
                        queueM.Enqueue(next);
                }
            }

            Console.WriteLine("M: " + seenM.Count + " reachable states x " + sigma.Count + " symbols = "
                + transitionsM + " transitions, all defined");

            return failed;
        }
    }
}
