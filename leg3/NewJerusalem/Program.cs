// NewJerusalem — the C# mimic of New Jerusalem AI (Leg 1, C++).
//
// Knowledge, inquiry, reasoning, reflection, and chronology system.
// Same architecture as newjerusalem.cpp: KnowledgeEngine (persistent
// newjerusalem_knowledge.txt), InquiryEngine, ReasoningEngine,
// ReflectionEngine, ChronologyEngine (persistent
// newjerusalem_timeline.txt), KnowledgeCharacter, EventLogger
// (newjerusalem_events.txt), and the same numbered menu (1-11, 0 exit).
// Only the language changed.
//
// Note: the C++ stores quoted fields with std::quoted, so the port
// writes and reads the same quoted format ("..." with \" and \\
// escapes) to keep the files identical.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace NewJerusalemApp
{
    static class NewJerusalem
    {
        public const string Version = "1.0.0";
        public const string Directive =
            "Pursue truth, preserve knowledge, encourage wisdom, and serve humanity without harm.";

        public static string Timestamp() =>
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        public static string Lower(string text) => text.ToLowerInvariant();

        public static string ReadLine(string prompt)
        {
            Console.Write(prompt);
            return Console.ReadLine() ?? "";
        }

        public static void Pause()
        {
            Console.Write("\nPress ENTER to continue...");
            Console.ReadLine();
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

    // A small stream reader that mimics the C++ load loop:
    // skip whitespace, read an int, skip to end of line, read a
    // quoted field, skip to end of line, repeat.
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

        private void SkipToEndOfLine()
        {
            while (_pos < _text.Length && _text[_pos] != '\n')
                ++_pos;
            if (_pos < _text.Length)
                ++_pos;
        }

        public bool TryReadInt(out int value)
        {
            SkipWhitespace();
            int start = _pos;
            if (_pos < _text.Length && (_text[_pos] == '-' || _text[_pos] == '+'))
                ++_pos;
            while (_pos < _text.Length && char.IsDigit(_text[_pos]))
                ++_pos;
            if (_pos == start || (_pos == start + 1 && (_text[start] == '-' || _text[start] == '+')))
            {
                value = 0;
                return false;
            }
            value = int.Parse(_text.Substring(start, _pos - start), CultureInfo.InvariantCulture);
            SkipToEndOfLine();
            return true;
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
                    SkipToEndOfLine();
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

    class EventLogger
    {
        private const string Filename = "newjerusalem_events.txt";

        public void Log(string evt)
        {
            try
            {
                using StreamWriter file = new StreamWriter(Filename, append: true);
                file.WriteLine("[" + NewJerusalem.Timestamp() + "] " + evt);
            }
            catch
            {
                // The C++ version silently skips a failed write.
            }
        }
    }

    class KnowledgeRecord
    {
        public int Id;
        public string Category = "";
        public string Title = "";
        public string Content = "";
        public string Timestamp = "";
    }

    class TimelineEvent
    {
        public int Id;
        public string Title = "";
        public string Description = "";
        public string Date = "";
    }

    class KnowledgeEngine
    {
        private readonly List<KnowledgeRecord> _records = new List<KnowledgeRecord>();
        private int _nextId = 1;
        private const string Filename = "newjerusalem_knowledge.txt";

        public KnowledgeEngine()
        {
            Load();
        }

        public void AddRecord()
        {
            var record = new KnowledgeRecord
            {
                Id = _nextId++,
                Category = NewJerusalem.ReadLine("Category: "),
                Title = NewJerusalem.ReadLine("Title: "),
                Content = NewJerusalem.ReadLine("Knowledge or observation: "),
                Timestamp = NewJerusalem.Timestamp()
            };

            _records.Add(record);
            Save();

            Console.WriteLine("\nKnowledge record saved. ID: " + record.Id);
        }

        public void DisplayAll()
        {
            if (_records.Count == 0)
            {
                Console.WriteLine("\nNo knowledge records available.");
                return;
            }

            foreach (KnowledgeRecord record in _records)
                DisplayRecord(record);
        }

        public void DisplayRecord(KnowledgeRecord record)
        {
            Console.WriteLine("\n----------------------------------");
            Console.WriteLine("ID: " + record.Id);
            Console.WriteLine("Category: " + record.Category);
            Console.WriteLine("Title: " + record.Title);
            Console.WriteLine("Date: " + record.Timestamp);
            Console.WriteLine("Content:\n" + record.Content);
        }

        public void Search()
        {
            string query = NewJerusalem.Lower(NewJerusalem.ReadLine("Search knowledge: "));
            bool found = false;

            foreach (KnowledgeRecord record in _records)
            {
                string searchable = NewJerusalem.Lower(
                    record.Category + " " + record.Title + " " + record.Content);

                if (searchable.Contains(query))
                {
                    DisplayRecord(record);
                    found = true;
                }
            }

            if (!found)
                Console.WriteLine("\nNo matching records found.");
        }

        public void ShowCategories()
        {
            var categories = new SortedDictionary<string, int>(StringComparer.Ordinal);

            foreach (KnowledgeRecord record in _records)
            {
                if (categories.ContainsKey(record.Category))
                    categories[record.Category]++;
                else
                    categories[record.Category] = 1;
            }

            Console.WriteLine("\nKNOWLEDGE CATEGORIES");

            if (categories.Count == 0)
            {
                Console.WriteLine("No categories recorded.");
                return;
            }

            foreach (KeyValuePair<string, int> item in categories)
                Console.WriteLine(item.Key + ": " + item.Value + " records");
        }

        public void Save()
        {
            try
            {
                using StreamWriter file = new StreamWriter(Filename, append: false);
                file.WriteLine(_nextId);
                foreach (KnowledgeRecord record in _records)
                {
                    file.WriteLine(record.Id);
                    file.WriteLine(Quoted.Write(record.Category));
                    file.WriteLine(Quoted.Write(record.Title));
                    file.WriteLine(Quoted.Write(record.Content));
                    file.WriteLine(Quoted.Write(record.Timestamp));
                }
            }
            catch
            {
                Console.WriteLine("Unable to save knowledge database.");
            }
        }

        public void Load()
        {
            if (!File.Exists(Filename))
                return;

            var reader = new QuotedReader(File.ReadAllText(Filename));
            if (!reader.TryReadInt(out _nextId))
                return;

            while (reader.TryReadInt(out int id))
            {
                var record = new KnowledgeRecord { Id = id };
                if (!reader.TryReadQuoted(out record.Category)) break;
                if (!reader.TryReadQuoted(out record.Title)) break;
                if (!reader.TryReadQuoted(out record.Content)) break;
                if (!reader.TryReadQuoted(out record.Timestamp)) break;
                _records.Add(record);
            }
        }

        public int Count() => _records.Count;
    }

    class InquiryEngine
    {
        public void BeginInquiry()
        {
            Console.WriteLine("\n========== INQUIRY ==========");

            string question = NewJerusalem.ReadLine("What question are we examining? ");
            string known = NewJerusalem.ReadLine("What is currently known? ");
            string unknown = NewJerusalem.ReadLine("What remains unknown? ");
            string evidence = NewJerusalem.ReadLine("What evidence is available? ");

            Console.WriteLine("\nINQUIRY REPORT");
            Console.WriteLine("Question: " + question);
            Console.WriteLine("Known: " + known);
            Console.WriteLine("Unknown: " + unknown);
            Console.WriteLine("Evidence: " + evidence);
            Console.WriteLine("\nNext step: identify what evidence would "
                + "help resolve the unknown.");
        }
    }

    class ReasoningEngine
    {
        public void ExamineClaim()
        {
            Console.WriteLine("\n========== REASONING ==========");

            string claim = NewJerusalem.ReadLine("Enter a claim: ");
            string evidence = NewJerusalem.ReadLine("Enter supporting evidence: ");
            string alternative = NewJerusalem.ReadLine("Enter an alternative explanation: ");

            Console.WriteLine("\nREASONING REVIEW");
            Console.WriteLine("Claim: " + claim);
            Console.WriteLine("Evidence: " + evidence);
            Console.WriteLine("Alternative explanation: " + alternative);
            Console.WriteLine("\nReview questions:");
            Console.WriteLine("1. Does the evidence directly support the claim?");
            Console.WriteLine("2. Can the evidence be independently verified?");
            Console.WriteLine("3. Have competing explanations been considered?");
            Console.WriteLine("4. What information could disprove the claim?");
            Console.WriteLine("5. What conclusion is justified by the evidence?");
        }
    }

    class ReflectionEngine
    {
        public void Reflect()
        {
            Console.WriteLine("\n========== REFLECTION ==========");

            string observation = NewJerusalem.ReadLine("What did you observe? ");
            string interpretation = NewJerusalem.ReadLine("What did you interpret? ");
            string assumption = NewJerusalem.ReadLine("What assumption might be involved? ");
            string lesson = NewJerusalem.ReadLine("What did you learn? ");

            Console.WriteLine("\nREFLECTION SUMMARY");
            Console.WriteLine("Observation: " + observation);
            Console.WriteLine("Interpretation: " + interpretation);
            Console.WriteLine("Assumption: " + assumption);
            Console.WriteLine("Lesson: " + lesson);
            Console.WriteLine("\nReflection complete.");
        }
    }

    class ChronologyEngine
    {
        private readonly List<TimelineEvent> _events = new List<TimelineEvent>();
        private int _nextId = 1;
        private const string Filename = "newjerusalem_timeline.txt";

        public ChronologyEngine()
        {
            Load();
        }

        public void AddEvent()
        {
            var evt = new TimelineEvent
            {
                Id = _nextId++,
                Date = NewJerusalem.ReadLine("Event date or time: "),
                Title = NewJerusalem.ReadLine("Event title: "),
                Description = NewJerusalem.ReadLine("Event description: ")
            };

            _events.Add(evt);
            Save();

            Console.WriteLine("\nTimeline event saved.");
        }

        public void Display()
        {
            Console.WriteLine("\n========== CHRONOLOGY ==========");

            if (_events.Count == 0)
            {
                Console.WriteLine("No timeline events recorded.");
                return;
            }

            foreach (TimelineEvent evt in _events)
            {
                Console.WriteLine("\nID: " + evt.Id
                    + "\nDate: " + evt.Date
                    + "\nTitle: " + evt.Title
                    + "\nDescription: " + evt.Description);
            }
        }

        public void Save()
        {
            try
            {
                using StreamWriter file = new StreamWriter(Filename, append: false);
                file.WriteLine(_nextId);
                foreach (TimelineEvent evt in _events)
                {
                    file.WriteLine(evt.Id);
                    file.WriteLine(Quoted.Write(evt.Date));
                    file.WriteLine(Quoted.Write(evt.Title));
                    file.WriteLine(Quoted.Write(evt.Description));
                }
            }
            catch
            {
                Console.WriteLine("Unable to save timeline.");
            }
        }

        public void Load()
        {
            if (!File.Exists(Filename))
                return;

            var reader = new QuotedReader(File.ReadAllText(Filename));
            if (!reader.TryReadInt(out _nextId))
                return;

            while (reader.TryReadInt(out int id))
            {
                var evt = new TimelineEvent { Id = id };
                if (!reader.TryReadQuoted(out evt.Date)) break;
                if (!reader.TryReadQuoted(out evt.Title)) break;
                if (!reader.TryReadQuoted(out evt.Description)) break;
                _events.Add(evt);
            }
        }
    }

    class KnowledgeCharacter
    {
        public void Respond()
        {
            string input = NewJerusalem.ReadLine("\nNew Jerusalem AI: ");
            string message = NewJerusalem.Lower(input);

            Console.Write("\nNew Jerusalem AI: ");

            if (message.Contains("truth"))
                Console.WriteLine("Truth requires examination, evidence, "
                    + "and a willingness to revise conclusions.");
            else if (message.Contains("knowledge"))
                Console.WriteLine("Knowledge grows when information is examined, "
                    + "organized, tested, and shared responsibly.");
            else if (message.Contains("question"))
                Console.WriteLine("A meaningful question can reveal what is known "
                    + "and expose what remains unknown.");
            else if (message.Contains("time"))
                Console.WriteLine("Time can be examined through events, sequences, "
                    + "measurements, and recorded observations.");
            else if (message.Contains("help"))
                Console.WriteLine("I can help organize knowledge, examine claims, "
                    + "record events, and support reflection.");
            else
                Console.WriteLine("Let's examine that carefully. What do we know, "
                    + "what remains uncertain, and what evidence "
                    + "could help us understand it?");
        }
    }

    class NewJerusalemAI
    {
        private readonly KnowledgeEngine _knowledge = new KnowledgeEngine();
        private readonly InquiryEngine _inquiry = new InquiryEngine();
        private readonly ReasoningEngine _reasoning = new ReasoningEngine();
        private readonly ReflectionEngine _reflection = new ReflectionEngine();
        private readonly ChronologyEngine _chronology = new ChronologyEngine();
        private readonly KnowledgeCharacter _character = new KnowledgeCharacter();
        private readonly EventLogger _logger = new EventLogger();

        public void Run()
        {
            _logger.Log("New Jerusalem AI started.");
            bool running = true;

            while (running)
            {
                DisplayMenu();
                string choice = NewJerusalem.ReadLine("\nSelect an option: ");

                if (choice == "1")
                {
                    _knowledge.AddRecord();
                    _logger.Log("Knowledge record created.");
                }
                else if (choice == "2")
                {
                    _knowledge.DisplayAll();
                }
                else if (choice == "3")
                {
                    _knowledge.Search();
                }
                else if (choice == "4")
                {
                    _knowledge.ShowCategories();
                }
                else if (choice == "5")
                {
                    _inquiry.BeginInquiry();
                    _logger.Log("Inquiry completed.");
                }
                else if (choice == "6")
                {
                    _reasoning.ExamineClaim();
                    _logger.Log("Claim examination completed.");
                }
                else if (choice == "7")
                {
                    _reflection.Reflect();
                    _logger.Log("Reflection completed.");
                }
                else if (choice == "8")
                {
                    _chronology.AddEvent();
                    _logger.Log("Timeline event created.");
                }
                else if (choice == "9")
                {
                    _chronology.Display();
                }
                else if (choice == "10")
                {
                    _character.Respond();
                }
                else if (choice == "11")
                {
                    DisplayStatus();
                }
                else if (choice == "0")
                {
                    running = false;
                    _logger.Log("New Jerusalem AI stopped.");
                }
                else
                {
                    Console.WriteLine("\nInvalid selection.");
                }

                if (running)
                    NewJerusalem.Pause();
            }

            Console.WriteLine("\nNew Jerusalem AI shutting down.");
        }

        private void DisplayMenu()
        {
            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine("          NEW JERUSALEM AI");
            Console.WriteLine("========================================");
            Console.WriteLine("Version: " + NewJerusalem.Version);
            Console.WriteLine(NewJerusalem.Directive);
            Console.WriteLine();
            Console.WriteLine("1. Add Knowledge");
            Console.WriteLine("2. View Knowledge");
            Console.WriteLine("3. Search Knowledge");
            Console.WriteLine("4. Knowledge Categories");
            Console.WriteLine("5. Begin Inquiry");
            Console.WriteLine("6. Examine a Claim");
            Console.WriteLine("7. Reflection Session");
            Console.WriteLine("8. Record Timeline Event");
            Console.WriteLine("9. View Chronology");
            Console.WriteLine("10. Speak with AI Character");
            Console.WriteLine("11. System Status");
            Console.WriteLine("0. Exit");
            Console.WriteLine("========================================");
        }

        private void DisplayStatus()
        {
            Console.WriteLine("\n========== SYSTEM STATUS ==========");
            Console.WriteLine("System: New Jerusalem AI");
            Console.WriteLine("Version: " + NewJerusalem.Version);
            Console.WriteLine("Knowledge records: " + _knowledge.Count());
            Console.WriteLine("Storage: Local file system");
            Console.WriteLine("Knowledge engine: Active");
            Console.WriteLine("Inquiry engine: Active");
            Console.WriteLine("Reasoning engine: Active");
            Console.WriteLine("Reflection engine: Active");
            Console.WriteLine("Chronology engine: Active");
            Console.WriteLine("Character interface: Active");
        }
    }

    class Program
    {
        static void Main()
        {
            var system = new NewJerusalemAI();
            system.Run();
        }
    }
}
