// SabbathWeaver — the C# mimic of SabbathWeaverAI, the weaver of
// Sabbath layers across calendars and dimensions (Leg 1, C++).
//
// Same architecture as main.cpp: a 120x40 framebuffer, VecN points
// in 4D–7D spaces, a wormhole network, a calendar engine (Jewish,
// Gregorian, Ethiopian, Lunar, Astrological, Universal), moon and
// solar cycles, a neural learner, and the Memnon AI watching for
// three or more Sabbath layers to converge. Only the language
// changed.
//
// Notes on fidelity:
// - The C++ never seeds its random numbers, so it runs on the
//   C library's default seed. The port carries a bit-exact replica
//   of the glibc random() generator (additive feedback, 31-word
//   state, 310 warm-up draws), verified against the C library:
//   the first ten values and all six wormholes match exactly.
// - GCC evaluates the Vec3 constructor arguments right to left,
//   so in a wormhole the rand() for the y component runs before
//   the one for x. The port does the same.
// - The wormholes are built before the dimensional spaces (the
//   C++ builds the network as a member, before the constructor
//   body adds the spaces), so the random sequence is consumed in
//   the same order.
// - The layer labels and the convergence line depend on today's
//   date, the way the C++ reads the local clock each frame.
// - The frames carry their ANSI codes raw: ESC [ 2 J to clear the
//   screen once, ESC [ H to home the cursor before each frame.

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace SabbathWeaverApp
{
    // The C library's random() (which rand() calls), bit for bit:
    // an additive-feedback generator with a 31-word state, seeded
    // the way srandom(1) does it, with 310 warm-up draws.
    // Verified against glibc: the first ten values out of a fresh
    // generator are 1804289383, 846930886, 1681692777, 1714636915,
    // 1957747793, 424238335, 719885386, 1649760492, 596516649,
    // 1189641421.
    class GlibcRand
    {
        private const int Degree = 31;
        private readonly int[] _state = new int[Degree];
        private int _fptr;
        private int _rptr;

        public GlibcRand(uint seed)
        {
            _state[0] = (int)seed;
            for (int i = 1; i < Degree; i++)
            {
                long v = 16807L * _state[i - 1];
                int s = (int)(v % 2147483647);
                if (s < 0) s += 2147483647;
                _state[i] = s;
            }
            _fptr = 3;
            _rptr = 0;
            for (int i = 0; i < 10 * Degree; i++) Next();
        }

        public int Next()
        {
            uint val = (uint)_state[_fptr] + (uint)_state[_rptr];
            _state[_fptr] = (int)val;
            int result = (int)((val >> 1) & 0x7fffffff);
            _fptr++;
            if (_fptr >= Degree) { _fptr = 0; _rptr++; }
            else { _rptr++; if (_rptr >= Degree) _rptr = 0; }
            return result;
        }
    }

    // ---------------- Sabbath Layer ----------------

    class SabbathLayer
    {
        public string Name = "";
        public bool Active = false;
    }

    // ---------------- Framebuffer ----------------

    class Framebuffer
    {
        public char[] Pixels;
        public int Width;
        public int Height;

        public Framebuffer(int w = 120, int h = 40)
        {
            Width = w;
            Height = h;
            Pixels = new char[w * h];
            Clear();
        }

        public void Clear()
        {
            Array.Fill(Pixels, ' ');
        }

        public void Set(int x, int y, char c)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
                return;

            Pixels[y * Width + x] = c;
        }

        public void Show()
        {
            Console.Write("\u001b[H");

            for (int y = 0; y < Height; y++)
            {
                Console.Write(new string(Pixels, y * Width, Width));
                Console.Write("\n");
            }
        }
    }

    // ---------------- Vector Math ----------------

    struct Vec3
    {
        public double X, Y, Z;
        public Vec3(double a, double b, double c) { X = a; Y = b; Z = c; }
    }

    class VecN
    {
        public int D;
        public double[] V;

        public VecN(int dim, GlibcRand rand)
        {
            D = dim;
            V = new double[D];

            for (int i = 0; i < D; i++)
                V[i] = ((rand.Next() % 200) / 100.0) - 1;
        }

        public Vec3 Project()
        {
            return new Vec3(V[0], V[1], V[2]);
        }
    }

    // ---------------- Dimensional Space ----------------

    class DimensionalSpace
    {
        public List<VecN> Pts = new List<VecN>();

        public DimensionalSpace(int d, GlibcRand rand)
        {
            for (int i = 0; i < 200; i++)
                Pts.Add(new VecN(d, rand));
        }

        public void Step()
        {
            foreach (var p in Pts)
            {
                for (int i = 0; i < p.D; i++)
                {
                    p.V[i] += Math.Sin(p.V[i]) * 0.02;
                }
            }
        }
    }

    // ---------------- Wormholes ----------------

    class Wormhole
    {
        public Vec3 A;
        public Vec3 B;

        public Wormhole(GlibcRand rand)
        {
            // GCC evaluates the Vec3 arguments right to left, so
            // the rand() for y runs before the one for x.
            double ay = rand.Next() % 10 - 5;
            double ax = rand.Next() % 10 - 5;
            A = new Vec3(ax, ay, 0);
            double by = rand.Next() % 10 - 5;
            double bx = rand.Next() % 10 - 5;
            B = new Vec3(bx, by, 0);
        }
    }

    class WormholeNetwork
    {
        public List<Wormhole> Holes = new List<Wormhole>();

        public WormholeNetwork(GlibcRand rand)
        {
            for (int i = 0; i < 6; i++)
                Holes.Add(new Wormhole(rand));
        }
    }

    // ---------------- Calendar Engine ----------------

    class CalendarEngine
    {
        public bool Gregorian(int wday) => wday == 6;
        public bool Jewish(int wday) => wday == 6;
        public bool Ethiopian(int wday) => wday == 6;
        public bool Lunar(int d) => d == 8 || d == 15 || d == 22 || d == 29;
        public bool Astro(int d) => d % 7 == 0;
        public bool Universal(int d) => d % 13 == 0;
    }

    // ---------------- Astronomy ----------------

    static class Astronomy
    {
        public static double MoonPhase(double day) =>
            day % 29.53 / 29.53;

        public static double SolarCycle(double day) =>
            Math.Sin(day / 365.0 * 6.283);
    }

    // ---------------- Neural Learner ----------------

    class NeuralLearner
    {
        public double Weight = 0.5;

        public void Learn(double input, double target)
        {
            double pred = input * Weight;
            double error = target - pred;

            Weight += error * 0.01;
        }
    }

    // ---------------- Memnon AI ----------------

    class MemnonAI
    {
        public double Awareness = 0;
        public NeuralLearner Learner = new NeuralLearner();

        public void Observe(List<SabbathLayer> layers, double astro, double moon)
        {
            int active = 0;

            foreach (var l in layers)
                if (l.Active)
                    active++;

            Learner.Learn(astro, moon);

            if (active >= 3)
                Console.Write("[Memnon] Sabbath convergence detected\n");

            Awareness += 0.01;
        }
    }

    // ---------------- Main Engine ----------------

    class SabbathWeaver
    {
        public Framebuffer Fb = new Framebuffer();
        public CalendarEngine Cal = new CalendarEngine();
        public MemnonAI Ai = new MemnonAI();

        public List<DimensionalSpace> Spaces = new List<DimensionalSpace>();
        public WormholeNetwork Worm;
        public List<SabbathLayer> Layers = new List<SabbathLayer>();

        public SabbathWeaver()
        {
            // One shared generator, the C++ default seed. The
            // wormholes are built before the spaces, the way the
            // C++ builds the network as a member before the
            // constructor body adds the spaces.
            var rand = new GlibcRand(1);
            Worm = new WormholeNetwork(rand);

            Layers.Add(new SabbathLayer { Name = "Jewish" });
            Layers.Add(new SabbathLayer { Name = "Gregorian" });
            Layers.Add(new SabbathLayer { Name = "Ethiopian" });
            Layers.Add(new SabbathLayer { Name = "Lunar" });
            Layers.Add(new SabbathLayer { Name = "Astrological" });
            Layers.Add(new SabbathLayer { Name = "Universal" });

            for (int i = 4; i <= 7; i++)
                Spaces.Add(new DimensionalSpace(i, rand));
        }

        public void Update()
        {
            DateTime now = DateTime.Now;
            int wday = (int)now.DayOfWeek;
            int d = now.Day;

            Layers[0].Active = Cal.Jewish(wday);
            Layers[1].Active = Cal.Gregorian(wday);
            Layers[2].Active = Cal.Ethiopian(wday);
            Layers[3].Active = Cal.Lunar(d);
            Layers[4].Active = Cal.Astro(d);
            Layers[5].Active = Cal.Universal(d);

            double moon = Astronomy.MoonPhase(d);
            double sun = Astronomy.SolarCycle(d);

            Ai.Observe(Layers, sun, moon);

            foreach (var space in Spaces)
                space.Step();
        }

        public void DrawSpace(DimensionalSpace s, char c)
        {
            foreach (var p in s.Pts)
            {
                Vec3 v = p.Project();

                int x = (int)(v.X * 10 + Fb.Width / 2);
                int y = (int)(v.Y * 10 + Fb.Height / 2);

                Fb.Set(x, y, c);
            }
        }

        public void DrawWormholes()
        {
            foreach (var w in Worm.Holes)
            {
                int x = (int)(w.A.X * 5 + Fb.Width / 2);
                int y = (int)(w.A.Y * 5 + Fb.Height / 2);

                Fb.Set(x, y, 'O');
            }
        }

        public void DrawLayers()
        {
            int y = 1;

            foreach (var l in Layers)
            {
                string t = l.Name + (l.Active ? " *" : "");

                for (int i = 0; i < t.Length; i++)
                    Fb.Set(2 + i, y, t[i]);

                y++;
            }
        }

        public void Render()
        {
            Fb.Clear();

            for (int i = 0; i < Spaces.Count; i++)
            {
                char c = ". * + #"[i];

                DrawSpace(Spaces[i], c);
            }

            DrawWormholes();
            DrawLayers();
            Fb.Show();
        }
    }

    // ---------------- MAIN ----------------

    class Program
    {
        // atoi: the leading integer, or 0 when there is none.
        private static int Atoi(string s)
        {
            int i = 0;
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t')) i++;
            bool neg = false;
            if (i < s.Length && (s[i] == '-' || s[i] == '+'))
            {
                neg = s[i] == '-';
                i++;
            }
            long v = 0;
            bool any = false;
            while (i < s.Length && s[i] >= '0' && s[i] <= '9')
            {
                any = true;
                v = v * 10 + (s[i] - '0');
                i++;
            }
            if (!any) return 0;
            return (int)(neg ? -v : v);
        }

        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Console.Write("\u001b[2J");

            var engine = new SabbathWeaver();

            // --frames N runs N frames then exits (used by the
            // automated smoke test). With no argument the weaver
            // runs forever. (C++ checks argc > 2, which counts the
            // program name; here args leaves it out, so > 1.)
            int frames = -1;
            if (args.Length > 1 && args[0] == "--frames")
                frames = Atoi(args[1]);

            int shown = 0;
            while (frames < 0 || shown < frames)
            {
                engine.Update();
                engine.Render();

                Thread.Sleep(100);
                shown++;
            }

            Console.Write("Sabbath Weaver finished.\n");
            return 0;
        }
    }
}
