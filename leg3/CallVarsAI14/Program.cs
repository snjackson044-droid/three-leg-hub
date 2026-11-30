// CallVarsAI14 — the C# mimic of Call_VarsAI14 (Leg 1, C++),
// the Synthetic AI VR Engine.
//
// Same architecture as the C++: an AIEquationEngine with a
// TriangleLayer of three equations (Pythagorean, Area,
// Perimeter) that solves for a goal by recursion, an AIEngine
// with a line-at-a-time loop, a Memory of key and value pairs,
// an Orchestrator that dispatches commands, a Loop that ticks,
// a Rasterizer with a Bresenham line, and the VR pieces — a
// device with two eyes, a renderer with a copper colour, an
// engine that turns, and an input that says hello and goodbye.
// Only the language changed.
//
// Notes on fidelity:
// - main() is a straight line: initialize, solve "perimeter"
//   from a=3 and b=4, shut down. Solving for the perimeter
//   first solves for c — the Pythagorean gives 5 — and then
//   3 + 4 + 5 is 12. The shutdown line is printed by the
//   engine going out of scope, the way the C++ destructor
//   prints it.
// - The two math headers both define a Vec3 and a Matrix4 in
//   the C++ global namespace, and no C++ file includes both —
//   Math3D.h is included by nothing at all — so they live in
//   separate namespaces here: MathTypes (a flat 16-float
//   matrix, RotationY in degrees) and Math3D (a 4x4 matrix,
//   RotationY in radians, with Translation and Multiply).
//   Their cos(90°) artifacts differ, and both are kept:
//   MathTypes gives -4.37114e-08, Math3D gives 7.54979e-08.
// - The AIEngine's shutdown prints every time it is called,
//   with no guard, so constructing one, shutting it down,
//   and letting it go out of scope prints the line twice —
//   once from the call, once from the end of the scope.
// - The Orchestrator reads a command the way a string stream
//   does: two words, then the rest of the line, with one
//   leading space stripped from the value. "set name  Saul"
//   with two spaces keeps one of them. The word checks —
//   hello, how are you, who am i — are on the original line
//   and case-sensitive, so "Hello" with a capital H is not
//   a greeting.
// - The memory is saved as "key=value" lines, one per line.
//   The order they come out in is the map's own order in
//   each language, so a saved file is compared sorted.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CallVarsAI14App
{
    // The C++ default float format: 6 significant digits.
    // The C++ default double format, as used by the other
    // ports: 12 significant digits.
    static class Fmt
    {
        public static string G6(float v)
        {
            if (float.IsNaN(v)) return "nan";
            if (float.IsPositiveInfinity(v)) return "inf";
            if (float.IsNegativeInfinity(v)) return "-inf";
            return v.ToString("G6", CultureInfo.InvariantCulture).Replace("E", "e");
        }

        public static string G12(double v)
        {
            if (double.IsNaN(v)) return "nan";
            if (double.IsPositiveInfinity(v)) return "inf";
            if (double.IsNegativeInfinity(v)) return "-inf";
            return v.ToString("G12", CultureInfo.InvariantCulture).Replace("E", "e");
        }
    }

    // std::getline, one line at a time.
    class Cin
    {
        private readonly TextReader _in;
        private int _peeked = -2; // -2 = nothing buffered

        public Cin(TextReader input)
        {
            _in = input;
        }

        public string ReadLine()
        {
            var sb = new StringBuilder();
            while (true)
            {
                int c;
                if (_peeked != -2)
                {
                    c = _peeked;
                    _peeked = -2;
                }
                else
                {
                    c = _in.Read();
                }
                if (c == -1) break;
                if (c == '\n') break;
                sb.Append((char)c);
            }
            return sb.ToString();
        }
    }

    // ===============================
    // MathTypes.h — flat 16-float matrix, RotationY in degrees
    // ===============================
    namespace MathTypes
    {
        struct Vec3
        {
            public float X, Y, Z;

            public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }
            public Vec3() : this(0, 0, 0) { }
        }

        struct Matrix4
        {
            public float[] M; // 16 floats

            public Matrix4(float[] m) { M = m; }

            public static Matrix4 Identity()
            {
                float[] m = new float[16];
                m[0] = m[5] = m[10] = m[15] = 1.0f;
                return new Matrix4(m);
            }

            public static Matrix4 RotationY(float degrees)
            {
                float r = degrees * 0.01745329251f;
                Matrix4 mat = Identity();

                mat.M[0] = MathF.Cos(r);
                mat.M[2] = MathF.Sin(r);
                mat.M[8] = -MathF.Sin(r);
                mat.M[10] = MathF.Cos(r);

                return mat;
            }
        }
    }

    // ===============================
    // Math3D.h — 4x4 matrix, RotationY in radians
    // ===============================
    namespace Math3D
    {
        struct Vec3
        {
            public float X, Y, Z;

            public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }
            public Vec3() : this(0, 0, 0) { }

            public static Vec3 operator +(Vec3 a, Vec3 b) =>
                new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

            public static Vec3 operator -(Vec3 a, Vec3 b) =>
                new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

            public static Vec3 operator *(Vec3 v, float s) =>
                new Vec3(v.X * s, v.Y * s, v.Z * s);
        }

        struct Matrix4
        {
            public float[,] M; // 4x4

            public Matrix4(float[,] m) { M = m; }

            public static Matrix4 Identity()
            {
                float[,] m = new float[4, 4];
                for (int i = 0; i < 4; i++)
                    m[i, i] = 1.0f;
                return new Matrix4(m);
            }

            public static Matrix4 Translation(Vec3 t)
            {
                Matrix4 mat = Identity();
                mat.M[0, 3] = t.X;
                mat.M[1, 3] = t.Y;
                mat.M[2, 3] = t.Z;
                return mat;
            }

            public static Matrix4 RotationY(float angle)
            {
                Matrix4 mat = Identity();
                float c = MathF.Cos(angle);
                float s = MathF.Sin(angle);

                mat.M[0, 0] = c;
                mat.M[0, 2] = s;
                mat.M[2, 0] = -s;
                mat.M[2, 2] = c;

                return mat;
            }

            public Vec3 Multiply(Vec3 v)
            {
                Vec3 result = new Vec3();

                result.X = v.X * M[0, 0] + v.Y * M[0, 1] + v.Z * M[0, 2] + M[0, 3];
                result.Y = v.X * M[1, 0] + v.Y * M[1, 1] + v.Z * M[1, 2] + M[1, 3];
                result.Z = v.X * M[2, 0] + v.Y * M[2, 1] + v.Z * M[2, 2] + M[2, 3];

                return result;
            }
        }
    }

    // ===============================
    // State
    // ===============================
    struct State
    {
        public string CurrentMode;
    }

    // ===============================
    // Memory
    // ===============================
    class Memory
    {
        private Dictionary<string, string> _data = new Dictionary<string, string>();

        public void Store(string key, string value)
        {
            _data[key] = value;
        }

        public string Retrieve(string key)
        {
            if (_data.TryGetValue(key, out string value))
                return value;

            return "undefined";
        }

        public void SaveToFile(string filename)
        {
            using StreamWriter file = new StreamWriter(filename);
            foreach (KeyValuePair<string, string> pair in _data)
            {
                file.Write(pair.Key + "=" + pair.Value + "\n");
            }
        }

        public void LoadFromFile(string filename)
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(filename);
            }
            catch (Exception)
            {
                // A missing file loads as nothing.
                return;
            }

            foreach (string line in lines)
            {
                int pos = line.IndexOf('=');
                if (pos != -1)
                {
                    string key = line.Substring(0, pos);
                    string value = line.Substring(pos + 1);
                    _data[key] = value;
                }
            }
        }
    }

    // ===============================
    // Orchestrator
    // ===============================
    class Orchestrator
    {
        private Memory _memory = new Memory();
        private string _state = "";

        public void Initialize()
        {
            _memory.LoadFromFile("memory.txt");
            _state = "idle";
        }

        // operator>> for a word: skip whitespace, read to the
        // next whitespace. The rest of the line after the second
        // word is the value, with one leading space stripped.
        private static string ReadToken(string input, ref int pos)
        {
            while (pos < input.Length && char.IsWhiteSpace(input[pos]))
                ++pos;
            int start = pos;
            while (pos < input.Length && !char.IsWhiteSpace(input[pos]))
                ++pos;
            return input.Substring(start, pos - start);
        }

        public string Execute(string input)
        {
            int pos = 0;
            string command = ReadToken(input, ref pos);
            string key = ReadToken(input, ref pos);
            string value = pos < input.Length ? input.Substring(pos) : "";
            if (value.Length > 0 && value[0] == ' ')
                value = value.Substring(1);

            // STATE CONTROL
            if (command == "state")
            {
                if (key.Length > 0)
                {
                    _state = key;
                    return "State changed to " + _state;
                }
                return "Current state: " + _state;
            }

            // MEMORY COMMANDS
            if (command == "set" && key.Length > 0 && value.Length > 0)
            {
                _memory.Store(key, value);
                return key + " set to " + value;
            }

            if (command == "get" && key.Length > 0)
            {
                return _memory.Retrieve(key);
            }

            if (command == "save")
            {
                _memory.SaveToFile("memory.txt");
                return "Memory saved.";
            }

            if (command == "load")
            {
                _memory.LoadFromFile("memory.txt");
                return "Memory loaded.";
            }

            // INTELLIGENCE LAYER
            if (input.Contains("hello"))
            {
                string name = _memory.Retrieve("name");

                if (name != "undefined")
                    return "Hello, " + name + ". State: " + _state;

                return "Hello. I don't know your name yet.";
            }

            if (input.Contains("how are you"))
            {
                string mood = _memory.Retrieve("mood");

                if (mood != "undefined")
                    return "I am feeling " + mood + ".";

                return "I am operational.";
            }

            if (input.Contains("who am i"))
            {
                return _memory.Retrieve("name");
            }

            // STATE-BASED BEHAVIOR
            if (_state == "learning")
            {
                _memory.Store("last_input", input);
                return "Learning from input...";
            }

            if (_state == "idle")
            {
                return "Idle...";
            }

            return "Unknown command";
        }
    }

    // ===============================
    // Loop
    // ===============================
    class Loop
    {
        private State _state;

        public void Tick()
        {
            ProcessInput();
            Update();
            Output();
        }

        private void ProcessInput()
        {
            Console.Write("[Loop] Processing Input...\n");
        }

        private void Update()
        {
            Console.Write("[Loop] Updating State...\n");
        }

        private void Output()
        {
            Console.Write("[Loop] Outputting Results...\n");
        }
    }

    // ===============================
    // Rasterizer
    // ===============================
    struct Color
    {
        public byte R, G, B, A;

        public Color(byte r, byte g, byte b, byte a = 255)
        {
            R = r; G = g; B = b; A = a;
        }
    }

    struct Vec2
    {
        public float X, Y;

        public Vec2(float x, float y) { X = x; Y = y; }
        public Vec2() : this(0.0f, 0.0f) { }
    }

    class Rasterizer
    {
        private int _width;
        private int _height;
        private Color[] _buffer;

        public Rasterizer(int width, int height)
        {
            _width = width;
            _height = height;
            _buffer = new Color[width * height];
        }

        public void Clear(Color color)
        {
            for (int i = 0; i < _buffer.Length; i++)
            {
                _buffer[i] = color;
            }
        }

        private bool IsInside(int x, int y)
        {
            return x >= 0 && x < _width && y >= 0 && y < _height;
        }

        public void DrawPixel(int x, int y, Color color)
        {
            if (!IsInside(x, y)) return;

            _buffer[y * _width + x] = color;
        }

        // Bresenham Line Algorithm
        public void DrawLine(Vec2 p0, Vec2 p1, Color color)
        {
            int x0 = (int)p0.X;
            int y0 = (int)p0.Y;
            int x1 = (int)p1.X;
            int y1 = (int)p1.Y;

            int dx = Math.Abs(x1 - x0);
            int dy = Math.Abs(y1 - y0);

            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;

            int err = dx - dy;

            while (true)
            {
                DrawPixel(x0, y0, color);

                if (x0 == x1 && y0 == y1) break;

                int e2 = 2 * err;

                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }

                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        public Color[] GetBuffer()
        {
            return _buffer;
        }
    }

    // ===============================
    // VRDevice
    // ===============================
    enum EyeType
    {
        EyeLeft = 0,
        EyeRight = 1,
    }

    class VRDevice
    {
        private float _ipd; // interpupillary distance

        public VRDevice()
        {
            _ipd = 0.064f;
        }

        public MathTypes.Vec3 GetEyePosition(EyeType eye)
        {
            if (eye == EyeType.EyeLeft)
                return new MathTypes.Vec3(-_ipd * 0.5f, 0.0f, 0.0f);
            else
                return new MathTypes.Vec3(_ipd * 0.5f, 0.0f, 0.0f);
        }
    }

    // ===============================
    // VRRenderer
    // ===============================
    class VRRenderer
    {
        private MathTypes.Vec3 _copperColor = new MathTypes.Vec3();

        public void Initialize()
        {
            // Copper color (RGB normalized)
            _copperColor = new MathTypes.Vec3(0.72f, 0.45f, 0.20f);
        }

        public void RenderEye(MathTypes.Vec3 eyePos, float rotation)
        {
            MathTypes.Matrix4 rot = MathTypes.Matrix4.RotationY(rotation);

            Console.Write("Rendering Eye at ("
                + Fmt.G6(eyePos.X) + ", "
                + Fmt.G6(eyePos.Y) + ", "
                + Fmt.G6(eyePos.Z) + ") ");

            Console.Write("Rotation: " + Fmt.G6(rotation) + " degrees ");

            Console.Write("Color (Copper): ("
                + Fmt.G6(_copperColor.X) + ", "
                + Fmt.G6(_copperColor.Y) + ", "
                + Fmt.G6(_copperColor.Z) + ")\n");
        }
    }

    // ===============================
    // VREngine
    // ===============================
    class VREngine
    {
        private VRDevice _device = new VRDevice();
        private VRRenderer _renderer = new VRRenderer();

        private float _rotation; // 0 -> 360 degrees

        public VREngine()
        {
            _rotation = 0.0f;
        }

        public void Initialize()
        {
            _renderer.Initialize();
        }

        public void Update(float deltaTime)
        {
            _rotation += 90.0f * deltaTime;

            if (_rotation >= 360.0f)
                _rotation -= 360.0f;
        }

        public void Render()
        {
            _renderer.RenderEye(_device.GetEyePosition(EyeType.EyeLeft), _rotation);
            _renderer.RenderEye(_device.GetEyePosition(EyeType.EyeRight), _rotation);
        }
    }

    // ===============================
    // VRInput
    // ===============================
    class VRInput
    {
        public void Initialize()
        {
            Console.Write("VR Input Init\n");
        }

        public void Update()
        {
            // Placeholder
        }

        public void Shutdown()
        {
            Console.Write("VR Input Shutdown\n");
        }
    }

    // ===============================
    // AIEngine
    // ===============================
    class AIEngine : IDisposable
    {
        private bool _isRunning;
        private readonly Cin _cin;

        public AIEngine(TextReader input)
        {
            _cin = new Cin(input);
            _isRunning = false;
        }

        public AIEngine() : this(Console.In) { }

        public void Initialize()
        {
            Console.Write("Initializing AI Engine...\n");
            _isRunning = true;
        }

        public void Run()
        {
            Console.Write("AI Engine running. Type 'exit' to shut down.\n");
            while (_isRunning)
            {
                string input = _cin.ReadLine();
                if (input == "exit")
                {
                    Shutdown();
                }
                else
                {
                    ProcessInput(input);
                }
            }
        }

        public void ProcessInput(string input)
        {
            Console.Write("Processing input: " + input + "\n");
        }

        public void Shutdown()
        {
            // No guard here: the original prints every time.
            Console.Write("Shutting down AI Engine...\n");
            _isRunning = false;
        }

        public void Dispose()
        {
            // The C++ destructor shuts down too.
            Shutdown();
        }
    }

    // ===============================
    // TriangleLayer
    // ===============================
    class Equation
    {
        public string Name = "";
        public List<string> Inputs = new List<string>();
        public string Output = "";
        public Func<SortedDictionary<string, double>, double> Solve = _ => 0.0;
    }

    class TriangleLayer
    {
        public List<Equation> Equations = new List<Equation>();

        public void Initialize()
        {
            Equations.Clear();

            // ---------- Pythagorean ----------
            Equation pyth = new Equation
            {
                Name = "Pythagorean",
                Inputs = new List<string> { "a", "b" },
                Output = "c",
                Solve = vars =>
                {
                    double a = vars["a"];
                    double b = vars["b"];
                    double c = Math.Sqrt(a * a + b * b);
                    vars["c"] = c;
                    return c;
                },
            };
            Equations.Add(pyth);

            // ---------- Area ----------
            Equation area = new Equation
            {
                Name = "Area",
                Inputs = new List<string> { "base", "height" },
                Output = "area",
                Solve = vars =>
                {
                    double result = 0.5 * vars["base"] * vars["height"];
                    vars["area"] = result;
                    return result;
                },
            };
            Equations.Add(area);

            // ---------- Perimeter ----------
            Equation perim = new Equation
            {
                Name = "Perimeter",
                Inputs = new List<string> { "a", "b", "c" },
                Output = "perimeter",
                Solve = vars =>
                {
                    double result = vars["a"] + vars["b"] + vars["c"];
                    vars["perimeter"] = result;
                    return result;
                },
            };
            Equations.Add(perim);
        }
    }

    // ===============================
    // AIEquationEngine
    // ===============================
    class AIEquationEngine : IDisposable
    {
        private bool _isRunning;

        public TriangleLayer TriangleLayer = new TriangleLayer();

        public AIEquationEngine()
        {
            _isRunning = false;
        }

        public void Initialize()
        {
            Console.Write("Initializing Call_Vars Engine...\n");

            TriangleLayer.Initialize();

            _isRunning = true;

            Console.Write("Triangle Layer Loaded: "
                + TriangleLayer.Equations.Count
                + " equations.\n");
        }

        public void Shutdown()
        {
            if (_isRunning)
            {
                Console.Write("Shutting down Call_Vars Engine...\n");
                _isRunning = false;
            }
        }

        private bool TrySolve(SortedDictionary<string, double> vars, string goal)
        {
            if (vars.ContainsKey(goal))
            {
                return true;
            }

            foreach (Equation eq in TriangleLayer.Equations)
            {
                if (eq.Output == goal)
                {
                    bool ready = true;

                    foreach (string input in eq.Inputs)
                    {
                        if (!vars.ContainsKey(input))
                        {
                            if (!TrySolve(vars, input))
                            {
                                ready = false;
                                break;
                            }
                        }
                    }

                    if (ready)
                    {
                        Console.Write("Solving: " + eq.Name + "\n");
                        eq.Solve(vars);
                        return true;
                    }
                }
            }

            return false;
        }

        public double Solve(string goal, SortedDictionary<string, double> vars)
        {
            // The C++ takes vars by value, so the solve works
            // on a copy and the caller's map is untouched.
            var work = new SortedDictionary<string, double>(vars, StringComparer.Ordinal);

            Console.Write("\n--- Call_Vars Solve ---\n");

            if (TrySolve(work, goal))
            {
                Console.Write("Final Result (" + goal + "): "
                    + Fmt.G12(work[goal]) + "\n");
                return work[goal];
            }
            else
            {
                Console.Write("Could not solve for: " + goal + "\n");
                return 0.0;
            }
        }

        public void Dispose()
        {
            // The C++ destructor shuts down too.
            Shutdown();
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

            using (AIEquationEngine engine = new AIEquationEngine())
            {
                engine.Initialize();

                var vars = new SortedDictionary<string, double>(StringComparer.Ordinal);
                vars["a"] = 3;
                vars["b"] = 4;

                engine.Solve("perimeter", vars);
            }

            return 0;
        }
    }

    // ===============================
    // Test driver — the classes main() never calls, exercised
    // the same way as the C++ reference driver.
    // ===============================
    static class TestDriver
    {
        public static void Run()
        {
            Console.Write("=== AIEngine ===\n");
            using (AIEngine engine = new AIEngine())
            {
                engine.Initialize();
                engine.ProcessInput("hello world");
                engine.Shutdown();
            }
            Console.Write("=== AIEngine Run ===\n");
            using (AIEngine engine = new AIEngine(new StringReader("hello\nexit\n")))
            {
                engine.Initialize();
                engine.Run();
            }
            Console.Write("=== Orchestrator ===\n");
            {
                Orchestrator orch = new Orchestrator();
                orch.Initialize();
                Console.Write(orch.Execute("state") + "\n");
                Console.Write(orch.Execute("state learning") + "\n");
                Console.Write(orch.Execute("set name Saul") + "\n");
                Console.Write(orch.Execute("get name") + "\n");
                Console.Write(orch.Execute("get missing") + "\n");
                Console.Write(orch.Execute("hello") + "\n");
                Console.Write(orch.Execute("how are you") + "\n");
                Console.Write(orch.Execute("set mood happy") + "\n");
                Console.Write(orch.Execute("how are you") + "\n");
                Console.Write(orch.Execute("who am i") + "\n");
                Console.Write(orch.Execute("something else") + "\n");
                Console.Write(orch.Execute("state idle") + "\n");
                Console.Write(orch.Execute("anything") + "\n");
                Console.Write(orch.Execute("") + "\n");
                Console.Write(orch.Execute("Hello") + "\n");
                Console.Write(orch.Execute("save") + "\n");
                Console.Write(orch.Execute("set name  DoubleSpace") + "\n");
                Console.Write(orch.Execute("get name") + "\n");
                Console.Write(orch.Execute("load") + "\n");
                Console.Write(orch.Execute("get name") + "\n");
                Console.Write(orch.Execute("bogus") + "\n");
            }
            Console.Write("=== Loop ===\n");
            {
                Loop loop = new Loop();
                loop.Tick();
            }
            Console.Write("=== VREngine ===\n");
            {
                VREngine vr = new VREngine();
                vr.Initialize();
                vr.Update(1.0f);
                vr.Render();
                vr.Update(3.0f);
                vr.Render();
                vr.Update(1.0f);
                vr.Render();
            }
            Console.Write("=== VRInput ===\n");
            {
                VRInput input = new VRInput();
                input.Initialize();
                input.Update();
                input.Shutdown();
            }
            Console.Write("=== VRDevice ===\n");
            {
                VRDevice device = new VRDevice();
                MathTypes.Vec3 left = device.GetEyePosition(EyeType.EyeLeft);
                MathTypes.Vec3 right = device.GetEyePosition(EyeType.EyeRight);
                Console.Write("left=(" + Fmt.G6(left.X) + ", " + Fmt.G6(left.Y) + ", " + Fmt.G6(left.Z) + ")\n");
                Console.Write("right=(" + Fmt.G6(right.X) + ", " + Fmt.G6(right.Y) + ", " + Fmt.G6(right.Z) + ")\n");
            }
            Console.Write("=== Rasterizer ===\n");
            {
                Rasterizer rast = new Rasterizer(8, 4);
                rast.Clear(new Color(0, 0, 0));
                rast.DrawPixel(0, 0, new Color(255, 0, 0));
                rast.DrawPixel(7, 3, new Color(0, 255, 0));
                rast.DrawPixel(8, 4, new Color(0, 0, 255)); // outside, ignored
                rast.DrawLine(new Vec2(1, 1), new Vec2(6, 2), new Color(255, 255, 255));
                Color[] buf = rast.GetBuffer();
                for (int y = 0; y < 4; y++)
                {
                    for (int x = 0; x < 8; x++)
                    {
                        Color c = buf[y * 8 + x];
                        Console.Write(c.R != 0 || c.G != 0 || c.B != 0 ? '#' : '.');
                    }
                    Console.Write("\n");
                }
            }
            Console.Write("=== MathTypes RotationY(90) ===\n");
            {
                MathTypes.Matrix4 rot = MathTypes.Matrix4.RotationY(90.0f);
                for (int i = 0; i < 16; i++)
                {
                    Console.Write("m[" + i + "]=" + Fmt.G6(rot.M[i]) + "\n");
                }
            }
            Console.Write("=== Math3D ===\n");
            {
                Math3D.Matrix4 rot = Math3D.Matrix4.RotationY(1.5707963f);
                Console.Write("rot[0][0]=" + Fmt.G6(rot.M[0, 0]) + " rot[0][2]=" + Fmt.G6(rot.M[0, 2])
                    + " rot[2][0]=" + Fmt.G6(rot.M[2, 0]) + " rot[2][2]=" + Fmt.G6(rot.M[2, 2]) + "\n");
                Math3D.Vec3 v = new Math3D.Vec3(1.0f, 2.0f, 3.0f);
                Math3D.Vec3 t = rot.Multiply(v);
                Console.Write("rot*v=(" + Fmt.G6(t.X) + ", " + Fmt.G6(t.Y) + ", " + Fmt.G6(t.Z) + ")\n");
                Math3D.Matrix4 tr = Math3D.Matrix4.Translation(new Math3D.Vec3(10.0f, 20.0f, 30.0f));
                Math3D.Vec3 tv = tr.Multiply(v);
                Console.Write("tr*v=(" + Fmt.G6(tv.X) + ", " + Fmt.G6(tv.Y) + ", " + Fmt.G6(tv.Z) + ")\n");
                Math3D.Vec3 sum = v + new Math3D.Vec3(1.0f, 1.0f, 1.0f);
                Math3D.Vec3 diff = v - new Math3D.Vec3(1.0f, 1.0f, 1.0f);
                Math3D.Vec3 scaled = v * 2.0f;
                Console.Write("sum=(" + Fmt.G6(sum.X) + ", " + Fmt.G6(sum.Y) + ", " + Fmt.G6(sum.Z) + ")\n");
                Console.Write("diff=(" + Fmt.G6(diff.X) + ", " + Fmt.G6(diff.Y) + ", " + Fmt.G6(diff.Z) + ")\n");
                Console.Write("scaled=(" + Fmt.G6(scaled.X) + ", " + Fmt.G6(scaled.Y) + ", " + Fmt.G6(scaled.Z) + ")\n");
                Math3D.Matrix4 id = Math3D.Matrix4.Identity();
                Console.Write("id[1][1]=" + Fmt.G6(id.M[1, 1]) + " id[0][1]=" + Fmt.G6(id.M[0, 1]) + "\n");
            }
        }
    }
}
