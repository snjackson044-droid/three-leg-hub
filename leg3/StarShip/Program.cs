// StarShip — the C# mimic of StarShipAI9, the Starship Navigation
// Computer System v2.0 (Leg 1, C++).
//
// Same architecture as STARSHIPE1AI.cpp: Config constants, Logger
// (timestamped, to stderr, with an audit log), the exception
// hierarchy, StringUtils, StarSystem, StarDatabase (47 real star
// systems with coordinates relative to Sol), MathUtils (TNG warp
// scale), WarpDrive (TNG / Cochrane scales), NavigationComputer
// (course plotting), InputHandler, and the menu-driven
// StarshipNavigationSystem. Only the language changed.
//
// Notes on fidelity:
// - cout is mirrored by Cout, which carries the iostream format
//   state (left/right, general/fixed/scientific, precision) exactly
//   the way the C++ does — the state persists across calls, and
//   setw pads by UTF-8 byte count, so the box-drawing "║" (3 bytes)
//   pads the way std::string does.
// - C++ scientific prints a two-digit exponent (2.1375e+02); .NET
//   prints three (2.1375e+002), so Cout strips the leading zero.
// - to_string(double) is printf %f — fixed, 6 decimals.
// - The Logger stamps [HH:MM:SS] from local time, so comparisons
//   normalize the timestamp.
// - Input is read the way C++ iostreams do: operator>> skips
//   whitespace and reads the longest valid int/double token
//   (including inf/nan), getline reads to '\n'. A failed read is
//   cleared and the rest of the line discarded, and the menu loop
//   catches the error and reprints — so the port loops forever on
//   empty stdin, exactly like the original.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace StarShipApp
{
    // Mirrors std::cout: the format state (alignment, float format,
    // precision) persists between insertions, and setw pads by the
    // UTF-8 byte count of the field, as std::string does.
    static class Cout
    {
        public enum Align { Left, Right }
        public enum FloatFmt { General, Fixed, Scientific }

        public static Align Alignment = Align.Right; // iostream default
        public static FloatFmt Format = FloatFmt.General;
        public static int Precision = 6; // iostream default precision

        public static void SetLeft() => Alignment = Align.Left;
        public static void SetRight() => Alignment = Align.Right;
        public static void SetFixed() => Format = FloatFmt.Fixed;
        public static void SetScientific() => Format = FloatFmt.Scientific;
        public static void SetGeneral() => Format = FloatFmt.General;
        public static void SetPrecision(int p) => Precision = p;

        // Format a double under the current stream state.
        public static string FormatDouble(double v)
        {
            if (double.IsNaN(v)) return "nan";
            if (double.IsPositiveInfinity(v)) return "inf";
            if (double.IsNegativeInfinity(v)) return "-inf";
            switch (Format)
            {
                case FloatFmt.Fixed:
                    return v.ToString("F" + Precision, CultureInfo.InvariantCulture);
                case FloatFmt.Scientific:
                    return Scientific(v, Precision);
                default:
                    return v.ToString("G" + Precision, CultureInfo.InvariantCulture).Replace("E", "e");
            }
        }

        // C++ %e uses a two-digit exponent (2.1375e+02); .NET uses
        // three (2.1375e+002). Strip the leading zero of a 3-digit
        // exponent; exponents of 100+ are already three digits in both.
        private static string Scientific(double v, int p)
        {
            string s = v.ToString("e" + p, CultureInfo.InvariantCulture);
            int e = s.IndexOf('e');
            if (e >= 0 && e + 4 < s.Length && s[e + 2] == '0')
                s = s.Substring(0, e + 2) + s.Substring(e + 3);
            return s;
        }

        // std::to_string(double): printf %f — fixed, 6 decimals.
        public static string ToStringDouble(double v)
            => v.ToString("F6", CultureInfo.InvariantCulture);

        // std::setw: pad to `width`, counting UTF-8 bytes.
        public static string Pad(string s, int width)
        {
            int pad = width - Encoding.UTF8.GetByteCount(s);
            if (pad <= 0) return s;
            string spaces = new string(' ', pad);
            return Alignment == Align.Left ? s + spaces : spaces + s;
        }

        public static void S(string s) => Console.Write(s);
        public static void N(double v) => Console.Write(FormatDouble(v));
        public static void WS(string s, int w) => Console.Write(Pad(s, w));
        public static void WN(double v, int w) => Console.Write(Pad(FormatDouble(v), w));
    }

    // Reads stdin the way C++ iostreams do: operator>> skips
    // whitespace and reads one int or double token (the longest
    // valid prefix, including inf/nan), getline reads to '\n'.
    // A failed read consumes nothing useful; the caller discards
    // to end of line, the way the C++ ignore(max, '\n') does.
    class Cin
    {
        private readonly TextReader _in;
        private int _peeked = -2; // -2 = nothing buffered
        private readonly List<int> _pushback = new List<int>(); // front = next char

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
            while (true)
            {
                int c = PeekChar();
                if (c == -1 || !IsSpace(c)) return;
                ReadChar();
            }
        }

        // The C++ ignore(max, '\n'): discard to end of line.
        public void DiscardToEol()
        {
            while (true)
            {
                int c = ReadChar();
                if (c == -1 || c == '\n') return;
            }
        }

        // getline: null only when EOF is hit before any character.
        public string? ReadLine()
        {
            var sb = new StringBuilder();
            while (true)
            {
                int c = ReadChar();
                if (c == -1)
                {
                    if (sb.Length == 0) return null;
                    return sb.ToString();
                }
                if (c == '\n') return sb.ToString();
                sb.Append((char)c);
            }
        }

        // operator>> int: skip whitespace, optional sign, digits.
        public bool ReadInt(out int value)
        {
            value = 0;
            SkipWhitespace();
            int c = PeekChar();
            if (c == -1) return false;
            bool neg = false;
            if (c == '+' || c == '-')
            {
                neg = c == '-';
                ReadChar();
                c = PeekChar();
            }
            if (c < '0' || c > '9') return false;
            long v = 0;
            while (true)
            {
                c = PeekChar();
                if (c < '0' || c > '9') break;
                ReadChar();
                v = v * 10 + (c - '0');
                if (v > 2147483648L) return false; // overflow: C++ sets failbit
            }
            if (neg) v = -v;
            if (v > int.MaxValue || v < int.MinValue) return false;
            value = (int)v;
            return true;
        }

        // operator>> double: the longest valid prefix (decimal, inf,
        // nan). Characters past the prefix stay in the stream.
        public bool ReadDouble(out double value)
        {
            value = 0;
            SkipWhitespace();
            int c = PeekChar();
            if (c == -1) return false;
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
            if (run.Length == 0) return false;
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
            return false;
        }
    }

    // ---------------- CONFIGURATION MANAGEMENT ----------------

    static class Config
    {
        public const double C = 299792458.0; // Speed of light (m/s)
        public const double LY_METERS = 9.46073e15; // Meters per light year (IAU 2015)
        public const double LY_HOURS = 8766.0; // Hours per light year at 1c
        public const int MAX_WARP = 10; // Asymptotic limit
        public const int MAX_WARP_INT = 9; // Maximum integer warp
        public const double EPSILON = 1e-10; // Floating point precision

        // TNG Scale constants
        public const double TNG_EXPONENT_BASE = 10.0 / 3.0; // 3.333...
        public const double TNG_WARP_9_COEFF = 0.03652883; // Coefficient for warp 9+
        public const double TNG_WARP_9_EXP = 3.5; // Exponent for warp 9+
    }

    // ---------------- LOGGING SYSTEM ----------------

    static class Logger
    {
        private static bool _enabled = true;
        private static readonly List<string> _auditLog = new List<string>();

        public static void Enable() => _enabled = true;
        public static void Disable() => _enabled = false;

        public static void Log(string level, string message)
        {
            if (!_enabled) return;
            // C++ uses localtime() and zero-pads with setfill('0') setw(2).
            string ts = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            string line = "[" + ts + "] [" + level + "] " + message;
            _auditLog.Add(line);
            Console.Error.WriteLine(line);
        }

        public static void Info(string msg) => Log("INFO", msg);
        public static void Warn(string msg) => Log("WARN", msg);
        public static void Error(string msg) => Log("ERROR", msg);
        public static void Debug(string msg) => Log("DEBUG", msg);

        public static List<string> GetAuditLog() => new List<string>(_auditLog);
        public static void ClearLog() => _auditLog.Clear();
    }

    // ---------------- EXCEPTION HIERARCHY ----------------

    class NavigationException : Exception
    {
        public NavigationException(string msg) : base(msg) { }
    }

    class StarNotFoundException : NavigationException
    {
        public StarNotFoundException(string starName)
            : base("Star not found: '" + starName + "'") { }
    }

    class InvalidWarpFactorException : NavigationException
    {
        public InvalidWarpFactorException(double factor)
            : base("Invalid warp factor: " + Cout.ToStringDouble(factor)) { }
    }

    class InvalidInputException : NavigationException
    {
        public InvalidInputException(string field)
            : base("Invalid input for field: " + field) { }
    }

    class NavigationCalculationException : NavigationException
    {
        public NavigationCalculationException(string msg)
            : base("Calculation error: " + msg) { }
    }

    // std::out_of_range: what() is exactly the message passed.
    class OutOfRangeException : Exception
    {
        public OutOfRangeException(string msg) : base(msg) { }
    }

    // ---------------- STRING UTILITIES ----------------

    static class StringUtils
    {
        private const string TrimChars = " \t\n\r\f\v";

        // Trim whitespace from both ends (the C++ set: space \t \n \r \f \v).
        public static string Trim(string str) => str.Trim(TrimChars.ToCharArray());

        // C++ ::tolower is C-locale: only A-Z fold.
        public static string ToLower(string str)
        {
            var sb = new StringBuilder(str.Length);
            foreach (char c in str)
                sb.Append(c >= 'A' && c <= 'Z' ? (char)(c + 32) : c);
            return sb.ToString();
        }

        // Normalize star name (trim + lowercase).
        public static string Normalize(string str) => ToLower(Trim(str));

        // C locale: printable is 0x20-0x7E; whitespace is space \t \n \v \f \r.
        public static bool IsValidInput(string str)
        {
            foreach (char c in str)
            {
                bool printable = c >= 0x20 && c <= 0x7E;
                bool space = c == ' ' || c == '\t' || c == '\n' || c == '\v' || c == '\f' || c == '\r';
                if (!printable && !space) return false;
            }
            return true;
        }

        // Sanitize input to prevent injection (C-locale alnum/space).
        public static string Sanitize(string str)
        {
            var sb = new StringBuilder(str.Length);
            foreach (char c in str)
            {
                bool alnum = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
                bool space = c == ' ' || c == '\t' || c == '\n' || c == '\v' || c == '\f' || c == '\r';
                if (alnum || space || c == '-' || c == '\'' || c == '.') sb.Append(c);
            }
            return sb.ToString();
        }
    }

    // ---------------- STAR SYSTEM DATA ----------------

    class StarSystem
    {
        public string Name;
        public string CatalogName; // e.g., "Gliese 581"
        public double X, Y, Z; // Coordinates in light years (Sol at origin)
        public double DistanceFromSol; // Pre-calculated distance
        public string SpectralType; // e.g., "G2V"
        public string Notes; // Notable features

        public StarSystem(string n, string cat, double x_, double y_, double z_,
                          string spec = "", string note = "")
        {
            Name = n;
            CatalogName = cat;
            X = x_; Y = y_; Z = z_;
            SpectralType = spec;
            Notes = note;
            DistanceFromSol = Math.Sqrt(x_ * x_ + y_ * y_ + z_ * z_);
        }

        // Default constructor for map operations.
        public StarSystem()
        {
            Name = "";
            CatalogName = "";
            X = 0; Y = 0; Z = 0;
            DistanceFromSol = 0;
            SpectralType = "";
            Notes = "";
        }
    }

    // ---------------- ASTRONOMICAL DATABASE ----------------

    class StarDatabase
    {
        private readonly List<StarSystem> _stars = new List<StarSystem>();
        private readonly Dictionary<string, int> _nameIndex = new Dictionary<string, int>();

        private void BuildIndex()
        {
            _nameIndex.Clear();
            for (int i = 0; i < _stars.Count; ++i)
            {
                string normName = StringUtils.Normalize(_stars[i].Name);
                _nameIndex[normName] = i;

                // Also index by catalog name if different
                string normCat = StringUtils.Normalize(_stars[i].CatalogName);
                if (normCat != normName && normCat.Length != 0)
                {
                    _nameIndex[normCat] = i;
                }
            }
        }

        public StarDatabase()
        {
            InitializeDatabase();
            BuildIndex();
            Logger.Info("Star database initialized with " + _stars.Count + " systems");
        }

        private void InitializeDatabase()
        {
            // Real astronomical data - coordinates relative to Sol (0,0,0)
            // Data sourced from RECONS, Hipparcos, and Gliese catalogs

            // Alpha Centauri system
            _stars.Add(new StarSystem("Alpha Centauri", "Gliese 559", 4.37, 0.0, 0.0, "G2V/K1V", "Nearest star system"));
            _stars.Add(new StarSystem("Proxima Centauri", "V645 Cen", 4.24, -0.02, -0.06, "M5.5Ve", "Closest star to Sol"));

            // Bright stars within 20 light years
            _stars.Add(new StarSystem("Sirius", "Alpha CMa", 8.60, 0.0, 0.0, "A1V", "Brightest star in night sky"));
            _stars.Add(new StarSystem("Barnard's Star", "Gliese 699", 5.96, 0.0, 0.0, "M4.0V", "Highest proper motion"));
            _stars.Add(new StarSystem("Wolf 359", "CN Leonis", 7.86, 0.0, 0.0, "M6.0V", "Starfleet training grounds"));
            _stars.Add(new StarSystem("Lalande 21185", "Gliese 411", 8.31, 0.0, 0.0, "M2.0V", "Has planetary system"));
            _stars.Add(new StarSystem("Luyten 726-8A", "BL Ceti", 8.73, 0.0, 0.0, "M5.5V", "Flare star binary"));
            _stars.Add(new StarSystem("Luyten 726-8B", "UV Ceti", 8.73, 0.05, 0.0, "M6.0V", "Prototype flare star"));
            _stars.Add(new StarSystem("Ross 154", "V1216 Sagittarii", 9.70, 0.0, 0.0, "M3.5V", "Nearby red dwarf"));
            _stars.Add(new StarSystem("Ross 248", "HH Andromedae", 10.32, 0.0, 0.0, "M5.5V", "Approaching Solar System"));
            _stars.Add(new StarSystem("Epsilon Eridani", "18 Eri", 10.52, 0.0, 0.0, "K2V", "Has asteroid belt"));
            _stars.Add(new StarSystem("Lacaille 9352", "Lac 9352", 10.74, 0.0, 0.0, "M0.5V", "High proper motion"));
            _stars.Add(new StarSystem("Ross 128", "FI Virginis", 11.01, 0.0, 0.0, "M4.0V", "Temperate planet candidate"));
            _stars.Add(new StarSystem("EZ Aquarii A", "Gliese 866 A", 11.27, 0.0, 0.0, "M5.0V", "Triple star system"));
            _stars.Add(new StarSystem("Procyon", "Alpha CMi", 11.46, 0.0, 0.0, "F5IV-V", "Seventh brightest star"));
            _stars.Add(new StarSystem("61 Cygni A", "V1803 Cyg", 11.40, 0.0, 0.0, "K5.0V", "First distance measured"));
            _stars.Add(new StarSystem("61 Cygni B", "HD 201092", 11.40, 5.0, 0.0, "K7.0V", "Binary companion"));
            _stars.Add(new StarSystem("Struve 2398 A", "Gliese 725 A", 11.49, 0.0, 0.0, "M3.0V", "Binary system"));
            _stars.Add(new StarSystem("Groombridge 34 A", "GX Andromedae", 11.62, 0.0, 0.0, "M1.5V", "Flare star"));
            _stars.Add(new StarSystem("Epsilon Indi", "Gliese 845", 11.87, 0.0, 0.0, "K5V", "Brown dwarf companion"));
            _stars.Add(new StarSystem("Tau Ceti", "52 Ceti", 11.91, 0.0, 0.0, "G8.5V", "Single sun-like star"));
            _stars.Add(new StarSystem("GJ 1061", "Gliese 1061", 11.98, 0.0, 0.0, "M5.5V", "Red dwarf with planets"));
            _stars.Add(new StarSystem("YZ Ceti", "Gliese 268", 12.12, 0.0, 0.0, "M4.5V", "Flare star"));
            _stars.Add(new StarSystem("Luyten's Star", "GJ 273", 12.35, 0.0, 0.0, "M3.5V", "Has habitable planet"));
            _stars.Add(new StarSystem("Teegarden's Star", "SO 0253+1652", 12.50, 0.0, 0.0, "M6.5V", "Very low mass"));
            _stars.Add(new StarSystem("Kapteyn's Star", "Gliese 191", 12.83, 0.0, 0.0, "M1.5V", "Halo star"));
            _stars.Add(new StarSystem("Lacaille 8760", "AX Microscopii", 12.95, 0.0, 0.0, "M0.0V", "Nearby red dwarf"));
            _stars.Add(new StarSystem("Kruger 60 A", "DO Cephei", 13.15, 0.0, 0.0, "M3.0V", "Binary system"));
            _stars.Add(new StarSystem("Kruger 60 B", "BD+56 2783", 13.15, 2.0, 0.0, "M4.0V", "Flare star"));
            _stars.Add(new StarSystem("Ross 614 A", "V577 Monocerotis", 13.42, 0.0, 0.0, "M4.5V", "Binary system"));
            _stars.Add(new StarSystem("Wolf 1061", "Gliese 628", 14.05, 0.0, 0.0, "M3.0V", "Three planets"));
            _stars.Add(new StarSystem("Wolf 424 A", "FL Virginis", 14.20, 0.0, 0.0, "M5.5V", "Binary system"));
            _stars.Add(new StarSystem("Van Maanen's Star", "Gliese 35", 14.07, 0.0, 0.0, "DZ7", "White dwarf"));
            _stars.Add(new StarSystem("Gliese 1", "CD-37 15492", 14.22, 0.0, 0.0, "M1.5V", "First in Gliese catalog"));
            _stars.Add(new StarSystem("Wolf 294", "Gliese 251", 18.25, 0.0, 0.0, "M3.0V", "Red dwarf"));
            _stars.Add(new StarSystem("40 Eridani A", "Omicron2 Eri", 16.34, 0.0, 0.0, "K1V", "Vulcan's sun (fictional)"));
            _stars.Add(new StarSystem("40 Eridani B", "HD 26976", 16.34, 20.0, 0.0, "DA4", "White dwarf"));
            _stars.Add(new StarSystem("40 Eridani C", "DY Eri", 16.34, 25.0, 0.0, "M4.5V", "Flare star"));
            _stars.Add(new StarSystem("70 Ophiuchi A", "Gliese 702 A", 16.59, 0.0, 0.0, "K0V", "Binary system"));
            _stars.Add(new StarSystem("Altair", "Alpha Aquilae", 16.73, 0.0, 0.0, "A7V", "Rapid rotator"));
            _stars.Add(new StarSystem("Sigma Draconis", "Gliese 764", 18.77, 0.0, 0.0, "K0V", "Sigma Draconis system"));
            _stars.Add(new StarSystem("Eta Cassiopeiae", "Gliese 34", 19.42, 0.0, 0.0, "G0V", "Binary system"));
            _stars.Add(new StarSystem("36 Ophiuchi A", "Gliese 663 A", 19.47, 0.0, 0.0, "K2V", "Triple system"));
            _stars.Add(new StarSystem("82 G. Eridani", "e Eri", 19.71, 0.0, 0.0, "G6V", "Solar analog"));
            _stars.Add(new StarSystem("Delta Pavonis", "Gliese 780", 19.92, 0.0, 0.0, "G8IV", "Subgiant star"));
            _stars.Add(new StarSystem("HR 7703", "Gliese 783 A", 19.35, 0.0, 0.0, "K2V", "Binary system"));

            // Sol must be first for reference
            _stars.Insert(0, new StarSystem("Sol", "Sun", 0.0, 0.0, 0.0, "G2V", "Human homeworld"));
        }

        public StarSystem? FindStar(string name)
        {
            string normName = StringUtils.Normalize(name);
            if (_nameIndex.TryGetValue(normName, out int idx))
            {
                return _stars[idx];
            }

            // Partial match search
            foreach (var star in _stars)
            {
                if (StringUtils.Normalize(star.Name).Contains(normName) ||
                    StringUtils.Normalize(star.CatalogName).Contains(normName))
                {
                    return star;
                }
            }

            return null;
        }

        public List<StarSystem> GetAllStars() => new List<StarSystem>(_stars);

        public int Size() => _stars.Count;

        public void DisplayMap()
        {
            string wideTop = "╔" + new string('═', 60) + "╗";
            string wideMid = "╠" + new string('═', 60) + "╣";
            string wideBottom = "╚" + new string('═', 60) + "╝";
            Cout.S("\n" + wideTop);
            Cout.S("\n║ LOCAL STAR MAP (50+ Systems) ║");
            Cout.S("\n" + wideMid);
            Cout.SetLeft();
            Cout.S("\n║ ");
            Cout.WS("Name", 20);
            Cout.WS("Catalog", 15);
            Cout.WS("Dist(LY)", 10);
            Cout.WS("Type", 10);
            Cout.S(" ║");
            Cout.S("\n" + wideMid);

            foreach (var s in _stars)
            {
                string name = s.Name.Length > 20 ? s.Name.Substring(0, 20) : s.Name;
                Cout.S("\n║ ");
                Cout.SetLeft();
                Cout.WS(name, 20);
                Cout.WS(s.CatalogName, 15);
                Cout.SetRight();
                Cout.SetFixed();
                Cout.SetPrecision(2);
                Cout.WN(s.DistanceFromSol, 8);
                Cout.S(" ");
                Cout.SetLeft();
                Cout.WS(s.SpectralType, 10);
                Cout.S(" ║");
            }

            Cout.S("\n" + wideBottom + "\n");
        }
    }

    // ---------------- MATHEMATICAL UTILITIES ----------------

    static class MathUtils
    {
        // Safe comparison for floating point
        public static bool Equals(double a, double b, double epsilon = Config.EPSILON)
        {
            return Math.Abs(a - b) < epsilon;
        }

        // Calculate 3D Euclidean distance
        public static double Distance3D(StarSystem a, StarSystem b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            double dz = a.Z - b.Z;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        // TNG Modified Warp Scale calculation
        // v/c = wf^(10/3) for wf <= 9
        // Asymptotic approach to infinity as wf approaches 10
        public static double CalculateTNGWarpSpeed(double warpFactor)
        {
            if (warpFactor < 1.0) return warpFactor; // Sub-warp speeds

            if (warpFactor <= 9.0)
            {
                // Standard TNG formula: v/c = wf^(10/3)
                return Math.Pow(warpFactor, Config.TNG_EXPONENT_BASE);
            }
            else if (warpFactor < 10.0)
            {
                // Above warp 9, use modified formula with asymptotic behavior
                // v/c = wf^((10/3) + 0.03652883 * (-ln(10-wf))^3.5)
                double warpDiff = 10.0 - warpFactor;
                if (warpDiff < Config.EPSILON)
                {
                    return double.PositiveInfinity;
                }

                double exponent = Config.TNG_EXPONENT_BASE +
                                 Config.TNG_WARP_9_COEFF * Math.Pow(-Math.Log(warpDiff), Config.TNG_WARP_9_EXP);
                return Math.Pow(warpFactor, exponent);
            }
            else
            {
                return double.PositiveInfinity;
            }
        }

        // Format time duration nicely
        public static string FormatDuration(double hours)
        {
            if (hours < 0.01)
            {
                return ((int)(hours * 60)).ToString(CultureInfo.InvariantCulture) + " minutes";
            }
            else if (hours < 1.0)
            {
                return hours.ToString("F1", CultureInfo.InvariantCulture) + " hours";
            }
            else if (hours < 24.0)
            {
                return hours.ToString("F2", CultureInfo.InvariantCulture) + " hours";
            }
            else if (hours < 8760.0) // Less than a year
            {
                int days = (int)(hours / 24);
                double remainingHours = hours % 24; // C++ fmod
                return days.ToString(CultureInfo.InvariantCulture) + " days, " +
                       remainingHours.ToString("F1", CultureInfo.InvariantCulture) + " hours";
            }
            else
            {
                double years = hours / 8766.0;
                return years.ToString("F2", CultureInfo.InvariantCulture) + " years";
            }
        }
    }

    // ---------------- WARP DRIVE SYSTEM ----------------

    class WarpDrive
    {
        private double _warpFactor;
        private bool _isCochraneScale; // false = TNG scale (default)

        public WarpDrive()
        {
            _warpFactor = 1.0;
            _isCochraneScale = false;
            Logger.Debug("Warp drive initialized to factor 1 (TNG scale)");
        }

        public void SetScale(bool cochrane)
        {
            _isCochraneScale = cochrane;
            Logger.Info("Warp scale set to: " + (cochrane ? "Cochrane (TOS)" : "TNG Modified"));
        }

        public void SetWarp(double w)
        {
            if (w < 0.5 || w > 9.9999)
            {
                Logger.Error("Invalid warp factor requested: " + Cout.ToStringDouble(w));
                throw new InvalidWarpFactorException(w);
            }

            if (w >= 10.0)
            {
                Logger.Warn("Warp 10 is infinite velocity - asymptotic limit reached");
                throw new InvalidWarpFactorException(w);
            }

            _warpFactor = w;
            Logger.Info("Warp factor set to: " + Cout.ToStringDouble(w));
        }

        public double GetWarpFactor() => _warpFactor;

        public double GetVelocityC()
        {
            if (_isCochraneScale)
            {
                // Classic TOS scale: v = w^3 * c
                return Math.Pow(_warpFactor, 3);
            }
            else
            {
                // TNG Modified scale
                return MathUtils.CalculateTNGWarpSpeed(_warpFactor);
            }
        }

        public double GetVelocityMS()
        {
            return GetVelocityC() * Config.C;
        }

        public string GetScaleName()
        {
            return _isCochraneScale ? "Cochrane (TOS)" : "TNG Modified";
        }
    }

    // ---------------- NAVIGATION COMPUTER ----------------

    class NavigationComputer
    {
        private readonly StarDatabase _db;
        private readonly WarpDrive _drive;

        public NavigationComputer(StarDatabase database)
        {
            _db = database;
            _drive = new WarpDrive();
            Logger.Info("Navigation computer online");
        }

        public void SetWarpDriveScale(bool cochrane)
        {
            _drive.SetScale(cochrane);
        }

        public class CoursePlot
        {
            public StarSystem Origin = new StarSystem();
            public StarSystem Destination = new StarSystem();
            public double DistanceLY;
            public double WarpFactor;
            public double VelocityC;
            public double TravelTimeHours;
            public string ScaleUsed = "";
            public string Warnings = "";
        }

        public CoursePlot PlotCourse(string startName, string destName, double warp)
        {
            Logger.Info("Plotting course: " + startName + " -> " + destName + " at warp " + Cout.ToStringDouble(warp));

            // Validate and find stars
            var startOpt = _db.FindStar(startName);
            if (startOpt == null)
            {
                Logger.Error("Origin star not found: " + startName);
                throw new StarNotFoundException(startName);
            }

            var destOpt = _db.FindStar(destName);
            if (destOpt == null)
            {
                Logger.Error("Destination star not found: " + destName);
                throw new StarNotFoundException(destName);
            }

            StarSystem start = startOpt;
            StarSystem dest = destOpt;

            if (start.Name == dest.Name)
            {
                throw new NavigationCalculationException("Origin and destination are identical");
            }

            // Set warp and calculate
            _drive.SetWarp(warp);

            var plot = new CoursePlot();
            plot.Origin = start;
            plot.Destination = dest;
            plot.DistanceLY = MathUtils.Distance3D(start, dest);
            plot.WarpFactor = warp;
            plot.VelocityC = _drive.GetVelocityC();
            plot.ScaleUsed = _drive.GetScaleName();

            // Calculate travel time
            if (plot.VelocityC < Config.EPSILON)
            {
                throw new NavigationCalculationException("Velocity too low for calculation");
            }

            // time = distance / speed, convert to hours
            plot.TravelTimeHours = (plot.DistanceLY / plot.VelocityC) * Config.LY_HOURS;

            // Generate warnings
            var warnings = new StringBuilder();
            if (warp >= 9.0)
            {
                warnings.Append("WARNING: High warp factor may cause subspace damage. ");
            }
            if (plot.TravelTimeHours > 8766.0) // > 1 year
            {
                warnings.Append("WARNING: Extended mission duration. ");
            }
            plot.Warnings = warnings.ToString();

            Logger.Info("Course plotted successfully. Distance: " + Cout.ToStringDouble(plot.DistanceLY) +
                        " LY, Time: " + Cout.ToStringDouble(plot.TravelTimeHours) + " hours");

            return plot;
        }

        public void DisplayCourse(CoursePlot plot)
        {
            string wideTop = "╔" + new string('═', 60) + "╗";
            string wideMid = "╠" + new string('═', 60) + "╣";
            string wideBottom = "╚" + new string('═', 60) + "╝";
            Cout.S("\n" + wideTop);
            Cout.S("\n║ STARSHIP NAVIGATION COMPUTER v2.0 ║");
            Cout.S("\n" + wideMid);
            Cout.SetLeft();
            Cout.S("\n║ DEPARTURE : ");
            Cout.WS(plot.Origin.Name, 37);
            Cout.S("║");
            Cout.S("\n║ DESTINATION : ");
            Cout.WS(plot.Destination.Name, 37);
            Cout.S("║");
            Cout.SetRight();
            Cout.SetFixed();
            Cout.SetPrecision(4);
            Cout.S("\n║ DISTANCE : ");
            Cout.WN(plot.DistanceLY, 8);
            Cout.S(" light years");
            Cout.WS("║", 16);
            Cout.S("\n" + wideMid);
            Cout.S("\n║ WARP FACTOR : ");
            Cout.WN(plot.WarpFactor, 8);
            Cout.S(" [" + plot.ScaleUsed + "]");
            Cout.WS("║", 12);
            Cout.SetScientific();
            Cout.SetPrecision(4);
            Cout.S("\n║ VELOCITY : ");
            Cout.N(plot.VelocityC);
            Cout.S(" c");
            Cout.WS("║", 28);
            Cout.SetFixed();
            Cout.S("\n║ VELOCITY (m/s) : ");
            Cout.SetPrecision(2);
            Cout.N(plot.VelocityC * Config.C);
            Cout.WS("║", 20);
            Cout.S("\n" + wideMid);
            Cout.SetLeft();
            Cout.S("\n║ EST. TRAVEL TIME: ");
            Cout.WS(MathUtils.FormatDuration(plot.TravelTimeHours), 37);
            Cout.S("║");

            if (plot.Warnings.Length != 0)
            {
                string w = plot.Warnings.Length > 48 ? plot.Warnings.Substring(0, 48) : plot.Warnings;
                Cout.S("\n" + wideMid);
                Cout.S("\n║ CAUTION: ");
                Cout.WS(w, 48);
                Cout.S("║");
            }

            Cout.S("\n" + wideBottom + "\n");
        }
    }

    // ---------------- INPUT HANDLER ----------------

    static class InputHandler
    {
        // Created lazily so Main can set the console encodings first.
        private static Cin? _cin;
        private static Cin In()
        {
            if (_cin == null) _cin = new Cin(Console.In);
            return _cin;
        }

        public static string GetLine(string prompt)
        {
            Console.Write(prompt);
            Console.Out.Flush();
            string? input = In().ReadLine();

            if (input == null)
            {
                In().DiscardToEol();
                throw new InvalidInputException("console input");
            }

            input = StringUtils.Trim(input);

            if (!StringUtils.IsValidInput(input))
            {
                throw new InvalidInputException("invalid characters detected");
            }

            return StringUtils.Sanitize(input);
        }

        public static double GetDouble(string prompt, double min, double max)
        {
            Console.Write(prompt);
            Console.Out.Flush();
            if (!In().ReadDouble(out double value))
            {
                In().DiscardToEol();
                throw new InvalidInputException("numeric value expected");
            }

            In().DiscardToEol();

            if (value < min || value > max)
            {
                throw new OutOfRangeException("Value must be between " + Cout.ToStringDouble(min) + " and " + Cout.ToStringDouble(max));
            }

            return value;
        }

        public static int GetInt(string prompt, int min, int max)
        {
            Console.Write(prompt);
            Console.Out.Flush();
            if (!In().ReadInt(out int value))
            {
                In().DiscardToEol();
                throw new InvalidInputException("integer expected");
            }

            In().DiscardToEol();

            if (value < min || value > max)
            {
                throw new OutOfRangeException("Value out of range");
            }

            return value;
        }

        public static bool GetYesNo(string prompt)
        {
            string response = GetLine(prompt + " (y/n): ");
            return (response == "y" || response == "Y" || response == "yes");
        }
    }

    // ---------------- MAIN APPLICATION ----------------

    class StarshipNavigationSystem
    {
        private readonly StarDatabase _database = new StarDatabase();
        private NavigationComputer _navComputer;
        private bool _running;

        public StarshipNavigationSystem()
        {
            _navComputer = new NavigationComputer(_database);
            _running = true;
            Cout.S("\n");
            Cout.S("╔" + new string('═', 62) + "╗\n");
            Cout.S("║ UNITED FEDERATION OF PLANETS - STARFLEET COMMAND ║\n");
            Cout.S("║ NAVIGATION SYSTEM v2.0.1 ║\n");
            Cout.S("║ Production Build - Stardate 2026.069 ║\n");
            Cout.S("╚" + new string('═', 62) + "╝\n");

            Logger.Info("System initialized");
        }

        public void Run()
        {
            while (_running)
            {
                try
                {
                    DisplayMenu();
                    int choice = InputHandler.GetInt("\nSelect option: ", 1, 6);
                    ProcessChoice(choice);
                }
                catch (Exception e)
                {
                    Logger.Error("Main loop error: " + e.Message);
                    Console.Error.Write("\n*** ERROR: " + e.Message + " ***\n\n");
                }
            }
        }

        private void DisplayMenu()
        {
            string wideTop = "╔" + new string('═', 60) + "╗";
            string wideMid = "╠" + new string('═', 60) + "╣";
            string wideBottom = "╚" + new string('═', 60) + "╝";
            Cout.S("\n" + wideTop);
            Cout.S("\n║ MAIN MENU ║");
            Cout.S("\n" + wideMid);
            Cout.S("\n║ 1. Plot Interstellar Course ║");
            Cout.S("\n║ 2. Display Star Map ║");
            Cout.S("\n║ 3. Search Star Database ║");
            Cout.S("\n║ 4. System Configuration ║");
            Cout.S("\n║ 5. View Audit Log ║");
            Cout.S("\n║ 6. Exit System ║");
            Cout.S("\n" + wideBottom);
        }

        private void ProcessChoice(int choice)
        {
            switch (choice)
            {
                case 1: PlotCourse(); break;
                case 2: _database.DisplayMap(); break;
                case 3: SearchStar(); break;
                case 4: ConfigureSystem(); break;
                case 5: DisplayAuditLog(); break;
                case 6: Shutdown(); break;
            }
        }

        private void PlotCourse()
        {
            try
            {
                Cout.S("\n--- COURSE PLOTTING ---\n");

                string start = InputHandler.GetLine("Enter departure system: ");
                if (start.Length == 0) throw new InvalidInputException("departure system");

                string dest = InputHandler.GetLine("Enter destination system: ");
                if (dest.Length == 0) throw new InvalidInputException("destination system");

                double warp = InputHandler.GetDouble(
                    "Enter warp factor (0.5-9.9999): ", 0.5, 9.9999);

                var course = _navComputer.PlotCourse(start, dest, warp);
                _navComputer.DisplayCourse(course);

                if (InputHandler.GetYesNo("\nSave course to navigation buffer?"))
                {
                    Logger.Info("Course saved to buffer: " + start + "->" + dest);
                    Cout.S("Course saved.\n");
                }

            }
            catch (StarNotFoundException e)
            {
                Logger.Error(e.Message);
                Console.Error.Write("\n*** NAVIGATION ERROR: " + e.Message + " ***\n");
                Console.Error.Write("Use option 2 to view available star systems.\n");
            }
            catch (InvalidWarpFactorException e)
            {
                Logger.Error(e.Message);
                Console.Error.Write("\n*** PROPULSION ERROR: " + e.Message + " ***\n");
                Console.Error.Write("Valid range: Warp 0.5 to 9.9999 (Warp 10 is infinite)\n");
            }
        }

        private void SearchStar()
        {
            string query = InputHandler.GetLine("Enter star name or catalog ID: ");
            var result = _database.FindStar(query);

            if (result != null)
            {
                var star = result;
                string narrowTop = "╔" + new string('═', 36) + "╗";
                string narrowMid = "╠" + new string('═', 36) + "╣";
                string narrowBottom = "╚" + new string('═', 36) + "╝";
                Cout.S("\n" + narrowTop);
                Cout.S("\n║ STAR SYSTEM DATA ║");
                Cout.S("\n" + narrowMid);
                Cout.S("\n Name: " + star.Name);
                Cout.S("\n Catalog: " + star.CatalogName);
                Cout.SetFixed();
                Cout.SetPrecision(2);
                Cout.S("\n Distance: ");
                Cout.N(star.DistanceFromSol);
                Cout.S(" LY");
                Cout.S("\n Coordinates: (");
                Cout.N(star.X);
                Cout.S(", ");
                Cout.N(star.Y);
                Cout.S(", ");
                Cout.N(star.Z);
                Cout.S(")");
                Cout.S("\n Spectral: " + star.SpectralType);
                Cout.S("\n Notes: " + star.Notes);
                Cout.S("\n" + narrowBottom + "\n");
            }
            else
            {
                Cout.S("\n*** Star '" + query + "' not found in database. ***\n");
                Cout.S("Showing partial matches:\n");

                // Show suggestions
                var allStars = _database.GetAllStars();
                bool found = false;
                foreach (var s in allStars)
                {
                    if (s.Name.Contains(query) ||
                        s.CatalogName.Contains(query))
                    {
                        Cout.S(" - " + s.Name + " (" + s.CatalogName + ")\n");
                        found = true;
                    }
                }
                if (!found) Cout.S(" (No suggestions available)\n");
            }
        }

        private void ConfigureSystem()
        {
            Cout.S("\n--- SYSTEM CONFIGURATION ---\n");
            Cout.S("1. Toggle logging (currently " + (Logger.GetAuditLog().Count == 0 ? "OFF" : "ON") + ")\n");
            Cout.S("2. Change warp scale\n");
            Cout.S("3. Clear audit log\n");
            Cout.S("4. Return to main menu\n");

            int config = InputHandler.GetInt("Select: ", 1, 4);

            switch (config)
            {
                case 1:
                    if (Logger.GetAuditLog().Count == 0)
                    {
                        Logger.Enable();
                        Cout.S("Logging enabled.\n");
                    }
                    else
                    {
                        Logger.Disable();
                        Cout.S("Logging disabled.\n");
                    }
                    break;
                case 2:
                    {
                        bool cochrane = InputHandler.GetYesNo("Use Cochrane (TOS) scale instead of TNG?");
                        _navComputer.SetWarpDriveScale(cochrane);
                        Cout.S("Scale updated.\n");
                        break;
                    }
                case 3:
                    Logger.ClearLog();
                    Cout.S("Audit log cleared.\n");
                    break;
                case 4:
                    return;
            }
        }

        private void DisplayAuditLog()
        {
            var logs = Logger.GetAuditLog();
            if (logs.Count == 0)
            {
                Cout.S("\nAudit log is empty.\n");
                return;
            }

            string narrowTop = "╔" + new string('═', 36) + "╗";
            string narrowMid = "╠" + new string('═', 36) + "╣";
            string narrowBottom = "╚" + new string('═', 36) + "╝";
            Cout.S("\n" + narrowTop);
            Cout.S("\n║ AUDIT LOG ║");
            Cout.S("\n" + narrowMid + "\n");
            foreach (var entry in logs)
            {
                Cout.S(entry + "\n");
            }
            Cout.S(narrowBottom + "\n");
        }

        private void Shutdown()
        {
            Cout.S("\nShutting down navigation systems...\n");
            Logger.Info("System shutdown initiated by user");
            _running = false;

            Cout.S("╔" + new string('═', 36) + "╗\n");
            Cout.S("║ Live Long and Prosper. ║\n");
            Cout.S("╚" + new string('═', 36) + "╝\n");
        }
    }

    // ---------------- ENTRY POINT ----------------

    class Program
    {
        static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            try
            {
                var system = new StarshipNavigationSystem();
                system.Run();
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.Write("\n*** CRITICAL SYSTEM FAILURE ***\n");
                Console.Error.Write("Error: " + e.Message + "\n");
                Console.Error.Write("Please contact Starfleet Engineering.\n");
                return 1;
            }
        }
    }
}
