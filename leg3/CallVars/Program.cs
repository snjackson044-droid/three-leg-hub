// CallVars — the C# mimic of CALL-VARS (Leg 1, C++).
//
// Same architecture as call_vars.cpp: StandardMath vs FoxMath dual
// multiplication, FoxCharacter (the black fox), FoxMathEngine,
// FoxStorage + FoxMail inbox (call_vars_inbox.txt), the 3D-7D spatial
// engine (VectorND, DimensionEngine, FoxSpatialView), and the same
// numbered menu (1-9, 0 shutdown). Only the language changed.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CallVars
{
    static class StandardMath
    {
        public static double Multiply(double a, double b) => a * b;
    }

    static class FoxMath
    {
        public static double Multiply(double a, double b) => 2.0 * a * b;
    }

    struct DualResult
    {
        public double Standard;
        public double Alternative;
    }

    class Message
    {
        public string Sender = "";
        public string Recipient = "";
        public string Content = "";
        public string Timestamp = "";
    }

    // ------------------------------------------------------------
    // 3D-7D SPATIAL ENGINE (from XrHolodeck)
    // ------------------------------------------------------------
    // Gives the fox a real position in 3D-7D space. VectorND holds the
    // seven axes (X Y Z W V U T); DimensionEngine switches the active
    // dimension count (3-7), rotates the fox through any two axes, and
    // projects the 7D position down to 3D for display.

    static class Num
    {
        // Matches C++ default double output (6 significant digits).
        public static string G(double v) =>
            v.ToString("G6", CultureInfo.InvariantCulture);
    }

    class VectorND
    {
        public const int MaxDimensions = 7;
        private readonly double[] _c = new double[MaxDimensions];

        public double this[int i]
        {
            get => _c[i];
            set => _c[i] = value;
        }

        public double Magnitude()
        {
            double sum = 0;
            foreach (double v in _c) sum += v * v;
            return Math.Sqrt(sum);
        }

        public double Distance(VectorND other, int dimensions)
        {
            double sum = 0;
            for (int i = 0; i < dimensions; ++i)
            {
                double d = _c[i] - other._c[i];
                sum += d * d;
            }
            return Math.Sqrt(sum);
        }
    }

    class DimensionEngine
    {
        private const double Pi = 3.14159265358979323846;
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

            double angle = degrees * Pi / 180.0;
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
                perspective += p[i] * p[i] * 0.02;

            for (int i = 0; i < result.Length; ++i)
                result[i] /= perspective;

            return result;
        }
    }

    // ASCII view of the fox's position in space, projected to 3D.
    class FoxSpatialView
    {
        private const int Width = 41;
        private const int Height = 15;

        public void Render(VectorND position, DimensionEngine engine)
        {
            string[] screen = new string[Height];
            for (int i = 0; i < Height; ++i)
                screen[i] = new string(' ', Width);

            double[] p = engine.Project(position);
            double depth = p[2] + 15.0;

            if (depth > 0.1)
            {
                int sx = (int)(Width / 2 + (p[0] * 8.0 / depth));
                int sy = (int)(Height / 2 - (p[1] * 5.0 / depth));

                if (sx >= 0 && sx < Width && sy >= 0 && sy < Height)
                {
                    char[] row = screen[sy].ToCharArray();
                    row[sx] = 'F';
                    screen[sy] = new string(row);
                }
            }

            Console.WriteLine("\n---------- FOX IN SPACE ----------");
            foreach (string line in screen)
                Console.WriteLine("|" + line + "|");
            Console.WriteLine("----------------------------------");
            Console.WriteLine("Projected 3D: " + Num.G(p[0]) + " " + Num.G(p[1]) + " " + Num.G(p[2]));
            Console.WriteLine("F = CALL-VARS");
        }
    }

    class FoxCharacter
    {
        private readonly string _name = "CALL-VARS";
        private readonly string _color = "Black";
        private readonly string _directive = "Serve, build, protect, and elevate without harm.";
        private readonly VectorND _position = new VectorND();
        private readonly DimensionEngine _dimensions = new DimensionEngine();
        private readonly FoxSpatialView _spatialView = new FoxSpatialView();

        public void Display()
        {
            Console.WriteLine();
            Console.WriteLine("          /\\_/\\");
            Console.WriteLine("         ( o.o )");
            Console.WriteLine("          > ^ <");
            Console.WriteLine();
            Console.WriteLine("       CALL-VARS AI");
            Console.WriteLine("       BLACK FOX");
            Console.WriteLine();
        }

        public void Speak(string message)
        {
            Console.WriteLine("\n[CALL-VARS]: " + message);
        }

        // 3D-7D spatial presence (XrHolodeck engine).
        public int GetDimensions() => _dimensions.GetDimensions();

        public bool SetDimensions(int d) => _dimensions.SetDimensions(d);

        public bool MoveFox(int axis, double amount)
        {
            if (axis < 0 || axis >= VectorND.MaxDimensions)
                return false;
            _position[axis] += amount;
            return true;
        }

        public void RotateFox(int axisA, int axisB, double degrees)
        {
            _dimensions.RotatePlane(_position, axisA, axisB, degrees);
        }

        public void ShowSpatialView()
        {
            Console.WriteLine("\n===== FOX SPATIAL VIEW (3D-7D) =====");
            Console.WriteLine("Active dimensions: " + _dimensions.GetDimensions() + "D");
            Console.Write("Fox position: ");
            for (int i = 0; i < _dimensions.GetDimensions(); ++i)
                Console.Write(Num.G(_position[i]) + " ");
            Console.WriteLine();
            _spatialView.Render(_position, _dimensions);
        }

        public void Introduce()
        {
            Display();
            Speak("I am CALL-VARS.");
            Speak("Your black fox AI assistant.");
            Speak("My directive: " + _directive);
            Speak("Systems initialized.");
        }

        public void Respond(string input)
        {
            string text = input.ToLowerInvariant();

            if (text.Contains("hello") || text.Contains("hi"))
                Speak("Greetings. I am listening.");
            else if (text.Contains("name"))
                Speak("CALL-VARS. The black fox.");
            else if (text.Contains("who are you"))
                Speak("I am an AI assistant designed to help you build, calculate, and organize.");
            else if (text.Contains("purpose"))
                Speak(_directive);
            else if (text.Contains("think"))
                Speak("Let's examine the information, identify assumptions, and reason through it.");
            else if (text.Contains("help"))
                Speak("I can calculate, manage messages, and assist with your work.");
            else if (text.Contains("goodbye"))
                Speak("Until next time. I will be here when you return.");
            else
            {
                Speak("I have received your message: " + input);
                Speak("I need additional reasoning capabilities to answer that independently.");
            }
        }
    }

    class FoxMathEngine
    {
        public DualResult Calculate(double a, double b)
        {
            return new DualResult
            {
                Standard = StandardMath.Multiply(a, b),
                Alternative = FoxMath.Multiply(a, b)
            };
        }

        public void Run()
        {
            Console.WriteLine("\n--- FOX MATH ENGINE ---");

            Console.Write("Enter first number: ");
            string? first = Console.ReadLine();
            if (first == null || !double.TryParse(first, NumberStyles.Float, CultureInfo.InvariantCulture, out double a))
            {
                Console.WriteLine("Invalid number.");
                return;
            }

            Console.Write("Enter second number: ");
            string? second = Console.ReadLine();
            if (second == null || !double.TryParse(second, NumberStyles.Float, CultureInfo.InvariantCulture, out double b))
            {
                Console.WriteLine("Invalid number.");
                return;
            }

            DualResult result = Calculate(a, b);

            Console.WriteLine("\nStandard multiplication: " + result.Standard.ToString("F4", CultureInfo.InvariantCulture));
            Console.WriteLine("Fox multiplication: " + result.Alternative.ToString("F4", CultureInfo.InvariantCulture));
            Console.WriteLine("\nCalculation complete.");
        }
    }

    class FoxStorage
    {
        private const string Filename = "call_vars_inbox.txt";

        public void Save(Message message)
        {
            try
            {
                using StreamWriter file = new StreamWriter(Filename, append: true);
                file.WriteLine(message.Timestamp);
                file.WriteLine(message.Sender);
                file.WriteLine(message.Recipient);
                file.WriteLine(message.Content);
                file.WriteLine("---");
            }
            catch
            {
                Console.WriteLine("Unable to save message.");
            }
        }

        public List<Message> Load()
        {
            var messages = new List<Message>();
            if (!File.Exists(Filename))
                return messages;

            using StreamReader file = new StreamReader(Filename);
            while (true)
            {
                var message = new Message();
                if ((message.Timestamp = file.ReadLine()!) == null) break;
                if ((message.Sender = file.ReadLine()!) == null) break;
                if ((message.Recipient = file.ReadLine()!) == null) break;
                if ((message.Content = file.ReadLine()!) == null) break;
                if (file.ReadLine() == null) break;
                messages.Add(message);
            }
            return messages;
        }
    }

    class FoxMail
    {
        private readonly List<Message> _inbox;
        private readonly FoxStorage _storage = new FoxStorage();

        public FoxMail()
        {
            _inbox = _storage.Load();
        }

        private static string GetTime() =>
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        public void SendMessage()
        {
            var message = new Message();

            Console.Write("\nRecipient: ");
            message.Recipient = Console.ReadLine() ?? "";

            Console.Write("Message: ");
            message.Content = Console.ReadLine() ?? "";

            if (string.IsNullOrEmpty(message.Recipient) ||
                string.IsNullOrEmpty(message.Content))
            {
                Console.WriteLine("Message cannot be empty.");
                return;
            }

            message.Sender = "User";
            message.Timestamp = GetTime();

            _inbox.Add(message);
            _storage.Save(message);

            Console.WriteLine("\nMessage saved successfully.");
        }

        public void ViewInbox()
        {
            Console.WriteLine("\n--- FOXMAIL INBOX ---");

            if (_inbox.Count == 0)
            {
                Console.WriteLine("Your inbox is empty.");
                return;
            }

            for (int i = 0; i < _inbox.Count; ++i)
            {
                Console.WriteLine("\nMessage #" + (i + 1));
                Console.WriteLine("Date: " + _inbox[i].Timestamp);
                Console.WriteLine("From: " + _inbox[i].Sender);
                Console.WriteLine("To: " + _inbox[i].Recipient);
                Console.WriteLine("Message: " + _inbox[i].Content);
            }
        }
    }

    class CallVarsApp
    {
        private readonly FoxCharacter _character = new FoxCharacter();
        private readonly FoxMathEngine _math = new FoxMathEngine();
        private readonly FoxMail _mail = new FoxMail();
        private bool _running = true;

        private int ReadChoice()
        {
            Console.Write("\nSelect an option: ");
            string? line = Console.ReadLine();
            if (line == null)
                return 0; // input closed: shut down cleanly
            return int.TryParse(line, out int choice) ? choice : -1;
        }

        private void ShowMenu()
        {
            Console.WriteLine();
            Console.WriteLine("=================================");
            Console.WriteLine("          CALL-VARS AI");
            Console.WriteLine("=================================");
            Console.WriteLine("1. Talk to Black Fox AI");
            Console.WriteLine("2. Fox Math Engine");
            Console.WriteLine("3. Send Message");
            Console.WriteLine("4. View Inbox");
            Console.WriteLine("5. Character Information");
            Console.WriteLine("6. Fox Spatial View (3D-7D)");
            Console.WriteLine("7. Move Fox in Space");
            Console.WriteLine("8. Rotate Fox Through Dimensions");
            Console.WriteLine("9. Set Dimensions (3-7)");
            Console.WriteLine("0. Shutdown");
            Console.WriteLine("=================================");
        }

        private void TalkToFox()
        {
            _character.Speak("I'm listening. What is on your mind?");
            Console.WriteLine("\nType 'back' to return to the menu.");

            while (true)
            {
                Console.Write("\nYou: ");
                string? input = Console.ReadLine();
                if (input == null)
                    return;
                if (input == "back" || input == "BACK")
                    break;
                if (input.Length == 0)
                    continue;
                _character.Respond(input);
            }
        }

        private void MoveFoxMenu()
        {
            Console.Write("\nAxis (0=X 1=Y 2=Z 3=W 4=V 5=U 6=T): ");
            string? axisText = Console.ReadLine();
            if (axisText == null || !int.TryParse(axisText, out int axis))
            {
                Console.WriteLine("Invalid axis.");
                return;
            }

            Console.Write("Amount: ");
            string? amountText = Console.ReadLine();
            if (amountText == null || !double.TryParse(amountText, NumberStyles.Float, CultureInfo.InvariantCulture, out double amount))
            {
                Console.WriteLine("Invalid amount.");
                return;
            }

            if (_character.MoveFox(axis, amount))
                Console.WriteLine("Fox moved.");
            else
                Console.WriteLine("Invalid axis. Use 0-6.");
        }

        private void RotateFoxMenu()
        {
            Console.Write("\nFirst axis (0-6): ");
            string? aText = Console.ReadLine();
            if (aText == null || !int.TryParse(aText, out int axisA))
            {
                Console.WriteLine("Invalid axis.");
                return;
            }

            Console.Write("Second axis (0-6): ");
            string? bText = Console.ReadLine();
            if (bText == null || !int.TryParse(bText, out int axisB))
            {
                Console.WriteLine("Invalid axis.");
                return;
            }

            Console.Write("Degrees: ");
            string? dText = Console.ReadLine();
            if (dText == null || !double.TryParse(dText, NumberStyles.Float, CultureInfo.InvariantCulture, out double degrees))
            {
                Console.WriteLine("Invalid degrees.");
                return;
            }

            _character.RotateFox(axisA, axisB, degrees);
            Console.WriteLine("Fox rotated.");
        }

        private void SetDimensionsMenu()
        {
            Console.Write("\nDimensions (3-7): ");
            string? dText = Console.ReadLine();
            if (dText == null || !int.TryParse(dText, out int d))
            {
                Console.WriteLine("Invalid number.");
                return;
            }

            if (_character.SetDimensions(d))
                Console.WriteLine("Dimensional space set to " + d + "D");
            else
                Console.WriteLine("Choose between 3D and 7D.");
        }

        private void CharacterInformation()
        {
            _character.Display();
            Console.WriteLine("Name: CALL-VARS");
            Console.WriteLine("Character: Black Fox");
            Console.WriteLine("Role: AI Assistant");
            Console.WriteLine("Directive:");
            Console.WriteLine("Serve, build, protect, and elevate without harm.");
        }

        public void Initialize()
        {
            Console.WriteLine("\nInitializing CALL-VARS systems...");
            _character.Introduce();
            Console.WriteLine("\nFoxMath Engine: ONLINE");
            Console.WriteLine("FoxMail Engine: ONLINE");
            Console.WriteLine("FoxStorage: ONLINE");
            Console.WriteLine("Character Interface: ONLINE");
            Console.WriteLine("Spatial Engine: ONLINE (3D-7D)");
            Console.WriteLine("\nAll local systems initialized.");
        }

        public void Run()
        {
            Initialize();

            while (_running)
            {
                ShowMenu();
                int choice = ReadChoice();

                switch (choice)
                {
                    case 1: TalkToFox(); break;
                    case 2: _math.Run(); break;
                    case 3: _mail.SendMessage(); break;
                    case 4: _mail.ViewInbox(); break;
                    case 5: CharacterInformation(); break;
                    case 6: _character.ShowSpatialView(); break;
                    case 7: MoveFoxMenu(); break;
                    case 8: RotateFoxMenu(); break;
                    case 9: SetDimensionsMenu(); break;
                    case 0:
                        _character.Speak("Shutting down. Until next time.");
                        _running = false;
                        break;
                    default:
                        Console.WriteLine("\nInvalid selection. Try again.");
                        break;
                }
            }

            Console.WriteLine("\nCALL-VARS shutdown complete.");
        }
    }

    class Program
    {
        static void Main()
        {
            var assistant = new CallVarsApp();
            assistant.Run();
        }
    }
}
