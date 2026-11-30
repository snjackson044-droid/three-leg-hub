// XrHolodeck — the C# mimic of XrHolodeck, the 3D–7D Extended
// Reality / Multidimensional Simulation Engine (Leg 1, C++).
//
// Same architecture as XRHolodeckProject.cpp: VectorND (7 doubles),
// DimensionEngine (3–7 dimensions, plane rotation, projection to
// 3D), HoloObject, HoloCamera, HoloScene (objects, save/load with
// std::quoted names), SpatialSelector (nearest object), HoloRenderer
// (61x25 ASCII screen), HoloSystem (status), and the command-driven
// XrHolodeck (help/status/dimensions/add/move/rotate/hide/show/
// list/camera/cam_move/cam_look/select/render/save/load/quit).
// Only the language changed.
//
// Notes on fidelity:
// - Every number prints in the C++ default format (6 significant
//   digits, lowercase e), including the scene file, which the port
//   reads back the same way the C++ does.
// - Input is read the way C++ iostreams do: operator>> skips
//   whitespace and reads one word, int, or double (the longest
//   valid prefix, including inf/nan). Once any read fails the
//   stream stays failed, so the command loop breaks at the next
//   prompt — exactly like the original.
// - A failed numeric read leaves the value at 0 (C++11 behaviour),
//   and the command still runs with it before the loop breaks.
// - Scene files use std::quoted for names and types, and bools
//   print as 1/0. A failed load leaves the scene untouched.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace XrHolodeckApp
{
    // The C++ default double format: 6 significant digits.
    static class Fmt
    {
        public static string D(double v)
        {
            if (double.IsNaN(v)) return "nan";
            if (double.IsPositiveInfinity(v)) return "inf";
            if (double.IsNegativeInfinity(v)) return "-inf";
            return v.ToString("G6", CultureInfo.InvariantCulture).Replace("E", "e");
        }
    }

    // Reads the way C++ iostreams do: operator>> skips whitespace
    // and reads one word, int, or double token (the longest valid
    // prefix, including inf/nan). Once a read fails the stream
    // stays failed, the way failbit does — every later read fails
    // too. A failed numeric read leaves the value at 0.
    class Cin
    {
        private readonly TextReader _in;
        private int _peeked = -2; // -2 = nothing buffered
        private readonly List<int> _pushback = new List<int>(); // front = next char
        private bool _failed = false;

        public bool Failed => _failed;

        public Cin(TextReader input)
        {
            _in = input;
        }

        private int ReadChar()
        {
            if (_pushback.Count > 0)
            {
                int c = _pushback[0];
                _pushback.RemoveAt(0);
                return c;
            }
            if (_peeked != -2)
            {
                int c = _peeked;
                _peeked = -2;
                return c;
            }
            return _in.Read();
        }

        private int PeekChar()
        {
            if (_pushback.Count > 0) return _pushback[0];
            if (_peeked == -2) _peeked = _in.Read();
            return _peeked;
        }

        private void Unread(string s)
        {
            for (int i = s.Length - 1; i >= 0; i--)
                _pushback.Insert(0, (int)s[i]);
        }

        private static bool IsSpace(int c)
            => c == ' ' || c == '\t' || c == '\n' || c == '\v' || c == '\f' || c == '\r';

        private void SkipWhitespace()
        {
            if (_failed) return;
            while (true)
            {
                int c = PeekChar();
                if (c == -1 || !IsSpace(c)) return;
                ReadChar();
            }
        }

        // operator>> string: a whitespace-delimited word. null once
        // the stream is failed or at EOF.
        public string? ReadToken()
        {
            Console.Out.Flush();
            if (_failed) return null;
            SkipWhitespace();
            int c = PeekChar();
            if (c == -1) { _failed = true; return null; }
            var sb = new StringBuilder();
            while (true)
            {
                c = PeekChar();
                if (c == -1 || IsSpace(c)) break;
                ReadChar();
                sb.Append((char)c);
            }
            if (sb.Length == 0) { _failed = true; return null; }
            return sb.ToString();
        }

        // operator>> int: skip whitespace, optional sign, digits.
        public bool ReadInt(out int value)
        {
            value = 0;
            if (_failed) return false;
            SkipWhitespace();
            int c = PeekChar();
            if (c == -1) { _failed = true; return false; }
            bool neg = false;
            if (c == '+' || c == '-')
            {
                neg = c == '-';
                ReadChar();
                c = PeekChar();
            }
            if (c < '0' || c > '9') { _failed = true; return false; }
            long v = 0;
            while (true)
            {
                c = PeekChar();
                if (c < '0' || c > '9') break;
                ReadChar();
                v = v * 10 + (c - '0');
                if (v > 2147483648L) { _failed = true; return false; }
            }
            if (neg) v = -v;
            if (v > int.MaxValue || v < int.MinValue) { _failed = true; return false; }
            value = (int)v;
            return true;
        }

        // operator>> double: the longest valid prefix (decimal, inf,
        // nan). Characters past the prefix stay in the stream.
        public bool ReadDouble(out double value)
        {
            value = 0;
            if (_failed) return false;
            SkipWhitespace();
            int c = PeekChar();
            if (c == -1) { _failed = true; return false; }
            var run = new StringBuilder();
            while (true)
            {
                c = PeekChar();
                if (c == -1) break;
                char ch = (char)c;
                if ((ch >= '0' && ch <= '9') || ch == '.' || ch == 'e' || ch == 'E' ||
                    ch == '+' || ch == '-' || ch == 'i' || ch == 'I' || ch == 'n' || ch == 'N' ||
                    ch == 'a' || ch == 'A' || ch == 'f' || ch == 'F')
                {
                    ReadChar();
                    run.Append(ch);
                }
                else break;
            }
            if (run.Length == 0) { _failed = true; return false; }
            string s = run.ToString();
            for (int len = s.Length; len >= 1; len--)
            {
                string prefix = s.Substring(0, len);
                if (double.TryParse(prefix, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out double d))
                {
                    if (len < s.Length) Unread(s.Substring(len));
                    value = d;
                    return true;
                }
            }
            Unread(s);
            _failed = true;
            return false;
        }

        // operator>> bool: reads 0/1 (or true/false).
        public bool ReadBool(out bool value)
        {
            value = false;
            string? tok = ReadToken();
            if (tok == null) return false;
            if (tok == "1" || string.Equals(tok, "true", StringComparison.OrdinalIgnoreCase))
            {
                value = true;
                return true;
            }
            if (tok == "0" || string.Equals(tok, "false", StringComparison.OrdinalIgnoreCase))
            {
                value = false;
                return true;
            }
            if (long.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out long n))
            {
                value = n != 0;
                return true;
            }
            _failed = true;
            return false;
        }

        // std::quoted read: the quoted form when the next character
        // is '"', otherwise a plain word.
        public string? ReadQuoted()
        {
            if (_failed) return null;
            SkipWhitespace();
            int c = PeekChar();
            if (c == -1) { _failed = true; return null; }
            if (c != '"') return ReadToken();
            ReadChar(); // opening quote
            var sb = new StringBuilder();
            while (true)
            {
                c = ReadChar();
                if (c == -1) { _failed = true; return null; }
                if (c == '"') return sb.ToString();
                if (c == '\\')
                {
                    int n = ReadChar();
                    if (n == -1) { _failed = true; return null; }
                    sb.Append((char)n);
                }
                else sb.Append((char)c);
            }
        }

        // std::quoted write: wrap in quotes, escape " and \.
        public static string Quoted(string s)
        {
            var sb = new StringBuilder();
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') sb.Append('\\');
                sb.Append(c);
            }
            sb.Append('"');
            return sb.ToString();
        }
    }

    // ------------------------------------------------------------
    // CONSTANTS
    // ------------------------------------------------------------

    static class Consts
    {
        public const int MAX_DIMENSIONS = 7;
        public const double PI = 3.14159265358979323846;
    }

    // ------------------------------------------------------------
    // MULTIDIMENSIONAL VECTOR
    // ------------------------------------------------------------

    class VectorND
    {
        public double[] C = new double[Consts.MAX_DIMENSIONS];

        public double this[int i]
        {
            get => C[i];
            set => C[i] = value;
        }

        public VectorND Copy()
        {
            var v = new VectorND();
            Array.Copy(C, v.C, C.Length);
            return v;
        }

        public double Magnitude()
        {
            double sum = 0;
            foreach (double v in C) sum += v * v;
            return Math.Sqrt(sum);
        }

        public double Distance(VectorND other, int dimensions)
        {
            double sum = 0;
            for (int i = 0; i < dimensions; ++i)
            {
                double d = C[i] - other.C[i];
                sum += d * d;
            }
            return Math.Sqrt(sum);
        }
    }

    // ------------------------------------------------------------
    // 3D–7D COORDINATE ENGINE
    // ------------------------------------------------------------

    class DimensionEngine
    {
        private int _dimensions = 7;

        public bool SetDimensions(int d)
        {
            if (d < 3 || d > 7) return false;
            _dimensions = d;
            return true;
        }

        public int GetDimensions() => _dimensions;

        public void RotatePlane(VectorND p, int axisA, int axisB, double degrees)
        {
            if (axisA < 0 || axisB < 0 ||
                axisA >= _dimensions || axisB >= _dimensions ||
                axisA == axisB) return;

            double angle = degrees * Consts.PI / 180.0;
            double cosine = Math.Cos(angle);
            double sine = Math.Sin(angle);

            double a = p[axisA];
            double b = p[axisB];

            p[axisA] = a * cosine - b * sine;
            p[axisB] = a * sine + b * cosine;
        }

        // Project an N-dimensional point into 3D.
        // Higher dimensions influence the perspective.
        public double[] Project(VectorND p)
        {
            double[] result = { p[0], p[1], p[2] };

            double perspective = 1.0;

            for (int i = 3; i < _dimensions; ++i)
            {
                perspective += p[i] * p[i] * 0.02;
            }

            for (int i = 0; i < result.Length; i++)
                result[i] /= perspective;

            return result;
        }
    }

    // ------------------------------------------------------------
    // HOLODECK OBJECT
    // ------------------------------------------------------------

    class HoloObject
    {
        public int Id = 0;
        public string Name = "";
        public string Type = "Generic";
        public VectorND Position = new VectorND();
        public VectorND Rotation = new VectorND();
        public VectorND Scale = new VectorND();
        public bool Visible = true;
        public bool Active = true;

        public HoloObject()
        {
            for (int i = 0; i < Scale.C.Length; i++) Scale.C[i] = 1.0;
        }
    }

    // ------------------------------------------------------------
    // CAMERA SYSTEM
    // ------------------------------------------------------------

    class HoloCamera
    {
        public VectorND Position = new VectorND();
        public VectorND Direction = new VectorND();

        public HoloCamera()
        {
            Direction[2] = 1.0;
        }

        public void Move(int axis, double amount)
        {
            if (axis >= 0 && axis < 7)
                Position[axis] += amount;
        }

        public void Look(int axis, double amount)
        {
            if (axis >= 0 && axis < 7)
                Direction[axis] += amount;
        }

        public void Display()
        {
            Console.Write("\nCAMERA POSITION\n");

            for (int i = 0; i < 7; ++i)
                Console.Write("Axis " + i + ": " + Fmt.D(Position[i]) + "\n");
        }
    }

    // ------------------------------------------------------------
    // SCENE ENGINE
    // ------------------------------------------------------------

    class HoloScene
    {
        private List<HoloObject> _objects = new List<HoloObject>();
        private int _nextId = 1;

        public int CreateObject(string name, string type, VectorND position)
        {
            var o = new HoloObject();
            o.Id = _nextId++;
            o.Name = name;
            o.Type = type;
            o.Position = position.Copy();

            _objects.Add(o);

            return o.Id;
        }

        public bool MoveObject(int id, int axis, double amount)
        {
            foreach (var o in _objects)
            {
                if (o.Id == id && axis >= 0 && axis < 7)
                {
                    o.Position[axis] += amount;
                    return true;
                }
            }
            return false;
        }

        public bool RotateObject(int id, int axisA, int axisB,
                                 double degrees,
                                 DimensionEngine engine)
        {
            foreach (var o in _objects)
            {
                if (o.Id == id)
                {
                    engine.RotatePlane(o.Position, axisA, axisB, degrees);
                    return true;
                }
            }

            return false;
        }

        public bool SetVisibility(int id, bool state)
        {
            foreach (var o in _objects)
            {
                if (o.Id == id)
                {
                    o.Visible = state;
                    return true;
                }
            }
            return false;
        }

        public List<HoloObject> GetObjects() => _objects;

        public HoloObject? FindObject(int id)
        {
            foreach (var o in _objects)
            {
                if (o.Id == id) return o;
            }
            return null;
        }

        public void ListObjects(int dimensions)
        {
            Console.Write("\n===== HOLODECK OBJECTS =====\n");

            foreach (var o in _objects)
            {
                Console.Write("\nID: " + o.Id
                     + "\nName: " + o.Name
                     + "\nType: " + o.Type
                     + "\nPosition: ");

                for (int i = 0; i < dimensions; ++i)
                    Console.Write(Fmt.D(o.Position[i]) + " ");

                Console.Write("\nVisible: "
                     + (o.Visible ? "YES" : "NO")
                     + "\n");
            }

            Console.Write("\nTotal objects: " + _objects.Count + "\n");
        }

        // --------------------------------------------------------
        // SAVE SCENE
        // --------------------------------------------------------

        public bool Save(string filename)
        {
            try
            {
                using var file = new StreamWriter(filename, false, new UTF8Encoding(false));

                file.Write(_objects.Count + "\n");

                foreach (var o in _objects)
                {
                    file.Write(o.Id + "\n");
                    file.Write(Cin.Quoted(o.Name) + "\n");
                    file.Write(Cin.Quoted(o.Type) + "\n");

                    foreach (double v in o.Position.C)
                        file.Write(Fmt.D(v) + " ");

                    file.Write("\n");

                    foreach (double v in o.Rotation.C)
                        file.Write(Fmt.D(v) + " ");

                    file.Write("\n");

                    foreach (double v in o.Scale.C)
                        file.Write(Fmt.D(v) + " ");

                    file.Write("\n");

                    file.Write((o.Visible ? 1 : 0) + " "
                         + (o.Active ? 1 : 0) + "\n");
                }

                file.Flush();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // --------------------------------------------------------
        // LOAD SCENE
        // --------------------------------------------------------

        public bool Load(string filename)
        {
            try
            {
                using var file = new StreamReader(filename, new UTF8Encoding(false));
                var cin = new Cin(file);

                if (!cin.ReadInt(out int count) || count < 0 || count > 100000)
                    return false;

                var loaded = new List<HoloObject>();

                for (int i = 0; i < count; ++i)
                {
                    var o = new HoloObject();

                    if (!cin.ReadInt(out int id)) return false;
                    o.Id = id;

                    string? name = cin.ReadQuoted();
                    if (name == null) return false;
                    o.Name = name;

                    string? type = cin.ReadQuoted();
                    if (type == null) return false;
                    o.Type = type;

                    for (int j = 0; j < 7; ++j)
                    {
                        if (!cin.ReadDouble(out double v)) return false;
                        o.Position[j] = v;
                    }

                    for (int j = 0; j < 7; ++j)
                    {
                        if (!cin.ReadDouble(out double v)) return false;
                        o.Rotation[j] = v;
                    }

                    for (int j = 0; j < 7; ++j)
                    {
                        if (!cin.ReadDouble(out double v)) return false;
                        o.Scale[j] = v;
                    }

                    if (!cin.ReadBool(out bool vis)) return false;
                    if (!cin.ReadBool(out bool act)) return false;
                    o.Visible = vis;
                    o.Active = act;

                    loaded.Add(o);
                }

                _objects = loaded;

                _nextId = 1;

                foreach (var o in _objects)
                    _nextId = Math.Max(_nextId, o.Id + 1);

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    // ------------------------------------------------------------
    // RAYCAST / SPATIAL SELECTION
    // ------------------------------------------------------------

    class SpatialSelector
    {
        public int SelectNearest(HoloScene scene,
                                 VectorND point,
                                 int dimensions,
                                 double maxDistance = 2.0)
        {
            int selectedId = -1;
            double nearest = maxDistance;

            foreach (var o in scene.GetObjects())
            {
                if (!o.Visible || !o.Active)
                    continue;

                double distance =
                    o.Position.Distance(point, dimensions);

                if (distance < nearest)
                {
                    nearest = distance;
                    selectedId = o.Id;
                }
            }

            return selectedId;
        }
    }

    // ------------------------------------------------------------
    // ASCII SPATIAL RENDERER
    // ------------------------------------------------------------

    class HoloRenderer
    {
        private const int WIDTH = 61;
        private const int HEIGHT = 25;

        public void Render(HoloScene scene,
                           DimensionEngine engine,
                           HoloCamera camera)
        {
            var screen = new char[HEIGHT][];
            for (int i = 0; i < HEIGHT; i++)
            {
                screen[i] = new char[WIDTH];
                for (int j = 0; j < WIDTH; j++) screen[i][j] = ' ';
            }

            foreach (var o in scene.GetObjects())
            {
                if (!o.Visible || !o.Active)
                    continue;

                double[] p = engine.Project(o.Position);

                double x = p[0] - camera.Position[0];
                double y = p[1] - camera.Position[1];
                double z = p[2] - camera.Position[2];

                // Simple perspective projection.
                double depth = z + 15.0;

                if (depth <= 0.1) continue;

                int sx = (int)(WIDTH / 2 + (x * 12.0 / depth));

                int sy = (int)(HEIGHT / 2 - (y * 8.0 / depth));

                if (sx >= 0 && sx < WIDTH &&
                    sy >= 0 && sy < HEIGHT)
                {
                    screen[sy][sx] =
                        o.Type == "Sphere" ? 'O' :
                        o.Type == "Cube" ? '#' :
                        o.Type == "Portal" ? '@' : '*';
                }
            }

            Console.Write("\n========== XR HOLODECK ==========\n");

            foreach (var line in screen)
                Console.Write("|" + new string(line) + "|\n");

            Console.Write("=================================\n");
            Console.Write("Active dimensions: "
                 + engine.GetDimensions() + "D\n");
        }
    }

    // ------------------------------------------------------------
    // SYSTEM STATUS
    // ------------------------------------------------------------

    class HoloSystem
    {
        public void Status(DimensionEngine engine,
                           HoloScene scene)
        {
            Console.Write("\n===== XR HOLODECK STATUS =====\n");
            Console.Write("Engine: ONLINE\n");
            Console.Write("Spatial system: ACTIVE\n");
            Console.Write("Dimensions: "
                 + engine.GetDimensions() + "D\n");
            Console.Write("Scene objects: "
                 + scene.GetObjects().Count + "\n");
            Console.Write("Renderer: ASCII SOFTWARE MODE\n");
            Console.Write("VR hardware: NOT CONNECTED\n");
            Console.Write("AR hardware: NOT CONNECTED\n");
            Console.Write("Multidimensional projection: READY\n");
            Console.Write("==============================\n");
        }
    }

    // ------------------------------------------------------------
    // MAIN XR HOLODECK APPLICATION
    // ------------------------------------------------------------

    class XrHolodeck
    {
        private readonly DimensionEngine _dimensions = new DimensionEngine();
        private readonly HoloScene _scene = new HoloScene();
        private readonly HoloCamera _camera = new HoloCamera();
        private readonly HoloRenderer _renderer = new HoloRenderer();
        private readonly SpatialSelector _selector = new SpatialSelector();
        private readonly HoloSystem _system = new HoloSystem();
        private readonly Cin _cin;

        private bool _running = true;

        private const string Banner =
            "\n================================================\n" +
            "             X R   H O L O D E C K\n" +
            "       MULTIDIMENSIONAL REALITY ENGINE\n" +
            "                   3D - 7D\n" +
            "================================================\n";

        private const string HelpText =
            "\n============= XR HOLODECK COMMANDS =============\n" +
            "\nhelp\nstatus\ndimensions 3-7\nadd NAME TYPE X Y Z W V U T\n" +
            "move ID AXIS VALUE\nrotate ID AXIS1 AXIS2 DEGREES\nhide ID\nshow ID\n" +
            "list\ncamera\ncam_move AXIS VALUE\ncam_look AXIS VALUE\n" +
            "select X Y Z W V U T\nrender\nsave filename\nload filename\nquit\n" +
            "\nAXIS NUMBERS:\n0 = X\n1 = Y\n2 = Z\n3 = W\n4 = V\n5 = U\n6 = T\n" +
            "\nOBJECT TYPES:\nCube\nSphere\nPortal\nGeneric\n" +
            "\n================================================\n";

        public XrHolodeck()
        {
            _cin = new Cin(Console.In);
        }

        private void Help()
        {
            Console.Write(HelpText);
        }

        public void Execute()
        {
            Console.Write(Banner);

            Help();

            while (_running)
            {
                Console.Write("\nXR> ");

                string? command = _cin.ReadToken();

                if (command == null) break;

                if (command == "quit")
                {
                    _running = false;
                }

                else if (command == "help")
                {
                    Help();
                }

                else if (command == "status")
                {
                    _system.Status(_dimensions, _scene);
                }

                else if (command == "dimensions")
                {
                    _cin.ReadInt(out int d);

                    if (_dimensions.SetDimensions(d))
                        Console.Write("Dimensional space set to "
                             + d + "D\n");
                    else
                        Console.Write("Choose between 3D and 7D.\n");
                }

                else if (command == "add")
                {
                    string name = _cin.ReadToken() ?? "";
                    string type = _cin.ReadToken() ?? "";
                    var position = new VectorND();

                    for (int i = 0; i < 7; ++i)
                    {
                        _cin.ReadDouble(out double v);
                        position[i] = v;
                    }

                    int id = _scene.CreateObject(name, type, position);

                    Console.Write("Object created. ID: "
                         + id + "\n");
                }

                else if (command == "move")
                {
                    _cin.ReadInt(out int id);
                    _cin.ReadInt(out int axis);
                    _cin.ReadDouble(out double amount);

                    if (_scene.MoveObject(id, axis, amount))
                        Console.Write("Object moved.\n");
                    else
                        Console.Write("Object not found or invalid axis.\n");
                }

                else if (command == "rotate")
                {
                    _cin.ReadInt(out int id);
                    _cin.ReadInt(out int a);
                    _cin.ReadInt(out int b);
                    _cin.ReadDouble(out double degrees);

                    if (_scene.RotateObject(id, a, b, degrees, _dimensions))
                        Console.Write("Object rotated.\n");
                    else
                        Console.Write("Rotation failed.\n");
                }

                else if (command == "hide" ||
                         command == "show")
                {
                    _cin.ReadInt(out int id);

                    bool visible = command == "show";

                    if (_scene.SetVisibility(id, visible))
                        Console.Write("Visibility updated.\n");
                    else
                        Console.Write("Object not found.\n");
                }

                else if (command == "list")
                {
                    _scene.ListObjects(_dimensions.GetDimensions());
                }

                else if (command == "camera")
                {
                    _camera.Display();
                }

                else if (command == "cam_move" ||
                         command == "cam_look")
                {
                    _cin.ReadInt(out int axis);
                    _cin.ReadDouble(out double amount);

                    if (command == "cam_move")
                        _camera.Move(axis, amount);
                    else
                        _camera.Look(axis, amount);

                    Console.Write("Camera updated.\n");
                }

                else if (command == "select")
                {
                    var point = new VectorND();

                    for (int i = 0; i < 7; ++i)
                    {
                        _cin.ReadDouble(out double v);
                        point[i] = v;
                    }

                    int id = _selector.SelectNearest(
                        _scene,
                        point,
                        _dimensions.GetDimensions()
                    );

                    if (id >= 0)
                        Console.Write("Selected object ID: "
                             + id + "\n");
                    else
                        Console.Write("No nearby object found.\n");
                }

                else if (command == "render")
                {
                    _renderer.Render(_scene, _dimensions, _camera);
                }

                else if (command == "save")
                {
                    string filename = _cin.ReadToken() ?? "";

                    if (_scene.Save(filename))
                        Console.Write("Scene saved.\n");
                    else
                        Console.Write("Save failed.\n");
                }

                else if (command == "load")
                {
                    string filename = _cin.ReadToken() ?? "";

                    if (_scene.Load(filename))
                        Console.Write("Scene loaded.\n");
                    else
                        Console.Write("Load failed.\n");
                }

                else
                {
                    Console.Write("Unknown command. Type help.\n");
                }
            }

            Console.Write("\nXrHolodeck shutting down.\n");
        }
    }

    // ------------------------------------------------------------
    // APPLICATION ENTRY POINT
    // ------------------------------------------------------------

    class Program
    {
        static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            var holodeck = new XrHolodeck();
            holodeck.Execute();

            return 0;
        }
    }
}
