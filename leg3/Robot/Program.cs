// Robot — the C# mimic of RobotEngine (Leg 1, C++).
//
// Same architecture as the C++: a small AI character
// with a mood that drifts toward what it perceives, and
// a particle system that spawns two particles a tick
// and lets them age. Five ticks, ten lines.
//
// Notes on fidelity:
// - Everything is float, and the float arithmetic is the
//   same in both: the mood starts at 0.5, each tick adds
//   (sin(i * 0.1) - 0.5) * 0.1, and it is clamped to
//   [0, 1]. The moods come out 0.45, 0.409983, 0.37985,
//   0.359402, 0.348344 in both — the sine pulls the mood
//   down a little less each tick as the angle grows, so
//   the mood falls and levels off.
// - The particles' lives are never printed, and their
//   positions never move from the origin. They are
//   carried anyway, because the system is the system:
//   each particle is born with a life of 1.0 and loses
//   0.1 a tick, so after the five ticks the first pair
//   is at 0.5 and the last pair at 0.9.
// - The mood prints in the C++ default format, six
//   significant digits.

using System;
using System.Collections.Generic;
using System.Globalization;

namespace RobotApp
{
    // The C++ default float format: 6 significant digits.
    static class Fmt
    {
        public static string G6(float v)
        {
            if (float.IsNaN(v)) return "nan";
            if (float.IsPositiveInfinity(v)) return "inf";
            if (float.IsNegativeInfinity(v)) return "-inf";
            return v.ToString("G6", CultureInfo.InvariantCulture).Replace("E", "e");
        }
    }

    // Simple vector
    struct Vec3
    {
        public float X, Y, Z;

        public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }
    }

    // Minimal AICharacter
    class AICharacter
    {
        public float Mood = 0.5f;

        public void Perceive(float env)
        {
            Mood += (env - 0.5f) * 0.1f;
            if (Mood < 0) Mood = 0; else if (Mood > 1) Mood = 1;
        }

        public void Think()
        {
            Console.Write("Mood: " + Fmt.G6(Mood) + "\n");
        }
    }

    // Minimal Particle
    struct Particle
    {
        public Vec3 Pos;
        public float Life;
    }

    // Minimal ParticleSystem
    class ParticleSystem
    {
        public List<Particle> Particles = new List<Particle>();

        public void Spawn(int n)
        {
            for (int i = 0; i < n; i++)
                Particles.Add(new Particle { Pos = new Vec3(0, 0, 0), Life = 1.0f });
        }

        public void Update()
        {
            for (int i = 0; i < Particles.Count; i++)
            {
                Particle p = Particles[i];
                p.Life -= 0.1f;
                Particles[i] = p;
            }
        }
    }

    class Program
    {
        static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--test")
            {
                TestDriver.Run();
                return 0;
            }

            var ai = new AICharacter();
            var ps = new ParticleSystem();
            for (int i = 0; i < 5; i++)
            {
                ai.Perceive(MathF.Sin(i * 0.1f));
                ai.Think();
                ps.Spawn(2);
                ps.Update();
                Console.Write("Particles: " + ps.Particles.Count + "\n");
            }
            return 0;
        }
    }

    // ===============================
    // Test driver — the clamp at both ends, the particle
    // lives the program never prints, and a longer run.
    // ===============================
    static class TestDriver
    {
        public static void Run()
        {
            Console.Write("=== clamp ===\n");
            {
                var ai = new AICharacter();
                for (int i = 0; i < 11; i++) ai.Perceive(1.0f);
                Console.Write("after 11x perceive(1.0): mood=" + Fmt.G6(ai.Mood) + "\n");

                var ai2 = new AICharacter();
                for (int i = 0; i < 11; i++) ai2.Perceive(0.0f);
                Console.Write("after 11x perceive(0.0): mood=" + Fmt.G6(ai2.Mood) + "\n");

                var ai3 = new AICharacter();
                ai3.Perceive(0.5f);
                Console.Write("after perceive(0.5): mood=" + Fmt.G6(ai3.Mood) + "\n");
            }

            Console.Write("=== particle lives ===\n");
            {
                var ps = new ParticleSystem();
                ps.Spawn(3);
                ps.Update();
                ps.Update();
                Console.Write("3 spawned, 2 updates: lives=");
                foreach (Particle p in ps.Particles)
                    Console.Write(" " + Fmt.G6(p.Life));
                Console.Write(" positions=");
                foreach (Particle p in ps.Particles)
                    Console.Write(" (" + Fmt.G6(p.Pos.X) + "," + Fmt.G6(p.Pos.Y) + "," + Fmt.G6(p.Pos.Z) + ")");
                Console.Write("\n");
            }

            Console.Write("=== longer run (10 ticks) ===\n");
            {
                var ai = new AICharacter();
                var ps = new ParticleSystem();
                for (int i = 0; i < 10; i++)
                {
                    ai.Perceive(MathF.Sin(i * 0.1f));
                    ai.Think();
                    ps.Spawn(2);
                    ps.Update();
                    Console.Write("Particles: " + ps.Particles.Count + "\n");
                }
                Console.Write("first particle life=" + Fmt.G6(ps.Particles[0].Life)
                    + " last particle life=" + Fmt.G6(ps.Particles[ps.Particles.Count - 1].Life) + "\n");
            }

            Console.Write("=== sin values ===\n");
            for (int i = 0; i < 5; i++)
                Console.Write("sin(" + Fmt.G6(i * 0.1f) + ")=" + Fmt.G6(MathF.Sin(i * 0.1f)) + "\n");
        }
    }
}
