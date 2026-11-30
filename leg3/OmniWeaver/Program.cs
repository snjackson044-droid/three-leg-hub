// OmniWeaver — the C# mimic of OmniWeaver (Leg 1, C++).
//
// Universal AI Integration & Orchestration Engine. Same architecture
// as omniweaver.cpp: OmniCore (version + directive), WeaverLogger,
// the IWeaverSubsystem interface with its four subsystems
// (MathEngine, MemoryEngine, ObserverEngine, ArchiveEngine), message
// routing, broadcast, workflow orchestration, and the command loop
// (help, systems, status, send, broadcast, weave, calc, remember,
// recall, log, quit). Only the language changed.
//
// Note: the C++ core stores subsystems in an unordered_map, whose
// iteration order on this platform is Archive, Observer, Memory,
// Math (stable across runs). The port keeps that same order for
// DiscoverSystems and Broadcast so the output matches line for line.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace OmniWeaverApp
{
    static class OmniCore
    {
        public const string Version = "1.0.0";
        public const string Directive =
            "Connect, coordinate, integrate, and expand "
            + "without compromising system integrity.";
    }

    static class TimeUtil
    {
        public static string CurrentTime() =>
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    static class Num
    {
        // Matches C++ default double output at 12 significant digits.
        // C# prints exponents as 1E+12; C++ prints 1e+12.
        public static string G12(double v) =>
            v.ToString("G12", CultureInfo.InvariantCulture).Replace("E", "e");
    }

    class WeaverMessage
    {
        public string Sender = "";
        public string Recipient = "";
        public string Payload = "";
        public string Timestamp = "";
    }

    class WeaverLogger
    {
        private const string Filename = "omniweaver_log.txt";

        public void Record(string evt)
        {
            try
            {
                using StreamWriter file = new StreamWriter(Filename, append: true);
                file.WriteLine("[" + TimeUtil.CurrentTime() + "] " + evt);
            }
            catch
            {
                // The C++ version silently skips a failed write.
            }
        }

        public void Display()
        {
            if (!File.Exists(Filename))
            {
                Console.WriteLine("\nNo activity recorded.");
                return;
            }

            Console.WriteLine("\n========== ACTIVITY LOG ==========");
            foreach (string line in File.ReadLines(Filename))
                Console.WriteLine(line);
        }
    }

    interface IWeaverSubsystem
    {
        string Name();
        string Description();
        string Process(string input);
        bool IsOperational() => true;
    }

    class WeaverMath : IWeaverSubsystem
    {
        public string Name() => "MathEngine";

        public string Description() => "Mathematical computation and evaluation.";

        public string Process(string input)
        {
            string[] tokens = input.Split(
                (char[])null, StringSplitOptions.RemoveEmptyEntries);

            string operation = tokens.Length > 0 ? tokens[0] : "";
            double a = 0, b = 0;

            if (operation != "add" &&
                operation != "subtract" &&
                operation != "multiply" &&
                operation != "divide")
            {
                return "MathEngine: Unknown operation. "
                    + "Use add, subtract, multiply, or divide.";
            }

            if (tokens.Length < 3 ||
                !double.TryParse(tokens[1], NumberStyles.Float, CultureInfo.InvariantCulture, out a) ||
                !double.TryParse(tokens[2], NumberStyles.Float, CultureInfo.InvariantCulture, out b))
            {
                return "MathEngine: Invalid input. "
                    + "Example: multiply 5 10";
            }

            double result = 0.0;

            if (operation == "add")
                result = a + b;
            else if (operation == "subtract")
                result = a - b;
            else if (operation == "multiply")
                result = a * b;
            else if (operation == "divide")
            {
                if (b == 0.0)
                    return "MathEngine: Division by zero rejected.";
                result = a / b;
            }

            return "Calculation: " + Num.G12(a) + " "
                + operation + " " + Num.G12(b)
                + " = " + Num.G12(result);
        }
    }

    class WeaverMemory : IWeaverSubsystem
    {
        private const string Filename = "omniweaver_memory.txt";

        public string Name() => "MemoryEngine";

        public string Description() => "Persistent local memory storage and retrieval.";

        public string Process(string input)
        {
            if (input.StartsWith("remember ", StringComparison.Ordinal))
            {
                string information = input.Substring(9);

                if (information.Length == 0)
                    return "MemoryEngine: Nothing to save.";

                try
                {
                    using StreamWriter file = new StreamWriter(Filename, append: true);
                    file.WriteLine("[" + TimeUtil.CurrentTime() + "] " + information);
                }
                catch
                {
                    return "MemoryEngine: Storage unavailable.";
                }

                return "MemoryEngine: Information stored successfully.";
            }

            if (input == "recall")
            {
                if (!File.Exists(Filename))
                    return "MemoryEngine: No stored memories found.";

                string output = "\nStored memories:\n";
                foreach (string line in File.ReadLines(Filename))
                    output += line + "\n";
                return output;
            }

            return "MemoryEngine: Commands are remember and recall.";
        }
    }

    class WeaverObserver : IWeaverSubsystem
    {
        public string Name() => "ObserverEngine";

        public string Description() => "Input observation and structured examination.";

        public string Process(string input)
        {
            if (input.Length == 0)
                return "ObserverEngine: No input received.";

            int count = input.Split(
                (char[])null, StringSplitOptions.RemoveEmptyEntries).Length;

            return "ObserverEngine Report\n"
                + "---------------------\n"
                + "Input length: " + input.Length + " characters\n"
                + "Word count: " + count + "\n"
                + "Observation: Input received and "
                + "ready for further processing.";
        }
    }

    class WeaverArchive : IWeaverSubsystem
    {
        private const string Filename = "omniweaver_archive.txt";

        public string Name() => "ArchiveEngine";

        public string Description() => "Local message and event archiving.";

        public string Process(string input)
        {
            try
            {
                using StreamWriter file = new StreamWriter(Filename, append: true);
                file.WriteLine("[" + TimeUtil.CurrentTime() + "] " + input);
            }
            catch
            {
                return "ArchiveEngine: Unable to access archive.";
            }

            return "ArchiveEngine: Event archived.";
        }
    }

    class OmniWeaver
    {
        private readonly Dictionary<string, IWeaverSubsystem> _subsystems =
            new Dictionary<string, IWeaverSubsystem>();

        // The C++ unordered_map iteration order on this platform.
        private readonly List<string> _order = new List<string>
        {
            "ArchiveEngine", "ObserverEngine", "MemoryEngine", "MathEngine"
        };

        private readonly List<WeaverMessage> _messageHistory = new List<WeaverMessage>();
        private readonly WeaverLogger _logger = new WeaverLogger();
        private bool _running = false;
        private int _totalMessages = 0;

        private void Register(IWeaverSubsystem subsystem)
        {
            string name = subsystem.Name();
            if (_subsystems.ContainsKey(name))
                return;

            _logger.Record("Registered subsystem: " + name);
            _subsystems[name] = subsystem;
        }

        private string Route(string destination, string payload)
        {
            if (!_subsystems.TryGetValue(destination, out IWeaverSubsystem? found))
                return "OmniWeaver: Subsystem not found: " + destination;

            if (!found.IsOperational())
                return "OmniWeaver: Subsystem unavailable.";

            var message = new WeaverMessage
            {
                Sender = "OmniWeaver",
                Recipient = destination,
                Payload = payload,
                Timestamp = TimeUtil.CurrentTime()
            };

            _messageHistory.Add(message);
            ++_totalMessages;

            _logger.Record("Message routed to " + destination);

            return found.Process(payload);
        }

        private void Broadcast(string payload)
        {
            Console.WriteLine("\n========== BROADCAST ==========");

            foreach (string name in _order)
            {
                Console.Write("\n[" + name + "]\n");
                Console.WriteLine(_subsystems[name].Process(payload));
                ++_totalMessages;
            }

            _logger.Record("Broadcast completed.");
        }

        private void DiscoverSystems()
        {
            Console.WriteLine("\n========== REGISTERED SYSTEMS ==========");

            foreach (string name in _order)
            {
                IWeaverSubsystem system = _subsystems[name];
                Console.WriteLine("\nSystem: " + system.Name());
                Console.WriteLine("Description: " + system.Description());
                Console.WriteLine("Status: " + (system.IsOperational() ? "OPERATIONAL" : "OFFLINE"));
            }
        }

        private void Status()
        {
            Console.WriteLine("\n========== OMNIWEAVER STATUS ==========");
            Console.WriteLine("Version: " + OmniCore.Version);
            Console.WriteLine("Core: ONLINE");
            Console.WriteLine("Registered systems: " + _subsystems.Count);
            Console.WriteLine("Messages processed: " + _totalMessages);
            Console.WriteLine("Stored session messages: " + _messageHistory.Count);
            Console.WriteLine("Timestamp: " + TimeUtil.CurrentTime());
            DiscoverSystems();
        }

        private void ExecuteWorkflow(string input)
        {
            Console.WriteLine("\n========== WEAVER WORKFLOW ==========");
            Console.WriteLine("\nStep 1: Observer examination");
            Console.WriteLine(Route("ObserverEngine", input));
            Console.WriteLine("\nStep 2: Archive event");
            Console.WriteLine(Route("ArchiveEngine", "Workflow input: " + input));
            Console.WriteLine("\nStep 3: Memory storage");
            Console.WriteLine(Route("MemoryEngine", "remember Workflow input: " + input));
            Console.WriteLine("\nWorkflow completed.");
            _logger.Record("Multi-system workflow completed.");
        }

        private void Help()
        {
            Console.WriteLine("\n========== OMNIWEAVER COMMANDS ==========");
            Console.WriteLine("help");
            Console.WriteLine("systems");
            Console.WriteLine("status");
            Console.WriteLine("send <system> <message>");
            Console.WriteLine("broadcast <message>");
            Console.WriteLine("weave <message>");
            Console.WriteLine("calc <operation> <number> <number>");
            Console.WriteLine("remember <information>");
            Console.WriteLine("recall");
            Console.WriteLine("log");
            Console.WriteLine("quit");
            Console.WriteLine("\nAvailable systems:");
            Console.WriteLine("MathEngine");
            Console.WriteLine("MemoryEngine");
            Console.WriteLine("ObserverEngine");
            Console.WriteLine("ArchiveEngine");
        }

        // Splits a command the way the C++ stream does: the first
        // whitespace-delimited token is the action; the rest (minus one
        // leading space) is the payload.
        private static void SplitCommand(string command, out string action, out string payload)
        {
            int i = 0;
            while (i < command.Length && char.IsWhiteSpace(command[i])) ++i;
            int start = i;
            while (i < command.Length && !char.IsWhiteSpace(command[i])) ++i;
            action = command.Substring(start, i - start);
            payload = i < command.Length ? command.Substring(i) : "";
            if (payload.Length > 0 && payload[0] == ' ')
                payload = payload.Substring(1);
        }

        private void ProcessCommand(string command)
        {
            SplitCommand(command, out string action, out string payload);

            if (action == "help")
            {
                Help();
            }
            else if (action == "systems")
            {
                DiscoverSystems();
            }
            else if (action == "status")
            {
                Status();
            }
            else if (action == "send")
            {
                SplitCommand(payload, out string destination, out string message);

                if (destination.Length == 0 || message.Length == 0)
                {
                    Console.WriteLine("Usage: send <system> <message>");
                    return;
                }

                Console.WriteLine("\n" + Route(destination, message));
            }
            else if (action == "broadcast")
            {
                if (payload.Length == 0)
                {
                    Console.WriteLine("Broadcast requires a message.");
                    return;
                }

                Broadcast(payload);
            }
            else if (action == "weave")
            {
                if (payload.Length == 0)
                {
                    Console.WriteLine("Weave requires an input.");
                    return;
                }

                ExecuteWorkflow(payload);
            }
            else if (action == "calc")
            {
                Console.WriteLine("\n" + Route("MathEngine", payload));
            }
            else if (action == "remember")
            {
                Console.WriteLine("\n" + Route("MemoryEngine", "remember " + payload));
            }
            else if (action == "recall")
            {
                Console.WriteLine("\n" + Route("MemoryEngine", "recall"));
            }
            else if (action == "log")
            {
                _logger.Display();
            }
            else if (action == "quit")
            {
                Console.WriteLine("\nOmniWeaver shutting down.");
                _logger.Record("OmniWeaver shutdown.");
                _running = false;
            }
            else if (action.Length == 0)
            {
                return;
            }
            else
            {
                Console.WriteLine("\nUnknown command. Type help.");
            }
        }

        public OmniWeaver()
        {
            Register(new WeaverMath());
            Register(new WeaverMemory());
            Register(new WeaverObserver());
            Register(new WeaverArchive());
        }

        public void Initialize()
        {
            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine("              OMNIWEAVER");
            Console.WriteLine("       UNIVERSAL INTEGRATION CORE");
            Console.WriteLine("========================================");
            Console.WriteLine("\nVersion: " + OmniCore.Version);
            Console.WriteLine("\nDirective:\n" + OmniCore.Directive);
            Console.WriteLine("\nInitializing subsystems...");
            DiscoverSystems();
            Console.WriteLine("\nAll registered subsystems initialized.");
            _logger.Record("OmniWeaver initialized.");
            _running = true;
        }

        public void Run()
        {
            Initialize();

            while (_running)
            {
                Console.Write("\nOMNIWEAVER > ");
                string? command = Console.ReadLine();
                if (command == null)
                    break;
                ProcessCommand(command);
            }

            Console.WriteLine("\nCore execution terminated.");
        }
    }

    class Program
    {
        static void Main()
        {
            try
            {
                var weaver = new OmniWeaver();
                weaver.Run();
            }
            catch (Exception error)
            {
                Console.Error.WriteLine("\nCritical error: " + error.Message);
                Environment.Exit(1);
            }
        }
    }
}
