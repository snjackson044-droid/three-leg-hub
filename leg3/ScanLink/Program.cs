// ScanLink — the C# mimic of ScanLinkAI (Leg 1, C++).
//
// Scans AI models, robots, and droids for capabilities, runs
// diagnostics, recommends upgrades, and records learning results.
// Same architecture as ScanLinkAI.cpp: ScannerEngine,
// CapabilityEngine, DiagnosticEngine, AdaptationEngine,
// LearningEngine, and ScanLinkSystem, with the same menu (1-7, 0
// exit). Only the language changed.
//
// Note: the C++ prints numbers through one shared stream, so the
// DiagnosticEngine's fixed(1) formatting sticks for the rest of the
// run — a capability list shown after a diagnostic prints "90.0%"
// where it printed "90%" before. The port carries the same shared
// format state. The C++ also loops forever on empty stdin (a failed
// read is cleared and the menu reprints); the port does the same,
// and the hub feeds it "1\n0\n" as the original does.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ScanLinkApp
{
    // Reads stdin the way C++ iostreams do: operator>> skips
    // whitespace and reads one int token or one word; getline reads
    // to '\n'. A failed read clears and the caller discards to EOL.
    class Cin
    {
        private readonly TextReader _in;
        private int _peeked = -2; // -2 = nothing buffered

        public Cin(TextReader input)
        {
            _in = input;
        }

        private int ReadChar()
        {
            if (_peeked != -2)
            {
                int c = _peeked;
                _peeked = -2;
                return c;
            }
            return _in.Read();
        }

        private void UnreadChar(int c)
        {
            _peeked = c;
        }

        private static bool IsSpace(int c) =>
            c == ' ' || c == '\f' || c == '\n' || c == '\r' || c == '\t' || c == '\v';

        // operator>> for int: false on EOF or a non-number token.
        public bool ReadInt(out int value)
        {
            value = 0;
            int c;
            do
            {
                c = ReadChar();
                if (c == -1) return false;
            } while (IsSpace(c));

            int sign = 1;
            if (c == '+' || c == '-')
            {
                if (c == '-') sign = -1;
                c = ReadChar();
                if (c == -1) return false;
            }

            if (c < '0' || c > '9') return false;

            long result = 0;
            while (c >= '0' && c <= '9')
            {
                result = result * 10 + (c - '0');
                if (result > int.MaxValue) result = int.MaxValue;
                c = ReadChar();
            }
            if (c != -1) UnreadChar(c);
            value = (int)(sign * result);
            return true;
        }

        // operator>> for a word: "" on EOF or a blank token.
        public string ReadToken()
        {
            int c;
            do
            {
                c = ReadChar();
                if (c == -1) return "";
            } while (IsSpace(c));

            var sb = new StringBuilder();
            while (c != -1 && !IsSpace(c))
            {
                sb.Append((char)c);
                c = ReadChar();
            }
            if (c != -1) UnreadChar(c);
            return sb.ToString();
        }

        // std::getline / ignore to EOL: reads to '\n', which is
        // consumed; "" on EOF.
        public string ReadLine()
        {
            var sb = new StringBuilder();
            while (true)
            {
                int c = ReadChar();
                if (c == -1) break;
                if (c == '\n') break;
                sb.Append((char)c);
            }
            return sb.ToString();
        }
    }

    // The shared number format of the C++ output stream: general
    // with 6 significant digits until something switches it to
    // fixed with 1 decimal, which then sticks for the rest of the run.
    static class OutputFormat
    {
        private static bool _fixed;
        private static int _precision = 6;

        public static void SetFixed(int precision)
        {
            _fixed = true;
            _precision = precision;
        }

        public static string Format(double value) =>
            _fixed
                ? value.ToString("F" + _precision, CultureInfo.InvariantCulture)
                : value.ToString("G" + _precision, CultureInfo.InvariantCulture);
    }

    enum TargetType
    {
        AI,
        Robot,
        Droid
    }

    class Capability
    {
        public string Name = "";
        public bool Available = false;
        public double Confidence = 0.0;

        public Capability(string name, bool available, double confidence)
        {
            Name = name;
            Available = available;
            Confidence = confidence;
        }
    }

    class Target
    {
        public string Id = "";
        public string Name = "";
        public TargetType Type;
        public List<Capability> Capabilities = new List<Capability>();
        public int Scans = 0;

        public Target Clone()
        {
            var copy = new Target { Id = Id, Name = Name, Type = Type, Scans = Scans };
            foreach (Capability c in Capabilities)
                copy.Capabilities.Add(new Capability(c.Name, c.Available, c.Confidence));
            return copy;
        }
    }

    class Upgrade
    {
        public string Name = "";
        public string Description = "";
        public string Capability = "";

        public Upgrade(string name, string description, string capability)
        {
            Name = name;
            Description = description;
            Capability = capability;
        }
    }

    class ScannerEngine
    {
        public Target Scan(Target target)
        {
            Console.WriteLine("\n[SCANNER] Examining: " + target.Name);

            target.Scans++;

            Console.WriteLine("[SCANNER] Capability records: " + target.Capabilities.Count);
            Console.WriteLine("[SCANNER] Scan complete.");

            return target;
        }
    }

    class CapabilityEngine
    {
        public void Display(Target target)
        {
            Console.WriteLine("\n--- CAPABILITY PROFILE ---");

            foreach (Capability capability in target.Capabilities)
            {
                Console.WriteLine(capability.Name.PadRight(22)
                    + " Available: "
                    + (capability.Available ? "YES" : "NO")
                    + " | Confidence: "
                    + OutputFormat.Format(capability.Confidence)
                    + "%");
            }
        }

        public bool HasCapability(Target target, string name)
        {
            foreach (Capability capability in target.Capabilities)
            {
                if (capability.Name == name && capability.Available)
                    return true;
            }
            return false;
        }
    }

    class DiagnosticEngine
    {
        public double Evaluate(Target target)
        {
            if (target.Capabilities.Count == 0)
                return 0.0;

            int available = 0;

            foreach (Capability capability in target.Capabilities)
            {
                if (capability.Available)
                    available++;
            }

            return 100.0 * available / target.Capabilities.Count;
        }

        public void Report(Target target)
        {
            Console.WriteLine("\n--- DIAGNOSTIC REPORT ---");
            Console.WriteLine("Target: " + target.Name);

            OutputFormat.SetFixed(1);
            Console.WriteLine("Capability coverage: "
                + OutputFormat.Format(Evaluate(target)) + "%");
        }
    }

    class AdaptationEngine
    {
        private readonly List<Upgrade> _upgrades = new List<Upgrade>
        {
            new Upgrade("Memory Bridge",
                "Adds an external persistent memory interface.",
                "Memory"),

            new Upgrade("Vision Bridge",
                "Connects supported camera and image inputs.",
                "Vision"),

            new Upgrade("Communication Bridge",
                "Adds supported communication interfaces.",
                "Communication"),

            new Upgrade("Navigation Module",
                "Adds navigation and localization support.",
                "Navigation"),

            new Upgrade("Execution Bridge",
                "Enables authorized external task execution.",
                "Execution"),

            new Upgrade("Feedback Engine",
                "Adds testing and performance feedback.",
                "Feedback")
        };

        public void Recommend(Target target)
        {
            Console.WriteLine("\n--- ADAPTATION RECOMMENDATIONS ---");

            bool found = false;

            foreach (Upgrade upgrade in _upgrades)
            {
                bool exists = false;

                foreach (Capability capability in target.Capabilities)
                {
                    if (capability.Name == upgrade.Capability && capability.Available)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    Console.WriteLine("\nUpgrade: " + upgrade.Name);
                    Console.WriteLine(upgrade.Description);
                    found = true;
                }
            }

            if (!found)
                Console.WriteLine("No missing listed capabilities.");
        }
    }

    class LearningEngine
    {
        public void RecordResult(Target target, string capability, bool successful)
        {
            foreach (Capability item in target.Capabilities)
            {
                if (item.Name == capability)
                {
                    if (successful)
                    {
                        item.Available = true;
                        item.Confidence = Math.Min(100.0, item.Confidence + 10.0);
                    }
                    else
                    {
                        item.Confidence = Math.Max(0.0, item.Confidence - 10.0);
                    }

                    Console.WriteLine("\n[LEARNING] " + capability + " updated.");
                    return;
                }
            }

            Console.WriteLine("\n[LEARNING] Unknown capability.");
        }
    }

    class ScanLinkSystem
    {
        private readonly ScannerEngine _scanner = new ScannerEngine();
        private readonly CapabilityEngine _capabilities = new CapabilityEngine();
        private readonly DiagnosticEngine _diagnostics = new DiagnosticEngine();
        private readonly AdaptationEngine _adaptation = new AdaptationEngine();
        private readonly LearningEngine _learning = new LearningEngine();
        private readonly Cin _cin;

        private readonly List<Target> _targets = new List<Target>();

        public ScanLinkSystem(Cin cin)
        {
            _cin = cin;
        }

        public void Initialize()
        {
            var ai = new Target
            {
                Id = "AI-001",
                Name = "Sample AI Model",
                Type = TargetType.AI,
                Capabilities = new List<Capability>
                {
                    new Capability("Reasoning", true, 90.0),
                    new Capability("Memory", false, 0.0),
                    new Capability("Vision", true, 80.0),
                    new Capability("Communication", true, 90.0),
                    new Capability("Navigation", false, 0.0),
                    new Capability("Execution", false, 0.0),
                    new Capability("Feedback", true, 75.0)
                }
            };

            var robot = new Target
            {
                Id = "BOT-001",
                Name = "Sample Robotics Unit",
                Type = TargetType.Robot,
                Capabilities = new List<Capability>
                {
                    new Capability("Reasoning", false, 0.0),
                    new Capability("Memory", true, 70.0),
                    new Capability("Vision", true, 85.0),
                    new Capability("Communication", true, 90.0),
                    new Capability("Navigation", true, 80.0),
                    new Capability("Execution", true, 90.0),
                    new Capability("Feedback", false, 0.0)
                }
            };

            _targets.Add(ai);
            _targets.Add(robot);
        }

        public void Run()
        {
            int choice = -1;

            while (choice != 0)
            {
                Console.WriteLine("\n================================");
                Console.WriteLine("       SCANLINK AI v0.1");
                Console.WriteLine("================================");

                Console.WriteLine("1. List registered targets");
                Console.WriteLine("2. Scan AI model");
                Console.WriteLine("3. Scan robot / droid");
                Console.WriteLine("4. View capabilities");
                Console.WriteLine("5. Run diagnostics");
                Console.WriteLine("6. Recommend upgrades");
                Console.WriteLine("7. Record learning result");
                Console.WriteLine("0. Exit");

                Console.Write("\nSelect: ");

                if (!_cin.ReadInt(out choice))
                {
                    _cin.ReadLine(); // discard the rest of the line
                    choice = -1;
                    continue;
                }

                switch (choice)
                {
                    case 1:
                        ListTargets();
                        break;

                    case 2:
                        ScanTarget(TargetType.AI);
                        break;

                    case 3:
                        ScanTarget(TargetType.Robot);
                        break;

                    case 4:
                        ViewCapabilities();
                        break;

                    case 5:
                        RunDiagnostics();
                        break;

                    case 6:
                        RecommendUpgrades();
                        break;

                    case 7:
                        RecordLearning();
                        break;

                    case 0:
                        Console.WriteLine("\nScanLink shutting down.");
                        break;

                    default:
                        Console.WriteLine("\nInvalid selection.");
                        break;
                }
            }
        }

        private void ListTargets()
        {
            Console.WriteLine("\n--- REGISTERED TARGETS ---");

            foreach (Target target in _targets)
            {
                Console.WriteLine(target.Id + " | " + target.Name);
            }
        }

        private void ScanTarget(TargetType type)
        {
            for (int i = 0; i < _targets.Count; ++i)
            {
                if (_targets[i].Type == type)
                {
                    _targets[i] = _scanner.Scan(_targets[i]);
                    return;
                }
            }

            Console.WriteLine("No matching target registered.");
        }

        private Target? SelectTarget()
        {
            ListTargets();

            Console.Write("\nEnter target ID: ");
            string id = _cin.ReadToken();

            foreach (Target target in _targets)
            {
                if (target.Id == id)
                    return target;
            }

            Console.WriteLine("Target not found.");
            return null;
        }

        private void ViewCapabilities()
        {
            Target? target = SelectTarget();

            if (target != null)
                _capabilities.Display(target);
        }

        private void RunDiagnostics()
        {
            Target? target = SelectTarget();

            if (target != null)
                _diagnostics.Report(target);
        }

        private void RecommendUpgrades()
        {
            Target? target = SelectTarget();

            if (target != null)
                _adaptation.Recommend(target);
        }

        private void RecordLearning()
        {
            Target? target = SelectTarget();

            if (target == null)
                return;

            Console.Write("Capability name: ");
            string name = _cin.ReadToken();

            Console.Write("Test successful? (1=yes, 0=no): ");

            if (!_cin.ReadInt(out int result) || (result != 0 && result != 1))
            {
                _cin.ReadLine(); // discard the rest of the line
                Console.WriteLine("Invalid test result.");
                return;
            }

            _learning.RecordResult(target, name, result == 1);

            _capabilities.Display(target);
        }
    }

    class Program
    {
        static void Main()
        {
            var system = new ScanLinkSystem(new Cin(Console.In));

            system.Initialize();
            system.Run();
        }
    }
}
