// Cloaking — the C# mimic of Cloaking_CAI, the Cloak Simulation
// Engine (Leg 1, C++).
//
// Same architecture as CLOAKINGC_AI.cpp: a small neural network
// that steers a cloak field, a phase shifter, a particle VFX
// system, and a simulation that runs three threads (physics,
// AI, raster) for five seconds. Only the language changed.
//
// Notes on fidelity:
// - All arithmetic is float, the way the C++ is: MathF for the
//   trig and exponentials, so the network and the field fill in
//   the same values.
// - The three threads keep the C++ rhythm: physics every 100 ms,
//   AI every 500 ms, raster every 200 ms, and the whole run stops
//   after five seconds. The running flag is volatile, the way the
//   C++ uses an atomic bool.
// - The visible output is the banner, the cloak activating and
//   deactivating, and the phase layer ticking 1..6, 0, 1.. —
//   twenty-five ticks in the five seconds. The VFX spawn is never
//   called by the simulation, so no particle line ever prints,
//   and the AI threat never tops 0.8, so the high-threat line
//   never prints either. Both are ported anyway, exactly as
//   written.

using System;
using System.Collections.Generic;
using System.Threading;

namespace CloakingApp
{
    // ==================== VECTOR ====================
    struct Vector3 { public float X, Y, Z; }

    // ==================== CLAMP ====================
    static class Util
    {
        public static float Clamp(float v, float lo, float hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }

    // ==================== SIMPLE NEURAL NETWORK ====================
    class NeuralNetwork
    {
        private readonly List<float> _w1, _w2;
        private readonly int _in, _hidden, _out;

        private static float Sigmoid(float x) => 1f / (1f + MathF.Exp(-x));

        public NeuralNetwork(int i, int h, int o)
        {
            _in = i; _hidden = h; _out = o;
            _w1 = new List<float>(new float[_in * _hidden]);
            _w2 = new List<float>(new float[_hidden * _out]);
            for (int k = 0; k < _w1.Count; k++) _w1[k] = 0.5f;
            for (int k = 0; k < _w2.Count; k++) _w2[k] = 0.5f;
        }

        public List<float> Forward(List<float> input)
        {
            var h = new List<float>(new float[_hidden]);
            var o = new List<float>(new float[_out]);
            for (int i = 0; i < _hidden; i++)
                for (int j = 0; j < _in; j++)
                    h[i] += input[j] * _w1[j * _hidden + i];
            for (int i = 0; i < _hidden; i++) h[i] = Sigmoid(h[i]);
            for (int i = 0; i < _out; i++)
                for (int j = 0; j < _hidden; j++)
                    o[i] += h[j] * _w2[j * _out + i];
            for (int i = 0; i < _out; i++) o[i] = Sigmoid(o[i]);
            return o;
        }
    }

    // ==================== CLOAK FIELD ====================
    class CloakField
    {
        private const int Grid = 16;
        private readonly List<float> _field;
        private float _transparency = 0.3f, _refraction = 0.07f;
        private bool _active = false;

        public CloakField()
        {
            _field = new List<float>(new float[Grid * Grid * Grid]);
        }

        public void Activate()
        {
            _active = true;
            Console.Write("[CLOAK] Activated\n");
        }

        public void Deactivate()
        {
            _active = false;
            Console.Write("[CLOAK] Deactivated\n");
        }

        public bool IsActive() => _active;

        public void SetTransparency(float t) => _transparency = Util.Clamp(t, 0f, 1f);
        public void SetRefraction(float r) => _refraction = Util.Clamp(r, 0f, 1f);
        public float GetTransparency() => _transparency;

        public void Rasterize()
        {
            if (!_active) return;
            for (int x = 0; x < Grid; x++)
                for (int y = 0; y < Grid; y++)
                    for (int z = 0; z < Grid; z++)
                    {
                        float d = MathF.Sqrt(x * x + y * y + z * z) * 0.05f;
                        _field[x + Grid * (y + Grid * z)] =
                            MathF.Sin(x * 0.3f) * MathF.Cos(y * 0.3f) * MathF.Sin(z * 0.3f) / (1f + d);
                    }
        }
    }

    // ==================== CLOAK AI ====================
    class CloakAI
    {
        private readonly NeuralNetwork _net;
        private float _brightness = 0.5f, _threat = 0f;

        public CloakAI()
        {
            _net = new NeuralNetwork(3, 6, 2);
        }

        public void Analyze(float b)
        {
            _brightness = b;
            _threat = MathF.Abs(b - 0.5f) * 2f;
        }

        public void Adjust(CloakField cloak)
        {
            var o = _net.Forward(new List<float> { _brightness, _threat, cloak.GetTransparency() });
            cloak.SetTransparency(0.1f + o[0] * 0.4f);
            cloak.SetRefraction(0.02f + o[1] * 0.1f);
            if (_threat > 0.8f) Console.Write("[AI] High threat stealth mode\n");
        }
    }

    // ==================== PHASE SHIFT ====================
    class PhaseShift
    {
        private int _layer = 0;

        public void Shift()
        {
            _layer = (_layer + 1) % 7;
            Console.Write("[PHASE] Layer " + _layer + "\n");
        }
    }

    // ==================== VFX ====================
    class VFX
    {
        struct Particle { public Vector3 Pos, Vel; public float Life; }

        private readonly List<Particle> _particles = new List<Particle>();
        private readonly Random _random = new Random();

        public void Spawn(int count = 5)
        {
            for (int i = 0; i < count; i++)
            {
                var p = new Particle();
                p.Pos = new Vector3 { X = 0, Y = 0, Z = 0 };
                p.Vel = new Vector3
                {
                    X = (float)_random.NextDouble() - 0.5f,
                    Y = (float)_random.NextDouble() - 0.5f,
                    Z = (float)_random.NextDouble() - 0.5f
                };
                p.Life = 1f;
                _particles.Add(p);
            }
        }

        public void Update(float dt)
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                var p = _particles[i];
                p.Pos.X += p.Vel.X * dt;
                p.Pos.Y += p.Vel.Y * dt;
                p.Pos.Z += p.Vel.Z * dt;
                p.Life -= dt;
                _particles[i] = p;
            }
            _particles.RemoveAll(p => p.Life <= 0f);
        }

        public void Render()
        {
            if (_particles.Count > 0)
                Console.Write("[VFX] particles " + _particles.Count + "\n");
        }
    }

    // ==================== SIMULATION ====================
    class Simulation
    {
        private readonly CloakField _cloak = new CloakField();
        private readonly CloakAI _ai = new CloakAI();
        private readonly PhaseShift _phase = new PhaseShift();
        private readonly VFX _vfx = new VFX();
        private volatile bool _running = false;
        private Thread? _physicsThread, _aiThread, _rasterThread;

        public void PhysicsLoop()
        {
            while (_running)
            {
                _vfx.Update(0.1f);
                _vfx.Render();
                Thread.Sleep(100);
            }
        }

        public void AiLoop()
        {
            int step = 0;
            while (_running)
            {
                float brightness = 0.3f + (MathF.Sin(step * 0.5f) + 1) * 0.25f;
                _ai.Analyze(brightness);
                _ai.Adjust(_cloak);
                Thread.Sleep(500);
                step++;
            }
        }

        public void RasterLoop()
        {
            while (_running)
            {
                _cloak.Rasterize();
                _phase.Shift();
                Thread.Sleep(200);
            }
        }

        public void Run()
        {
            Console.Write("\n=== CLOAK SIMULATION ENGINE ===\n");
            _cloak.Activate();
            _running = true;

            _physicsThread = new Thread(PhysicsLoop);
            _aiThread = new Thread(AiLoop);
            _rasterThread = new Thread(RasterLoop);
            _physicsThread.Start();
            _aiThread.Start();
            _rasterThread.Start();

            Thread.Sleep(5000); // run for 5 seconds

            _running = false;
            _physicsThread.Join();
            _aiThread.Join();
            _rasterThread.Join();

            _cloak.Deactivate();
            Console.Write("Simulation finished\n");
        }
    }

    // ==================== MAIN ====================
    class Program
    {
        static int Main()
        {
            var sim = new Simulation();
            sim.Run();
            return 0;
        }
    }
}
