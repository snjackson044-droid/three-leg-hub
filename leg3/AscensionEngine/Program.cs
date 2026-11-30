// AscensionEngine — the C# mimic of Ascension Engine (Leg 1, C++).
//
// Standalone Awareness, Observation and Reflection System. Same
// architecture as ascension.cpp: AscensionCharacter, ObservationEngine,
// QuestionEngine, ReflectionEngine, PerspectiveEngine,
// MathematicsEngine, MemorySystem, EventLogger, AwarenessMetrics, and
// the same numbered menu (1-12, 0 shutdown). Only the language changed.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace AscensionEngineApp
{
    static class Ascension
    {
        public const string Version = "1.0.0";
        public const string Directive =
            "Increase awareness through interaction, observation, "
            + "questioning, examination, and reflection.";
        public const string Principle =
            "Unvalidated information must not be treated as validated.";
    }

    static class TimeService
    {
        public static string Current() =>
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    static class Num
    {
        // Matches C++ default double output at 12 significant digits.
        // C# prints exponents as 1E+12; C++ prints 1e+12.
        public static string G12(double v) =>
            v.ToString("G12", CultureInfo.InvariantCulture).Replace("E", "e");
    }

    static class TextTools
    {
        public static string Lower(string text) => text.ToLowerInvariant();

        public static int CountWords(string text) =>
            text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length;

        public static string Trim(string text) =>
            text.Trim(' ', '\t', '\r', '\n');
    }

    class EventLogger
    {
        private const string Filename = "ascension_events.txt";

        public void Record(string evt)
        {
            try
            {
                using StreamWriter file = new StreamWriter(Filename, append: true);
                file.WriteLine("[" + TimeService.Current() + "] " + evt);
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
                Console.WriteLine("\nNo event history found.");
                return;
            }

            Console.WriteLine("\n========== EVENT HISTORY ==========");
            foreach (string line in File.ReadLines(Filename))
                Console.WriteLine(line);
        }
    }

    class MemorySystem
    {
        private const string Filename = "ascension_memory.txt";

        public bool Save(string information)
        {
            try
            {
                using StreamWriter file = new StreamWriter(Filename, append: true);
                file.WriteLine("[" + TimeService.Current() + "] " + information);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public List<string> Load()
        {
            var memories = new List<string>();
            if (!File.Exists(Filename))
                return memories;
            foreach (string line in File.ReadLines(Filename))
                memories.Add(line);
            return memories;
        }

        public void Display()
        {
            List<string> memories = Load();

            Console.WriteLine("\n========== STORED MEMORY ==========");

            if (memories.Count == 0)
            {
                Console.WriteLine("No memories stored.");
                return;
            }

            foreach (string memory in memories)
                Console.WriteLine(memory);
        }

        public void Search(string query)
        {
            List<string> memories = Load();
            string target = TextTools.Lower(query);
            bool found = false;

            Console.WriteLine("\n========== MEMORY SEARCH ==========");

            foreach (string memory in memories)
            {
                if (TextTools.Lower(memory).Contains(target))
                {
                    Console.WriteLine(memory);
                    found = true;
                }
            }

            if (!found)
                Console.WriteLine("No matching memories found.");
        }
    }

    struct AwarenessMetrics
    {
        public ulong Observations;
        public ulong Questions;
        public ulong Reflections;
        public ulong Examinations;
        public ulong Calculations;
        public ulong Conversations;
    }

    class ObservationEngine
    {
        public string Examine(string input)
        {
            if (TextTools.Trim(input).Length == 0)
                return "Nothing was supplied for examination.";

            return "\n========== OBSERVATION REPORT ==========\n"
                + "Input: " + input + "\n"
                + "Character count: " + input.Length + "\n"
                + "Word count: " + TextTools.CountWords(input) + "\n"
                + "\nExamination points:\n"
                + "1. What is explicitly being stated?\n"
                + "2. What assumptions may be present?\n"
                + "3. What information supports the statement?\n"
                + "4. What information is still missing?\n"
                + "5. What alternative explanations exist?\n"
                + "\nObservation complete. "
                + "No truth determination has been made.";
        }

        public string SelfObserve()
        {
            return "\n========== SELF-OBSERVATION ==========\n"
                + "Examine the process of your own thinking.\n\n"
                + "Consider:\n"
                + "1. What am I thinking?\n"
                + "2. Why am I thinking it?\n"
                + "3. What influenced this conclusion?\n"
                + "4. What might I be overlooking?\n"
                + "5. What evidence could change my mind?\n\n"
                + "The observer is now examining its own process.";
        }
    }

    class QuestionEngine
    {
        public string Analyze(string question)
        {
            if (TextTools.Trim(question).Length == 0)
                return "A question is required.";

            return "\n========== QUESTION ANALYSIS ==========\n"
                + "Question: " + question + "\n"
                + "\nExamination framework:\n"
                + "1. Define the central question.\n"
                + "2. Identify what is already known.\n"
                + "3. Separate facts from assumptions.\n"
                + "4. Identify missing information.\n"
                + "5. Examine competing explanations.\n"
                + "6. Determine what evidence could resolve it.\n"
                + "\nThe question has been structured "
                + "for further investigation.";
        }
    }

    class ReflectionEngine
    {
        public string Reflect(string input)
        {
            if (TextTools.Trim(input).Length == 0)
                return "Reflection requires an entry.";

            return "\n========== REFLECTION ==========\n"
                + "Subject: " + input + "\n"
                + "\nConsider these perspectives:\n"
                + "1. What did I initially perceive?\n"
                + "2. What did I discover upon examination?\n"
                + "3. Did my understanding change?\n"
                + "4. What remains uncertain?\n"
                + "5. What can I apply going forward?\n";
        }
    }

    struct PerspectiveResult
    {
        public string First;
        public string Second;
    }

    class PerspectiveEngine
    {
        public PerspectiveResult Compare(string first, string second)
        {
            return new PerspectiveResult { First = first, Second = second };
        }

        public void Display(PerspectiveResult result)
        {
            Console.WriteLine("\n========== DUAL PERSPECTIVE ==========");
            Console.WriteLine("\nPerspective One:\n" + result.First);
            Console.WriteLine("\nPerspective Two:\n" + result.Second);
            Console.WriteLine("\nExamination:");
            Console.WriteLine("What does each perspective explain?");
            Console.WriteLine("Where do they agree?");
            Console.WriteLine("Where do they differ?");
            Console.WriteLine("What evidence could distinguish them?");
        }
    }

    class MathematicsEngine
    {
        public double Add(double a, double b) => a + b;
        public double Subtract(double a, double b) => a - b;
        public double Multiply(double a, double b) => a * b;

        public double Divide(double a, double b)
        {
            if (b == 0.0)
                throw new InvalidOperationException("Division by zero.");
            return a / b;
        }

        public double Power(double a, double b) => Math.Pow(a, b);

        public void Run()
        {
            Console.WriteLine("\n========== MATHEMATICS ENGINE ==========");
            Console.WriteLine("Operations: +  -  *  /  ^");

            Console.Write("First number: ");
            string? first = Console.ReadLine();
            if (first == null || !double.TryParse(first, NumberStyles.Float, CultureInfo.InvariantCulture, out double a))
            {
                Console.WriteLine("Invalid input.");
                return;
            }

            Console.Write("Operation: ");
            string? opLine = Console.ReadLine();
            if (opLine == null)
                return;
            char operation = '\0';
            foreach (char c in opLine)
            {
                if (!char.IsWhiteSpace(c))
                {
                    operation = c;
                    break;
                }
            }
            if (operation == '\0')
                return;

            Console.Write("Second number: ");
            string? second = Console.ReadLine();
            if (second == null || !double.TryParse(second, NumberStyles.Float, CultureInfo.InvariantCulture, out double b))
            {
                Console.WriteLine("Invalid input.");
                return;
            }

            try
            {
                double result;
                switch (operation)
                {
                    case '+': result = Add(a, b); break;
                    case '-': result = Subtract(a, b); break;
                    case '*': result = Multiply(a, b); break;
                    case '/': result = Divide(a, b); break;
                    case '^': result = Power(a, b); break;
                    default:
                        Console.WriteLine("Unknown operation.");
                        return;
                }

                Console.WriteLine("\nResult: " + Num.G12(result));
            }
            catch (Exception error)
            {
                Console.WriteLine("\nError: " + error.Message);
            }
        }
    }

    class AscensionCharacter
    {
        private readonly string _name = "ASCENSION";

        public void Introduce()
        {
            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine("          ASCENSION ENGINE");
            Console.WriteLine("========================================");
            Speak("I am the Ascension Engine interface.");
            Speak("I am here to examine, question, "
                + "observe, and reflect.");
            Speak(Ascension.Directive);
        }

        public void Speak(string message)
        {
            Console.WriteLine("\n[" + _name + "]: " + message);
        }

        public void Respond(string input)
        {
            string text = TextTools.Lower(input);

            if (text.Contains("hello") || text == "hi")
                Speak("Welcome. What would you like to examine?");
            else if (text.Contains("who are you"))
                Speak("I am the interactive interface of Ascension Engine.");
            else if (text.Contains("purpose"))
                Speak(Ascension.Directive);
            else if (text.Contains("awareness"))
                Speak("Awareness involves noticing, examining, "
                    + "and understanding information and experience.");
            else if (text.Contains("observer"))
                Speak("The observer can examine not only what is observed, "
                    + "but also the process of observation itself.");
            else if (text.Contains("truth"))
                Speak("Separate what is known, what is believed, "
                    + "and what remains unverified.");
            else if (text.Contains("learn"))
                Speak("Examine what you know, identify what you do not know, "
                    + "and test what you discover.");
            else
                Speak("Your input has been received. "
                    + "We can examine it, question it, or reflect on it.");
        }
    }

    class AscensionEngine
    {
        private readonly AscensionCharacter _character = new AscensionCharacter();
        private readonly ObservationEngine _observer = new ObservationEngine();
        private readonly QuestionEngine _questions = new QuestionEngine();
        private readonly ReflectionEngine _reflection = new ReflectionEngine();
        private readonly PerspectiveEngine _perspectives = new PerspectiveEngine();
        private readonly MathematicsEngine _mathematics = new MathematicsEngine();
        private readonly MemorySystem _memory = new MemorySystem();
        private readonly EventLogger _logger = new EventLogger();
        private AwarenessMetrics _metrics;
        private bool _running = false;

        private string ReadLine(string prompt)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (input == null)
                return "";
            return TextTools.Trim(input);
        }

        private void Conversation()
        {
            _character.Speak("I am listening. Enter 'back' to return.");

            while (_running)
            {
                string input = ReadLine("\nYou: ");
                if (input == "back")
                    break;
                if (input.Length == 0)
                    continue;
                _character.Respond(input);
                ++_metrics.Conversations;
                _logger.Record("Conversation interaction.");
            }
        }

        private void Observe()
        {
            string input = ReadLine("\nWhat would you like to observe? ");
            if (input.Length == 0)
                return;
            Console.WriteLine(_observer.Examine(input));
            ++_metrics.Observations;
            _logger.Record("Observation performed.");
        }

        private void SelfObserve()
        {
            Console.WriteLine(_observer.SelfObserve());

            string response = ReadLine("\nYour self-observation: ");
            if (response.Length != 0)
            {
                _memory.Save("Self-observation: " + response);
                ++_metrics.Observations;
                _logger.Record("Self-observation recorded.");
                Console.WriteLine("\nObservation recorded.");
            }
        }

        private void AskQuestion()
        {
            string input = ReadLine("\nEnter your question: ");
            if (input.Length == 0)
                return;
            Console.WriteLine(_questions.Analyze(input));
            ++_metrics.Questions;
            _logger.Record("Question examined.");
        }

        private void Reflect()
        {
            string input = ReadLine("\nWhat would you like to reflect upon? ");
            if (input.Length == 0)
                return;
            Console.WriteLine(_reflection.Reflect(input));

            string entry = ReadLine("\nYour reflection: ");
            if (entry.Length != 0)
            {
                _memory.Save("Reflection: " + entry);
                ++_metrics.Reflections;
                _logger.Record("Reflection stored.");
                Console.WriteLine("\nReflection saved.");
            }
        }

        private void ComparePerspectives()
        {
            string first = ReadLine("\nEnter perspective one: ");
            if (first.Length == 0)
                return;
            string second = ReadLine("\nEnter perspective two: ");
            if (second.Length == 0)
                return;
            PerspectiveResult result = _perspectives.Compare(first, second);
            _perspectives.Display(result);
            ++_metrics.Examinations;
            _logger.Record("Dual perspective examination.");
        }

        private void StoreMemory()
        {
            string input = ReadLine("\nEnter information to store: ");
            if (input.Length == 0)
                return;
            if (_memory.Save(input))
            {
                Console.WriteLine("\nInformation stored.");
                _logger.Record("Memory entry created.");
            }
            else
            {
                Console.WriteLine("\nMemory storage failed.");
            }
        }

        private void SearchMemory()
        {
            string query = ReadLine("\nSearch memory: ");
            if (query.Length == 0)
                return;
            _memory.Search(query);
        }

        private void DisplayMetrics()
        {
            Console.WriteLine("\n========== SESSION METRICS ==========");
            Console.WriteLine("Observations: " + _metrics.Observations);
            Console.WriteLine("Questions examined: " + _metrics.Questions);
            Console.WriteLine("Reflections: " + _metrics.Reflections);
            Console.WriteLine("Perspective examinations: " + _metrics.Examinations);
            Console.WriteLine("Conversations: " + _metrics.Conversations);
            Console.WriteLine("Calculations: " + _metrics.Calculations);
            Console.WriteLine("\nThese are activity counts, "
                + "not a measurement of consciousness "
                + "or actual awareness.");
        }

        private void DisplayMenu()
        {
            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine("           ASCENSION ENGINE");
            Console.WriteLine("========================================");
            Console.WriteLine("1. Interactive Conversation");
            Console.WriteLine("2. Observation");
            Console.WriteLine("3. Self-Observation");
            Console.WriteLine("4. Question Analysis");
            Console.WriteLine("5. Reflection");
            Console.WriteLine("6. Dual Perspective Examination");
            Console.WriteLine("7. Mathematics Engine");
            Console.WriteLine("8. Store Memory");
            Console.WriteLine("9. View Memory");
            Console.WriteLine("10. Search Memory");
            Console.WriteLine("11. Session Metrics");
            Console.WriteLine("12. Event History");
            Console.WriteLine("0. Shutdown");
            Console.WriteLine("========================================");
        }

        public void Initialize()
        {
            _character.Introduce();
            Console.WriteLine("\nInitializing systems...");
            Console.WriteLine("Observation Engine: ONLINE");
            Console.WriteLine("Question Engine: ONLINE");
            Console.WriteLine("Reflection Engine: ONLINE");
            Console.WriteLine("Perspective Engine: ONLINE");
            Console.WriteLine("Mathematics Engine: ONLINE");
            Console.WriteLine("Memory System: ONLINE");
            Console.WriteLine("Event Logger: ONLINE");
            _logger.Record("Ascension Engine initialized.");
            _running = true;
            Console.WriteLine("\nInitialization complete.");
        }

        public void Run()
        {
            Initialize();

            while (_running)
            {
                DisplayMenu();
                string choice = ReadLine("\nSelect: ");

                if (choice == "1") Conversation();
                else if (choice == "2") Observe();
                else if (choice == "3") SelfObserve();
                else if (choice == "4") AskQuestion();
                else if (choice == "5") Reflect();
                else if (choice == "6") ComparePerspectives();
                else if (choice == "7")
                {
                    _mathematics.Run();
                    ++_metrics.Calculations;
                    _logger.Record("Calculation performed.");
                }
                else if (choice == "8") StoreMemory();
                else if (choice == "9") _memory.Display();
                else if (choice == "10") SearchMemory();
                else if (choice == "11") DisplayMetrics();
                else if (choice == "12") _logger.Display();
                else if (choice == "0")
                {
                    _running = false;
                    _logger.Record("Ascension Engine shutdown.");
                    _character.Speak(
                        "Session complete. Continue examining, "
                        + "questioning, and learning.");
                }
                else
                {
                    Console.WriteLine("\nInvalid selection.");
                }
            }

            Console.WriteLine("\nASCENSION ENGINE TERMINATED.");
        }
    }

    class Program
    {
        static void Main()
        {
            try
            {
                var engine = new AscensionEngine();
                engine.Run();
            }
            catch (Exception error)
            {
                Console.Error.WriteLine("\nCritical application error: " + error.Message);
                Environment.Exit(1);
            }
        }
    }
}
