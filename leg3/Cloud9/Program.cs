// Cloud9 — the C# mimic of Cloud9AI99 (Leg 1, C++).
//
// Same architecture as Cloud9AI99.cpp: a CloudMemory that
// remembers key and value pairs and saves them to a file, an
// AgentNetwork, a TaskManager, a rule-based IntelligenceEngine,
// and a Cloud9Core that wires them together behind a menu.
// Only the language changed.
//
// Notes on fidelity:
// - The memory is a map sorted by key, the way std::map is,
//   and it is saved and loaded in the std::quoted format:
//   "key" "value" on a line, with \" and \\ escapes. A memory
//   saved in one run is there when the next run starts, and a
//   value with quotes and backslashes in it comes back exactly
//   as it went in. The file lives in the directory the program
//   runs from, and a missing file at startup is simply empty.
// - A number is read the way C++ operator>> reads an int, and
//   a bad number is asked again: "Enter a valid number." and
//   the prompt is repeated. For the menu choice the prompt is
//   empty, so a bad choice just prints the message and waits
//   for another number, without reprinting the menu.
// - The intelligence engine lowercases what you type and looks
//   for words, in order: hello or greetings, status, think or
//   analyze, help, cloud — and anything else gets the default
//   answer.
// - Task priority is clamped between 1 and 10, so 99 becomes
//   10 and 0 becomes 1.
// - The four agents — ORCHESTRATOR, ANALYST, BUILDER, GUARDIAN
//   — are registered before the header prints, the way the
//   C++ constructor registers them before run().

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Cloud9App
{
    // C++ iostreams, for the int reads and the line reads this
    // program does: a peek-buffered character reader with a
    // failed state that stays set until it is cleared, the way
    // failbit does.
    class Cin
    {
        private readonly TextReader _in;
        private int _peeked = -2; // -2 = nothing buffered
        private bool _failed;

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

        // operator>> for int: false on a failed stream, on EOF,
        // or on a non-number token. The value is 0 on failure,
        // the way C++ sets it since C++11, and the offending
        // character is not consumed.
        public bool ReadInt(out int value)
        {
            value = 0;
            if (_failed) return false;

            int c;
            do
            {
                c = ReadChar();
                if (c == -1) { _failed = true; return false; }
            } while (IsSpace(c));

            int sign = 1;
            if (c == '+' || c == '-')
            {
                if (c == '-') sign = -1;
                c = ReadChar();
                if (c == -1) { _failed = true; return false; }
            }

            if (c < '0' || c > '9')
            {
                UnreadChar(c);
                _failed = true;
                return false;
            }

            long result = 0;
            bool overflow = false;
            while (c >= '0' && c <= '9')
            {
                if (!overflow)
                {
                    result = result * 10 + (c - '0');
                    if (result > (long)int.MaxValue + (sign < 0 ? 1 : 0)) overflow = true;
                }
                c = ReadChar();
            }
            if (c != -1) UnreadChar(c);

            if (overflow)
            {
                value = sign < 0 ? int.MinValue : int.MaxValue;
                _failed = true;
                return false;
            }

            value = (int)(sign * result);
            return true;
        }

        // cin.clear() then ignore to the end of the line.
        public void ClearInput()
        {
            _failed = false;
            IgnoreToEol();
        }

        // ignore to the end of the line: reads to '\n', which
        // is consumed; stops at EOF.
        public void IgnoreToEol()
        {
            while (true)
            {
                int c = ReadChar();
                if (c == -1 || c == '\n') break;
            }
        }

        // std::getline: reads to '\n', which is consumed.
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

    // std::quoted in and out: "..." with \" and \\ escapes.
    static class Quoted
    {
        public static string Write(string value)
        {
            var sb = new StringBuilder();
            sb.Append('"');
            foreach (char c in value)
            {
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else sb.Append(c);
            }
            sb.Append('"');
            return sb.ToString();
        }
    }

    // Reads quoted fields the way file >> std::quoted(x) does:
    // skip whitespace, read a "..." field, stop after the
    // closing quote. A failed read ends the load loop, and a
    // key whose value never arrives is dropped.
    class QuotedReader
    {
        private readonly string _text;
        private int _pos;

        public QuotedReader(string text)
        {
            _text = text;
            _pos = 0;
        }

        private void SkipWhitespace()
        {
            while (_pos < _text.Length && char.IsWhiteSpace(_text[_pos]))
                ++_pos;
        }

        public bool TryReadQuoted(out string value)
        {
            SkipWhitespace();
            value = "";
            if (_pos >= _text.Length || _text[_pos] != '"')
                return false;
            ++_pos;
            var sb = new StringBuilder();
            while (_pos < _text.Length)
            {
                char c = _text[_pos++];
                if (c == '\\' && _pos < _text.Length)
                {
                    sb.Append(_text[_pos++]);
                }
                else if (c == '"')
                {
                    value = sb.ToString();
                    return true;
                }
                else
                {
                    sb.Append(c);
                }
            }
            return false;
        }
    }

    struct Agent
    {
        public int Id;
        public string Name;
        public string Role;
        public bool Active;
    }

    struct Task
    {
        public int Id;
        public string Description;
        public int Priority;
        public string Status;
    }

    class CloudMemory
    {
        private const string Filename = "Cloud9AI99_memory.txt";

        // std::map order: sorted by key, byte by byte.
        private SortedDictionary<string, string> _knowledge =
            new SortedDictionary<string, string>(StringComparer.Ordinal);

        public void Remember(string key, string value)
        {
            _knowledge[key] = value;
        }

        public string Recall(string key)
        {
            if (_knowledge.TryGetValue(key, out string value))
                return value;

            return "No stored information found.";
        }

        public void Display()
        {
            Console.Write("\n--- CLOUD MEMORY ---\n");

            if (_knowledge.Count == 0)
            {
                Console.Write("Memory is empty.\n");
                return;
            }

            foreach (KeyValuePair<string, string> item in _knowledge)
            {
                Console.Write(item.Key + " : " + item.Value + '\n');
            }
        }

        public void Save(string filename)
        {
            StreamWriter file;
            try
            {
                file = new StreamWriter(filename);
            }
            catch (Exception)
            {
                Console.Write("Unable to save memory.\n");
                return;
            }

            try
            {
                using (file)
                {
                    foreach (KeyValuePair<string, string> item in _knowledge)
                    {
                        file.Write(Quoted.Write(item.Key)
                            + ' '
                            + Quoted.Write(item.Value)
                            + '\n');
                    }
                }
            }
            catch (Exception)
            {
                // A write that fails mid-save still reports
                // success in the original; the file just stops.
            }

            Console.Write("Memory saved successfully.\n");
        }

        public void Load(string filename)
        {
            string text;
            try
            {
                text = File.ReadAllText(filename);
            }
            catch (Exception)
            {
                // A missing file at startup is simply empty.
                return;
            }

            QuotedReader reader = new QuotedReader(text);
            while (reader.TryReadQuoted(out string key)
                && reader.TryReadQuoted(out string value))
            {
                _knowledge[key] = value;
            }
        }
    }

    class AgentNetwork
    {
        private List<Agent> _agents = new List<Agent>();
        private int _nextID = 1;

        public void AddAgent(string name, string role)
        {
            _agents.Add(new Agent
            {
                Id = _nextID++,
                Name = name,
                Role = role,
                Active = true,
            });

            Console.Write("Agent registered: " + name + '\n');
        }

        public void DisplayAgents()
        {
            Console.Write("\n--- AI AGENT NETWORK ---\n");

            if (_agents.Count == 0)
            {
                Console.Write("No agents registered.\n");
                return;
            }

            foreach (Agent agent in _agents)
            {
                Console.Write("[" + agent.Id + "] "
                    + agent.Name
                    + " | Role: " + agent.Role
                    + " | Status: "
                    + (agent.Active ? "ACTIVE" : "OFFLINE")
                    + '\n');
            }
        }

        public void ActivateAll()
        {
            for (int i = 0; i < _agents.Count; i++)
            {
                Agent a = _agents[i];
                a.Active = true;
                _agents[i] = a;
            }

            Console.Write("All agents activated.\n");
        }

        public void DeactivateAll()
        {
            for (int i = 0; i < _agents.Count; i++)
            {
                Agent a = _agents[i];
                a.Active = false;
                _agents[i] = a;
            }

            Console.Write("All agents deactivated.\n");
        }

        public int Count()
        {
            return _agents.Count;
        }
    }

    class TaskManager
    {
        private List<Task> _tasks = new List<Task>();
        private int _nextID = 1;

        public void CreateTask(string description, int priority)
        {
            _tasks.Add(new Task
            {
                Id = _nextID++,
                Description = description,
                Priority = Math.Clamp(priority, 1, 10),
                Status = "PENDING",
            });

            Console.Write("Task created successfully.\n");
        }

        public void DisplayTasks()
        {
            Console.Write("\n--- TASK MANAGER ---\n");

            if (_tasks.Count == 0)
            {
                Console.Write("No tasks available.\n");
                return;
            }

            foreach (Task task in _tasks)
            {
                Console.Write("ID: " + task.Id
                    + " | Priority: " + task.Priority
                    + " | Status: " + task.Status
                    + "\nDescription: "
                    + task.Description + "\n\n");
            }
        }

        public void CompleteTask(int id)
        {
            for (int i = 0; i < _tasks.Count; i++)
            {
                if (_tasks[i].Id == id)
                {
                    Task t = _tasks[i];
                    t.Status = "COMPLETED";
                    _tasks[i] = t;
                    Console.Write("Task completed.\n");
                    return;
                }
            }

            Console.Write("Task not found.\n");
        }

        public int Count()
        {
            return _tasks.Count;
        }
    }

    class IntelligenceEngine
    {
        public string Analyze(string input)
        {
            string text = input.ToLowerInvariant();

            if (text.Contains("hello") || text.Contains("greetings"))
            {
                return "Cloud9AI99 online. How can I assist?";
            }

            if (text.Contains("status"))
            {
                return "All core systems are operational.";
            }

            if (text.Contains("think") || text.Contains("analyze"))
            {
                return "Analysis mode activated. "
                    + "Input received for evaluation.";
            }

            if (text.Contains("help"))
            {
                return "Available commands: STATUS, THINK, "
                    + "MEMORY, AGENTS, TASKS, HELP.";
            }

            if (text.Contains("cloud"))
            {
                return "Cloud orchestration module is ready "
                    + "for network integration.";
            }

            return "Input received. Rule-based intelligence "
                + "engine awaiting additional context.";
        }
    }

    class Cloud9Core
    {
        private const string Version = "1.0.0";

        private CloudMemory _memory = new CloudMemory();
        private AgentNetwork _network = new AgentNetwork();
        private TaskManager _tasks = new TaskManager();
        private IntelligenceEngine _intelligence = new IntelligenceEngine();

        private bool _running = true;
        private readonly Cin _cin;

        public Cloud9Core(Cin cin)
        {
            _cin = cin;

            _memory.Load("Cloud9AI99_memory.txt");

            _network.AddAgent("ORCHESTRATOR", "System Management");
            _network.AddAgent("ANALYST", "Information Analysis");
            _network.AddAgent("BUILDER", "Task Execution");
            _network.AddAgent("GUARDIAN", "Safety Oversight");
        }

        private void DisplayHeader()
        {
            Console.Write("\n====================================\n"
                + "          CLOUD9AI99\n"
                + "     INTELLIGENCE PLATFORM\n"
                + "====================================\n"
                + "Version: " + Version + '\n'
                + "Directive: Serve, build, protect,\n"
                + "and elevate without harm.\n"
                + "====================================\n");
        }

        private void DisplayMenu()
        {
            Console.Write("\n1. AI Interaction\n"
                + "2. Store Memory\n"
                + "3. Recall Memory\n"
                + "4. Display Memory\n"
                + "5. Register AI Agent\n"
                + "6. Display Agents\n"
                + "7. Create Task\n"
                + "8. Display Tasks\n"
                + "9. Complete Task\n"
                + "10. System Status\n"
                + "11. Save Memory\n"
                + "12. Exit\n"
                + "\nSelect: ");
        }

        private int ReadInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                Console.Out.Flush();

                if (_cin.ReadInt(out int value))
                {
                    _cin.IgnoreToEol();
                    return value;
                }

                _cin.ClearInput();
                Console.Write("Enter a valid number.\n");
            }
        }

        private string ReadLine(string prompt)
        {
            Console.Write(prompt);
            Console.Out.Flush();
            return _cin.ReadLine();
        }

        private void SystemStatus()
        {
            Console.Write("\n--- CLOUD9AI99 DIAGNOSTICS ---\n"
                + "Core: ONLINE\n"
                + "Memory module: ONLINE\n"
                + "Intelligence module: ONLINE\n"
                + "Agent network: "
                + _network.Count() + " registered\n"
                + "Task manager: "
                + _tasks.Count() + " tasks\n"
                + "Version: " + Version + '\n'
                + "Cloud connection: NOT CONFIGURED\n"
                + "External AI connection: NOT CONFIGURED\n");
        }

        public void Run()
        {
            DisplayHeader();

            while (_running)
            {
                DisplayMenu();

                int choice = ReadInt("");

                switch (choice)
                {
                    case 1:
                    {
                        string input = ReadLine("You: ");

                        Console.Write("\nCloud9AI99: "
                            + _intelligence.Analyze(input)
                            + '\n');
                        break;
                    }

                    case 2:
                    {
                        string key = ReadLine("Memory key: ");
                        string value = ReadLine("Information: ");

                        _memory.Remember(key, value);
                        Console.Write("Information stored.\n");
                        break;
                    }

                    case 3:
                    {
                        string key = ReadLine("Enter memory key: ");

                        Console.Write(_memory.Recall(key) + '\n');
                        break;
                    }

                    case 4:
                        _memory.Display();
                        break;

                    case 5:
                    {
                        string name = ReadLine("Agent name: ");
                        string role = ReadLine("Agent role: ");

                        _network.AddAgent(name, role);
                        break;
                    }

                    case 6:
                        _network.DisplayAgents();
                        break;

                    case 7:
                    {
                        string description = ReadLine("Task description: ");
                        int priority = ReadInt("Priority (1-10): ");

                        _tasks.CreateTask(description, priority);
                        break;
                    }

                    case 8:
                        _tasks.DisplayTasks();
                        break;

                    case 9:
                    {
                        int id = ReadInt("Task ID: ");
                        _tasks.CompleteTask(id);
                        break;
                    }

                    case 10:
                        SystemStatus();
                        break;

                    case 11:
                        _memory.Save("Cloud9AI99_memory.txt");
                        break;

                    case 12:
                        _memory.Save("Cloud9AI99_memory.txt");
                        _running = false;
                        Console.Write("Cloud9AI99 shutting down.\n");
                        break;

                    default:
                        Console.Write("Invalid selection.\n");
                        break;
                }
            }
        }
    }

    class Program
    {
        static int Main()
        {
            try
            {
                Cin cin = new Cin(Console.In);
                Cloud9Core system = new Cloud9Core(cin);
                system.Run();
            }
            catch (Exception error)
            {
                Console.Error.Write("System error: " + error.Message + '\n');
                return 1;
            }

            return 0;
        }
    }
}
