// Qt — the C# mimic of QT (Leg 1, C++), the Quantum
// Theory Engine.
//
// Same architecture as the C++: a state made of labelled
// components with amplitudes, a normalize that divides by
// the square root of the sum of the squared amplitudes,
// and a measure that draws a random number and collapses
// the state to the one it falls in.
//
// Notes on fidelity:
// - The randomness is the same generator in both. The C++
//   seeds a Mersenne Twister from the operating system;
//   the port carries a bit-exact mt19937 — the same
//   624-word state, the same twist, the same tempering —
//   seeded the same way, and the same uniform draw on
//   top of it. The draw is the one libstdc++ makes: two
//   32-bit words combined low word first, divided by
//   2^64. With a fixed seed both programs pick the same
//   state; with a random seed both pick State0 about
//   31 times in 100, State1 about 55, and State2 about
//   14, because the probabilities are 9, 16 and 4 parts
//   in 29.
// - Amplitudes print in the C++ default format, six
//   significant digits: 0.557086, 0.742781, 0.371391.
//   Those are 3, 4 and 2 over the square root of 29.
// - The collapsed state keeps its normalized amplitude.
//   It is not re-normalized to 1.0; the program never
//   says it is.
// - Measuring an empty state returns an empty string,
//   and normalizing a state whose amplitudes are all
//   zero leaves it alone — both ported, both proved by
//   the test driver.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;

namespace QtApp
{
    // The C++ default double format: 6 significant digits.
    static class Fmt
    {
        public static string G6(double v)
        {
            if (double.IsNaN(v)) return "nan";
            if (double.IsPositiveInfinity(v)) return "inf";
            if (double.IsNegativeInfinity(v)) return "-inf";
            return v.ToString("G6", CultureInfo.InvariantCulture).Replace("E", "e");
        }
    }

    // ===============================
    // mt19937 — the Mersenne Twister, as the C++ standard
    // specifies it: 624 words of state, seeded by
    // 1812433253 times the xor-shifted previous word,
    // the twist with the 0x9908b0df matrix, and the
    // tempering. The first outputs for the default seed
    // 5489 are 3499211612, 581869302, 3890346734, ...
    // ===============================
    class Mt19937
    {
        private const int N = 624;
        private const int M = 397;
        private const uint MatrixA = 0x9908b0df;
        private const uint UpperMask = 0x80000000;
        private const uint LowerMask = 0x7fffffff;

        private readonly uint[] _mt = new uint[N];
        private int _index;

        public Mt19937(uint seed)
        {
            Seed(seed);
        }

        public void Seed(uint seed)
        {
            _mt[0] = seed;
            for (int i = 1; i < N; i++)
            {
                _mt[i] = 1812433253u * (_mt[i - 1] ^ (_mt[i - 1] >> 30)) + (uint)i;
            }
            _index = N;
        }

        public uint NextUInt32()
        {
            if (_index >= N)
            {
                Twist();
            }

            uint y = _mt[_index++];

            // Tempering
            y ^= y >> 11;
            y ^= (y << 7) & 0x9d2c5680;
            y ^= (y << 15) & 0xefc60000;
            y ^= y >> 18;

            return y;
        }

        private void Twist()
        {
            for (int i = 0; i < N; i++)
            {
                uint y = (_mt[i] & UpperMask) | (_mt[(i + 1) % N] & LowerMask);
                _mt[i] = _mt[(i + M) % N] ^ (y >> 1);
                if ((y & 1) != 0)
                {
                    _mt[i] ^= MatrixA;
                }
            }
            _index = 0;
        }

        // uniform_real_distribution<double> over this engine,
        // the way libstdc++ draws it: two 32-bit words,
        // combined low word first, divided by 2^64.
        public double NextUniform(double min, double max)
        {
            uint u0 = NextUInt32();
            uint u1 = NextUInt32();
            double r = ((double)u1 * 4294967296.0 + (double)u0) / 18446744073709551616.0;
            return min + (max - min) * r;
        }
    }

    // ===============================
    // QTState
    // ===============================
    struct StateComponent
    {
        public string Label;
        public double Amplitude;
    }

    class QTState
    {
        private List<StateComponent> _states = new List<StateComponent>();
        private Mt19937 _rng;

        public QTState()
        {
            // Seeded from the operating system, the way
            // std::random_device seeds the C++ engine.
            byte[] seedBytes = new byte[4];
            RandomNumberGenerator.Fill(seedBytes);
            uint seed = BitConverter.ToUInt32(seedBytes, 0);
            _rng = new Mt19937(seed);
        }

        // Fixed seed, for the test driver.
        public QTState(uint seed)
        {
            _rng = new Mt19937(seed);
        }

        public void AddState(string label, double amplitude)
        {
            _states.Add(new StateComponent { Label = label, Amplitude = amplitude });
        }

        public void Normalize()
        {
            double total = 0.0;

            foreach (StateComponent state in _states)
            {
                total += state.Amplitude * state.Amplitude;
            }

            if (total == 0.0)
                return;

            double magnitude = Math.Sqrt(total);

            for (int i = 0; i < _states.Count; i++)
            {
                StateComponent s = _states[i];
                s.Amplitude /= magnitude;
                _states[i] = s;
            }
        }

        public List<StateComponent> GetStates() => _states;

        public void Clear()
        {
            _states.Clear();
        }

        public string Measure()
        {
            if (_states.Count == 0)
                return "";

            // Compute cumulative probabilities
            var cumulative = new List<double>();
            double sum = 0.0;
            foreach (StateComponent state in _states)
            {
                sum += state.Amplitude * state.Amplitude; // probability = amplitude^2
                cumulative.Add(sum);
            }

            // Generate random number
            double r = _rng.NextUniform(0.0, sum);

            // Find which state r falls into
            for (int i = 0; i < cumulative.Count; ++i)
            {
                if (r <= cumulative[i])
                {
                    // Collapse: keep only this state
                    StateComponent collapsed = _states[i];
                    _states.Clear();
                    _states.Add(collapsed);
                    return collapsed.Label;
                }
            }

            // Fallback (should never happen)
            return _states[_states.Count - 1].Label;
        }
    }

    // ===============================
    // Main
    // ===============================
    class Program
    {
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--test")
            {
                TestDriver.Run();
                return 0;
            }

            var myState = new QTState();

            // Add example states
            myState.AddState("State0", 3.0);
            myState.AddState("State1", 4.0);
            myState.AddState("State2", 2.0);

            // Normalize amplitudes
            myState.Normalize();

            Console.Write("Before measurement:\n");
            foreach (StateComponent state in myState.GetStates())
            {
                Console.Write(state.Label + " : " + Fmt.G6(state.Amplitude) + "\n");
            }

            // Perform measurement / collapse
            string observed = myState.Measure();

            Console.Write("\nAfter measurement (collapsed):\n");
            foreach (StateComponent state in myState.GetStates())
            {
                Console.Write(state.Label + " : " + Fmt.G6(state.Amplitude) + "\n");
            }

            Console.Write("\nObserved state: " + observed + "\n");

            Console.Write("Done.\n");

            return 0;
        }
    }

    // ===============================
    // Test driver — the engine itself, the draw, the
    // fixed-seed picks, the edges, and the statistics.
    // ===============================
    static class TestDriver
    {
        public static void Run()
        {
            Console.Write("=== mt19937 raw outputs ===\n");
            foreach (uint seed in new uint[] { 42, 12345, 5489 })
            {
                var eng = new Mt19937(seed);
                Console.Write("seed=" + seed + " raw:");
                for (int i = 0; i < 5; i++)
                    Console.Write(" " + eng.NextUInt32());
                Console.Write("\n");
            }

            Console.Write("=== uniform draws ===\n");
            foreach (uint seed in new uint[] { 42, 12345, 5489 })
            {
                var eng = new Mt19937(seed);
                Console.Write("seed=" + seed + " dist01:");
                for (int i = 0; i < 5; i++)
                    Console.Write(" " + eng.NextUniform(0.0, 1.0).ToString("R17", CultureInfo.InvariantCulture));
                Console.Write("\n");
            }

            Console.Write("=== fixed-seed measure picks ===\n");
            foreach (uint seed in new uint[] { 42, 12345, 5489, 1, 7, 999 })
            {
                var state = new QTState(seed);
                state.AddState("State0", 3.0);
                state.AddState("State1", 4.0);
                state.AddState("State2", 2.0);
                state.Normalize();
                Console.Write("seed=" + seed + " pick=" + state.Measure() + "\n");
            }

            Console.Write("=== edges ===\n");
            {
                var empty = new QTState(42);
                Console.Write("measure(empty)=[" + empty.Measure() + "]\n");

                var zeros = new QTState(42);
                zeros.AddState("Zero0", 0.0);
                zeros.AddState("Zero1", 0.0);
                zeros.Normalize();
                Console.Write("normalize(zeros):");
                foreach (StateComponent s in zeros.GetStates())
                    Console.Write(" " + s.Label + "=" + Fmt.G6(s.Amplitude));
                Console.Write("\n");

                var single = new QTState(42);
                single.AddState("Only", 5.0);
                single.Normalize();
                Console.Write("measure(single)=" + single.Measure() + " amp=" + Fmt.G6(single.GetStates()[0].Amplitude) + "\n");

                var cleared = new QTState(42);
                cleared.AddState("State0", 3.0);
                cleared.Clear();
                Console.Write("measure(after clear)=[" + cleared.Measure() + "]\n");
            }

            Console.Write("=== statistics (2000 measures) ===\n");
            {
                int[] counts = new int[3];
                for (int i = 0; i < 2000; i++)
                {
                    var state = new QTState();
                    state.AddState("State0", 3.0);
                    state.AddState("State1", 4.0);
                    state.AddState("State2", 2.0);
                    state.Normalize();
                    string pick = state.Measure();
                    if (pick == "State0") counts[0]++;
                    else if (pick == "State1") counts[1]++;
                    else if (pick == "State2") counts[2]++;
                }
                Console.Write("State0=" + counts[0] + " (" + (counts[0] / 20.0).ToString("F1", CultureInfo.InvariantCulture)
                    + "% of 2000, expect 31.0%)\n");
                Console.Write("State1=" + counts[1] + " (" + (counts[1] / 20.0).ToString("F1", CultureInfo.InvariantCulture)
                    + "% of 2000, expect 55.2%)\n");
                Console.Write("State2=" + counts[2] + " (" + (counts[2] / 20.0).ToString("F1", CultureInfo.InvariantCulture)
                    + "% of 2000, expect 13.8%)\n");
            }
        }
    }
}
