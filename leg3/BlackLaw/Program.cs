// BlackLaw — the C# mimic of BlackLawAI (Leg 1, C++).
//
// Legal intelligence engine: case files, legal issues, evidence,
// timelines, case analysis, a research framework, and a question
// assistant. Same architecture as BlackLawAI.cpp: LegalIssue,
// Evidence, CaseEvent, CaseFile, and BlackLawAI9Engine, with the
// same menu (1-9, 0 exit). Only the language changed.
//
// Note: the C++ reads every choice and every field with getline (a
// whole line at a time), so the port reads lines too — "1 " with a
// trailing space is an invalid selection, just as in the original.
// The C++ also loops forever on empty stdin (getline returns an
// empty line and the menu prints "Invalid selection."); the port
// does the same, and the hub feeds it "0\n" as the original does.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BlackLawApp
{
    // Reads stdin the way C++ getline does: to '\n', which is
    // consumed; "" on EOF.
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

    class LegalIssue
    {
        public string Category = "";
        public string Description = "";
        public string Jurisdiction = "";
        public string Status = "";
    }

    class Evidence
    {
        public string Title = "";
        public string Description = "";
        public string Date = "";
        public string Source = "";
    }

    class CaseEvent
    {
        public string Date = "";
        public string Event = "";
    }

    class CaseFile
    {
        public string CaseName = "";
        public string Jurisdiction = "";
        public string CaseNumber = "";
        public List<LegalIssue> Issues = new List<LegalIssue>();
        public List<Evidence> Evidence = new List<Evidence>();
        public List<CaseEvent> Timeline = new List<CaseEvent>();
    }

    class BlackLawAI9Engine
    {
        private readonly string _identity = "BlackLawAI9";
        private readonly string _version = "9.0";
        private string _jurisdiction = "Michigan / United States";
        private readonly List<CaseFile> _cases = new List<CaseFile>();
        private readonly Cin _cin;

        public BlackLawAI9Engine(Cin cin)
        {
            _cin = cin;
        }

        private void Line()
        {
            Console.WriteLine("\n----------------------------------------");
        }

        public void Initialize()
        {
            Line();
            Console.WriteLine(" BLACKLAWAI9 LEGAL INTELLIGENCE ENGINE");
            Console.WriteLine(" Version: " + _version);
            Console.WriteLine(" Jurisdiction: " + _jurisdiction);
            Console.WriteLine(" Status: ONLINE");
            Console.WriteLine("----------------------------------------");

            Console.WriteLine("\nBlackLawAI9: Knowledge. Analysis. Accountability.");
            Console.WriteLine("How may I assist you today?");
        }

        public void Introduce()
        {
            Console.WriteLine("\nI am BlackLawAI9, an independent legal information and case-analysis engine.");
            Console.WriteLine("My purpose is to organize information, identify legal questions, and support informed decision-making.");
        }

        public void SetJurisdiction()
        {
            Console.Write("\nEnter jurisdiction: ");
            _jurisdiction = _cin.ReadLine();

            Console.WriteLine("Jurisdiction updated to: " + _jurisdiction);
        }

        public void CreateCase()
        {
            var file = new CaseFile();

            Console.Write("\nCASE NAME: ");
            file.CaseName = _cin.ReadLine();

            Console.Write("CASE NUMBER: ");
            file.CaseNumber = _cin.ReadLine();

            Console.Write("JURISDICTION: ");
            file.Jurisdiction = _cin.ReadLine();

            _cases.Add(file);

            Console.WriteLine("\nCase created successfully.");
        }

        public void AddIssue()
        {
            if (_cases.Count == 0)
            {
                Console.WriteLine("Create a case first.");
                return;
            }

            var issue = new LegalIssue();

            Console.Write("\nLEGAL ISSUE CATEGORY: ");
            issue.Category = _cin.ReadLine();

            Console.Write("DESCRIPTION: ");
            issue.Description = _cin.ReadLine();

            Console.Write("JURISDICTION: ");
            issue.Jurisdiction = _cin.ReadLine();

            issue.Status = "Under Review";

            _cases[_cases.Count - 1].Issues.Add(issue);

            Console.WriteLine("Legal issue added.");
        }

        public void AddEvidence()
        {
            if (_cases.Count == 0)
            {
                Console.WriteLine("Create a case first.");
                return;
            }

            var item = new Evidence();

            Console.Write("\nEVIDENCE TITLE: ");
            item.Title = _cin.ReadLine();

            Console.Write("DESCRIPTION: ");
            item.Description = _cin.ReadLine();

            Console.Write("DATE: ");
            item.Date = _cin.ReadLine();

            Console.Write("SOURCE: ");
            item.Source = _cin.ReadLine();

            _cases[_cases.Count - 1].Evidence.Add(item);

            Console.WriteLine("Evidence recorded.");
        }

        public void AddTimelineEvent()
        {
            if (_cases.Count == 0)
            {
                Console.WriteLine("Create a case first.");
                return;
            }

            var item = new CaseEvent();

            Console.Write("\nEVENT DATE: ");
            item.Date = _cin.ReadLine();

            Console.Write("EVENT DESCRIPTION: ");
            item.Event = _cin.ReadLine();

            _cases[_cases.Count - 1].Timeline.Add(item);

            Console.WriteLine("Timeline event recorded.");
        }

        public void AnalyzeCase()
        {
            if (_cases.Count == 0)
            {
                Console.WriteLine("No cases available.");
                return;
            }

            CaseFile file = _cases[_cases.Count - 1];

            Line();

            Console.WriteLine("BLACKLAWAI9 CASE ANALYSIS");
            Console.WriteLine("Case: " + file.CaseName);
            Console.WriteLine("Number: " + file.CaseNumber);
            Console.WriteLine("Jurisdiction: " + file.Jurisdiction);

            Console.WriteLine("\nLEGAL ISSUES: " + file.Issues.Count);

            foreach (LegalIssue issue in file.Issues)
            {
                Console.WriteLine("\n- " + issue.Category);
                Console.WriteLine("  " + issue.Description);
                Console.WriteLine("  Status: " + issue.Status);
            }

            Console.WriteLine("\nEVIDENCE ITEMS: " + file.Evidence.Count);

            foreach (Evidence item in file.Evidence)
            {
                Console.WriteLine("- " + item.Title + " | " + item.Date);
            }

            Console.WriteLine("\nTIMELINE EVENTS: " + file.Timeline.Count);

            foreach (CaseEvent item in file.Timeline)
            {
                Console.WriteLine("- " + item.Date + ": " + item.Event);
            }

            Line();

            Console.WriteLine("ANALYSIS STATUS: ORGANIZED");
            Console.WriteLine("LEGAL CONCLUSIONS: NOT ESTABLISHED");
            Console.WriteLine("ATTORNEY REVIEW: RECOMMENDED");
        }

        public void LegalFramework()
        {
            Line();

            Console.WriteLine("LEGAL RESEARCH FRAMEWORK");

            Console.WriteLine("1. Identify the legal question.");
            Console.WriteLine("2. Identify the applicable jurisdiction.");
            Console.WriteLine("3. Locate relevant statutes.");
            Console.WriteLine("4. Locate relevant court decisions.");
            Console.WriteLine("5. Compare facts against legal elements.");
            Console.WriteLine("6. Identify supporting evidence.");
            Console.WriteLine("7. Identify contrary evidence.");
            Console.WriteLine("8. Record uncertainties and missing facts.");
            Console.WriteLine("9. Prepare findings for human review.");

            Line();
        }

        public void Assistant()
        {
            Console.Write("\nYOU: ");
            string question = _cin.ReadLine();

            Console.Write("\nBLACKLAWAI9: ");

            if (question.Length == 0)
            {
                Console.WriteLine("Please enter a question.");
                return;
            }

            // The C++ lowercases with the C locale: ASCII only.
            string lower = LowerAscii(question);

            if (lower.Contains("rights"))
            {
                Console.WriteLine("Let's identify the applicable rights, jurisdiction, relevant facts, and potential legal protections.");
            }
            else if (lower.Contains("evidence"))
            {
                Console.WriteLine("Evidence should be documented with its source, date, authenticity, and relationship to the legal issue.");
            }
            else if (lower.Contains("case"))
            {
                Console.WriteLine("We can organize the case into facts, issues, applicable law, evidence, and possible arguments.");
            }
            else
            {
                Console.WriteLine("Your question has been received. A full legal assessment requires applicable legal sources and facts.");
            }

            Console.WriteLine("This is legal information, not a verified legal opinion.");
        }

        private static string LowerAscii(string text)
        {
            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                sb.Append((c >= 'A' && c <= 'Z') ? (char)(c + 32) : c);
            }
            return sb.ToString();
        }

        public void ShowMenu()
        {
            Line();

            Console.WriteLine("1. Introduce BlackLawAI9");
            Console.WriteLine("2. Change jurisdiction");
            Console.WriteLine("3. Create case file");
            Console.WriteLine("4. Add legal issue");
            Console.WriteLine("5. Add evidence");
            Console.WriteLine("6. Add timeline event");
            Console.WriteLine("7. Analyze latest case");
            Console.WriteLine("8. Legal research framework");
            Console.WriteLine("9. Ask BlackLawAI9");
            Console.WriteLine("0. Exit");

            Line();
        }

        public void Run()
        {
            Initialize();

            bool running = true;

            while (running)
            {
                ShowMenu();

                Console.Write("SELECT: ");

                string choice = _cin.ReadLine();

                if (choice == "1") Introduce();
                else if (choice == "2") SetJurisdiction();
                else if (choice == "3") CreateCase();
                else if (choice == "4") AddIssue();
                else if (choice == "5") AddEvidence();
                else if (choice == "6") AddTimelineEvent();
                else if (choice == "7") AnalyzeCase();
                else if (choice == "8") LegalFramework();
                else if (choice == "9") Assistant();
                else if (choice == "0")
                {
                    Console.WriteLine("\nBlackLawAI9 shutting down.");
                    running = false;
                }
                else
                {
                    Console.WriteLine("Invalid selection.");
                }
            }
        }
    }

    class Program
    {
        static void Main()
        {
            var engine = new BlackLawAI9Engine(new Cin(Console.In));
            engine.Run();
        }
    }
}
