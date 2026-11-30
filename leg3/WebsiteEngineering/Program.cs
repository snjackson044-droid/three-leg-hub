// WebsiteEngineering — the C# mimic of WebsiteEngineeringSite (Leg 1, C++).
//
// Full-scale website and program builder. Same architecture as
// WebsiteEngineeringSite.cpp: Core (DataPacket, Engine, EngineRegistry),
// HomeEngine, CustomerBrief, TemplateLibrary, BriefEngine,
// SiteBuilderEngine, ProgramBuilderEngine, ArchitectCharacter,
// ProjectMemory, EventLogger, and CentralNode, with the same menu
// (1-7, 0 exit) and the same --demo run (Rosewood Bakery). Only the
// language changed.
//
// Note: the C++ reads the menu choice with operator>> (an int token,
// rest of line discarded) and reads fields with getline, so the port
// carries a small Cin reader that does the same, instead of using
// Console.ReadLine for the choice.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace WebsiteEngineeringApp
{
    // Reads stdin the way C++ iostreams do: operator>> skips
    // whitespace and reads one int token; getline reads to '\n'.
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

        // std::getline: reads to '\n', which is consumed; "" on EOF.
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

    // ======= CORE INFRASTRUCTURE =======
    static class Core
    {
        public class DataPacket
        {
            public string Id = "";
            public string SourceEngine = "";
            public Dictionary<string, string> Metadata = new Dictionary<string, string>();
        }

        public abstract class Engine
        {
            protected string EngineName;
            protected bool IsActive;

            protected Engine(string name)
            {
                EngineName = name;
                IsActive = false;
            }

            public abstract void Initialize();
            public abstract void Shutdown();
            public abstract DataPacket Process(DataPacket input);
            public string GetName() => EngineName;
        }

        public class EngineRegistry
        {
            private readonly List<Engine> _engines = new List<Engine>();
            public void RegisterEngine(Engine engine) { _engines.Add(engine); }
            public void StartAll() { foreach (Engine e in _engines) e.Initialize(); }
            public void StopAll() { foreach (Engine e in _engines) e.Shutdown(); }
        }
    }

    // ======= HOME MODULE =======
    static class HomeModule
    {
        public class HomeEngine : Core.Engine
        {
            public HomeEngine() : base("HomeEngine") { }
            public override void Initialize() { IsActive = true; Console.WriteLine("[HomeEngine] Initialized"); }
            public override void Shutdown() { IsActive = false; Console.WriteLine("[HomeEngine] Shutdown"); }
            public override Core.DataPacket Process(Core.DataPacket input) => new Core.DataPacket();
        }
    }

    // ======= CUSTOMER BRIEF =======
    // What the customer described, in a structured form the builders can use.
    class CustomerBrief
    {
        public string BusinessName = "";
        public string SiteType = "";   // Business, Portfolio, Shop, Blog
        public string Tagline = "";
        public string Theme = "";      // warm, modern, dark, fresh
        public List<string> Pages = new List<string>();
        public List<string> Features = new List<string>();

        public bool IsComplete() =>
            BusinessName.Length > 0 && SiteType.Length > 0 && Pages.Count > 0;

        public string Slug()
        {
            var sb = new StringBuilder();
            foreach (char c in BusinessName)
            {
                if (c == ' ') sb.Append('_');
                else if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
                    sb.Append(char.ToLowerInvariant(c));
            }
            if (sb.Length == 0) return "site";
            return sb.ToString();
        }
    }

    // ======= TEMPLATE LIBRARY =======
    // Page sets and colour themes for each kind of site.
    static class TemplateLibrary
    {
        public static List<string> PagesFor(string siteType)
        {
            if (siteType == "Shop") return new List<string> { "Home", "Shop", "About", "Contact" };
            if (siteType == "Portfolio") return new List<string> { "Home", "Work", "About", "Contact" };
            if (siteType == "Blog") return new List<string> { "Home", "Articles", "About", "Contact" };
            return new List<string> { "Home", "About", "Services", "Contact" };  // Business default
        }

        // theme -> {primary, background, accent}
        public static Dictionary<string, string> ColorsFor(string theme)
        {
            if (theme == "modern") return new Dictionary<string, string> { { "primary", "#2563eb" }, { "background", "#f8fafc" }, { "accent", "#0ea5e9" } };
            if (theme == "dark") return new Dictionary<string, string> { { "primary", "#f59e0b" }, { "background", "#111827" }, { "accent", "#fbbf24" } };
            if (theme == "fresh") return new Dictionary<string, string> { { "primary", "#059669" }, { "background", "#f0fdf4" }, { "accent", "#34d399" } };
            return new Dictionary<string, string> { { "primary", "#b45309" }, { "background", "#fffbeb" }, { "accent", "#d97706" } };  // warm default
        }
    }

    // ======= BRIEF ENGINE =======
    // Turns a customer's words into a structured brief.
    static class BriefModule
    {
        public class BriefEngine : Core.Engine
        {
            private CustomerBrief _brief = new CustomerBrief();
            private bool _hasBrief = false;

            public BriefEngine() : base("BriefEngine") { }
            public override void Initialize() { IsActive = true; Console.WriteLine("[BriefEngine] Initialized"); }
            public override void Shutdown() { IsActive = false; Console.WriteLine("[BriefEngine] Shutdown"); }
            public override Core.DataPacket Process(Core.DataPacket input) => new Core.DataPacket();

            public void CreateBrief(CustomerBrief b)
            {
                _brief = b;
                if (_brief.Pages.Count == 0) _brief.Pages = TemplateLibrary.PagesFor(_brief.SiteType);
                if (_brief.Theme.Length == 0) _brief.Theme = "warm";
                _hasBrief = true;
                Console.WriteLine("[BriefEngine] Brief recorded for '" + _brief.BusinessName + "' (" + _brief.SiteType + ")");
            }

            public bool HasCurrentBrief() => _hasBrief;
            public CustomerBrief GetBrief() => _brief;

            public void ShowBrief()
            {
                if (!_hasBrief) { Console.WriteLine("No brief yet. Describe a site first."); return; }
                Console.WriteLine("--- CUSTOMER BRIEF ---");
                Console.WriteLine("Business: " + _brief.BusinessName);
                Console.WriteLine("Type: " + _brief.SiteType);
                Console.WriteLine("Tagline: " + _brief.Tagline);
                Console.WriteLine("Theme: " + _brief.Theme);
                Console.Write("Pages:");
                foreach (string p in _brief.Pages) Console.Write(" " + p);
                Console.WriteLine();
                Console.Write("Features:");
                foreach (string f in _brief.Features) Console.Write(" " + f);
                Console.WriteLine();
            }
        }
    }

    // ======= SITE BUILDER ENGINE =======
    // Turns a brief into real website files: one HTML page per page in the brief.
    static class SiteBuilderModule
    {
        public class BuildReport
        {
            public bool Ok = false;
            public List<string> Files = new List<string>();
            public string Summary = "";
        }

        public class SiteBuilderEngine : Core.Engine
        {
            public SiteBuilderEngine() : base("SiteBuilderEngine") { }
            public override void Initialize() { IsActive = true; Console.WriteLine("[SiteBuilderEngine] Initialized"); }
            public override void Shutdown() { IsActive = false; Console.WriteLine("[SiteBuilderEngine] Shutdown"); }
            public override Core.DataPacket Process(Core.DataPacket input) => new Core.DataPacket();

            public string PageHtml(CustomerBrief brief, string page)
            {
                Dictionary<string, string> colors = TemplateLibrary.ColorsFor(brief.Theme);
                var nav = new StringBuilder();
                foreach (string p in brief.Pages)
                {
                    nav.Append("<a href=\"" + brief.Slug() + "_" + Lower(p) + ".html\">" + p + "</a> ");
                }
                var features = new StringBuilder();
                foreach (string f in brief.Features) features.Append("<li>" + f + "</li>\n");
                var html = new StringBuilder();
                html.Append("<!DOCTYPE html>\n<html>\n<head>\n<meta charset=\"utf-8\">\n"
                    + "<title>" + brief.BusinessName + " - " + page + "</title>\n"
                    + "<style>body{font-family:sans-serif;background:" + colors["background"]
                    + ";color:#1f2937;margin:0}header{background:" + colors["primary"]
                    + ";color:#fff;padding:24px}header a{color:#fff;margin-right:16px}"
                    + "main{padding:24px}.tag{color:" + colors["accent"] + "}</style>\n</head>\n<body>\n"
                    + "<header><h1>" + brief.BusinessName + "</h1><p class=\"tag\">" + brief.Tagline + "</p><nav>"
                    + nav.ToString() + "</nav></header>\n"
                    + "<main><h2>" + page + "</h2>\n"
                    + "<p>Welcome to " + brief.BusinessName + " — " + brief.Tagline + "</p>\n");
                if (brief.Features.Count > 0) html.Append("<h3>What we offer</h3>\n<ul>\n" + features.ToString() + "</ul>\n");
                html.Append("<p><a href=\"" + brief.Slug() + "_contact.html\">Get in touch</a></p>\n"
                    + "</main>\n<footer><p>Built for " + brief.BusinessName + " by WebsiteEngineeringSite</p></footer>\n"
                    + "</body>\n</html>\n");
                return html.ToString();
            }

            public BuildReport BuildSite(CustomerBrief brief)
            {
                var report = new BuildReport();
                if (!brief.IsComplete())
                {
                    report.Summary = "Cannot build: the brief is incomplete.";
                    return report;
                }
                foreach (string page in brief.Pages)
                {
                    string filename = brief.Slug() + "_" + Lower(page) + ".html";
                    try
                    {
                        File.WriteAllText(filename, PageHtml(brief, page), new UTF8Encoding(false));
                    }
                    catch
                    {
                        report.Summary = "Cannot build: could not write " + filename;
                        return report;
                    }
                    report.Files.Add(filename);
                }
                report.Ok = true;
                report.Summary = "Site built for '" + brief.BusinessName + "': " + report.Files.Count + " pages";
                Console.WriteLine("[SiteBuilderEngine] " + report.Summary);
                foreach (string f in report.Files) Console.WriteLine("  wrote " + f);
                return report;
            }

            private static string Lower(string s) => s.ToLowerInvariant();
        }
    }

    // ======= PROGRAM BUILDER ENGINE =======
    // Turns a brief into a program scaffold the customer can build on.
    static class ProgramBuilderModule
    {
        public class ProgramReport
        {
            public bool Ok = false;
            public List<string> Files = new List<string>();
            public string Summary = "";
        }

        public class ProgramBuilderEngine : Core.Engine
        {
            public ProgramBuilderEngine() : base("ProgramBuilderEngine") { }
            public override void Initialize() { IsActive = true; Console.WriteLine("[ProgramBuilderEngine] Initialized"); }
            public override void Shutdown() { IsActive = false; Console.WriteLine("[ProgramBuilderEngine] Shutdown"); }
            public override Core.DataPacket Process(Core.DataPacket input) => new Core.DataPacket();

            public ProgramReport BuildProgram(CustomerBrief brief)
            {
                var report = new ProgramReport();
                if (!brief.IsComplete())
                {
                    report.Summary = "Cannot build: the brief is incomplete.";
                    return report;
                }
                string baseName = brief.Slug() + "_program";
                string cppFile = baseName + ".cpp";
                string readmeFile = baseName + "_README.txt";
                try
                {
                    var cpp = new StringBuilder();
                    cpp.Append("// " + brief.BusinessName + " — generated program scaffold\n"
                        + "// Type: " + brief.SiteType + ". Built by WebsiteEngineeringSite.\n"
                        + "#include <iostream>\n\n"
                        + "int main() {\n"
                        + "    std::cout << \"Welcome to " + brief.BusinessName + "!\\n\";\n"
                        + "    std::cout << \"" + brief.Tagline + "\\n\";\n"
                        + "    return 0;\n}\n");
                    File.WriteAllText(cppFile, cpp.ToString(), new UTF8Encoding(false));
                    var readme = new StringBuilder();
                    readme.Append(brief.BusinessName + "\n"
                        + "Type: " + brief.SiteType + "\n"
                        + "Tagline: " + brief.Tagline + "\n"
                        + "Features:");
                    foreach (string f in brief.Features) readme.Append(" " + f);
                    readme.Append("\nBuild: g++ -std=c++17 -o " + baseName + " " + cppFile + "\n");
                    File.WriteAllText(readmeFile, readme.ToString(), new UTF8Encoding(false));
                }
                catch
                {
                    report.Summary = "Cannot build: could not write program files.";
                    return report;
                }
                report.Files.Add(cppFile);
                report.Files.Add(readmeFile);
                report.Ok = true;
                report.Summary = "Program built for '" + brief.BusinessName + "': " + report.Files.Count + " files";
                Console.WriteLine("[ProgramBuilderEngine] " + report.Summary);
                foreach (string f in report.Files) Console.WriteLine("  wrote " + f);
                return report;
            }
        }
    }

    // ======= ARCHITECT CHARACTER =======
    // The AI character who talks to the customer, confirms the brief,
    // and presents the finished site or program.
    class ArchitectCharacter
    {
        private string _name = "Architect";
        public string GetName() => _name;
        public void SetName(string n) { if (n.Length > 0) _name = n; }

        public void Greet()
        {
            Console.WriteLine("[" + _name + "] Hello! Tell me about the website or program you need,\n"
                + "and I will build it to suit you.");
        }

        public void ConfirmBrief(CustomerBrief brief)
        {
            Console.WriteLine("[" + _name + "] Got it — a " + brief.SiteType + " site for '"
                + brief.BusinessName + "', " + brief.Pages.Count + " pages, "
                + brief.Theme + " theme. I will build that for you.");
        }

        public void PresentSite(SiteBuilderModule.BuildReport report)
        {
            if (!report.Ok) { Console.WriteLine("[" + _name + "] " + report.Summary); return; }
            Console.WriteLine("[" + _name + "] Your site is ready: " + report.Summary + ".\n"
                + "Open the first page in a browser to see it.");
        }

        public void PresentProgram(ProgramBuilderModule.ProgramReport report)
        {
            if (!report.Ok) { Console.WriteLine("[" + _name + "] " + report.Summary); return; }
            Console.WriteLine("[" + _name + "] Your program is ready: " + report.Summary + ".");
        }

        public void Respond(string text)
        {
            string lower = text.ToLowerInvariant();
            if (lower.Contains("site") || lower.Contains("website"))
                Console.WriteLine("[" + _name + "] I build websites — tell me the business name, the kind of site, and the pages you want.");
            else if (lower.Contains("program") || lower.Contains("app"))
                Console.WriteLine("[" + _name + "] I build programs too — tell me what it should do and I will scaffold it for you.");
            else if (lower.Contains("price") || lower.Contains("cost"))
                Console.WriteLine("[" + _name + "] Every build is shaped to the brief — tell me what you need and I will scope it.");
            else if (lower.Contains("help"))
                Console.WriteLine("[" + _name + "] Describe a site or a program and I will build it. Try option 1 in the menu to start a brief.");
            else
                Console.WriteLine("[" + _name + "] Noted. Tell me more about the site or program you have in mind.");
        }
    }

    // ======= PROJECT MEMORY =======
    // Persistent record of every site and program built for customers.
    class ProjectMemory
    {
        private const string Filename = "website_projects.txt";

        public void Record(string kind, CustomerBrief brief, List<string> files)
        {
            try
            {
                using var outFile = new StreamWriter(Filename, append: true, new UTF8Encoding(false));
                string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                outFile.Write(stamp + " | " + kind + " | " + brief.BusinessName + " | " + brief.SiteType
                    + " | " + files.Count + " files\n");
            }
            catch
            {
                // The C++ version silently skips a failed write.
            }
        }

        public void ListProjects()
        {
            if (!File.Exists(Filename)) { Console.WriteLine("No projects built yet."); return; }
            Console.WriteLine("--- BUILT PROJECTS ---");
            bool any = false;
            foreach (string line in File.ReadLines(Filename))
            {
                Console.WriteLine(line);
                any = true;
            }
            if (!any) Console.WriteLine("No projects built yet.");
        }
    }

    // ======= EVENT LOGGER =======
    class EventLogger
    {
        private const string Filename = "website_events.txt";

        public void Log(string evt)
        {
            try
            {
                using var outFile = new StreamWriter(Filename, append: true, new UTF8Encoding(false));
                string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                outFile.Write(stamp + " | " + evt + "\n");
            }
            catch
            {
                // The C++ version silently skips a failed write.
            }
        }
    }

    // ======= CENTRAL NODE =======
    class CentralNode
    {
        private readonly Core.EngineRegistry _registry = new Core.EngineRegistry();
        private readonly HomeModule.HomeEngine _home = new HomeModule.HomeEngine();
        private readonly BriefModule.BriefEngine _briefEngine = new BriefModule.BriefEngine();
        private readonly SiteBuilderModule.SiteBuilderEngine _siteBuilder = new SiteBuilderModule.SiteBuilderEngine();
        private readonly ProgramBuilderModule.ProgramBuilderEngine _programBuilder = new ProgramBuilderModule.ProgramBuilderEngine();
        private readonly ArchitectCharacter _architect = new ArchitectCharacter();
        private readonly ProjectMemory _memory = new ProjectMemory();
        private readonly EventLogger _logger = new EventLogger();
        private readonly Cin _cin;

        public CentralNode(Cin cin)
        {
            _cin = cin;
            _registry.RegisterEngine(_home);
            _registry.RegisterEngine(_briefEngine);
            _registry.RegisterEngine(_siteBuilder);
            _registry.RegisterEngine(_programBuilder);
        }

        public void Initialize() { _registry.StartAll(); }
        public void Shutdown() { _registry.StopAll(); }

        public void RunDemo()
        {
            Console.WriteLine("--- DEMO RUN ---");
            _architect.Greet();
            var brief = new CustomerBrief
            {
                BusinessName = "Rosewood Bakery",
                SiteType = "Business",
                Tagline = "Fresh bread, baked every morning.",
                Theme = "warm",
                Features = new List<string> { "Daily menu", "Order form", "Opening hours" }
            };
            _briefEngine.CreateBrief(brief);
            _briefEngine.ShowBrief();
            _architect.ConfirmBrief(_briefEngine.GetBrief());
            SiteBuilderModule.BuildReport site = _siteBuilder.BuildSite(_briefEngine.GetBrief());
            _architect.PresentSite(site);
            if (site.Ok)
            {
                _memory.Record("site", brief, site.Files);
                _logger.Log("Demo site built for Rosewood Bakery");
            }
            ProgramBuilderModule.ProgramReport program = _programBuilder.BuildProgram(_briefEngine.GetBrief());
            _architect.PresentProgram(program);
            if (program.Ok) _memory.Record("program", brief, program.Files);
        }

        public void DescribeSite()
        {
            var brief = new CustomerBrief();
            Console.Write("Business name: ");
            brief.BusinessName = _cin.ReadLine();
            Console.Write("Site type (Business/Portfolio/Shop/Blog): ");
            brief.SiteType = _cin.ReadLine();
            if (brief.SiteType.Length == 0) brief.SiteType = "Business";
            Console.Write("Tagline: ");
            brief.Tagline = _cin.ReadLine();
            Console.Write("Theme (warm/modern/dark/fresh): ");
            brief.Theme = _cin.ReadLine();
            Console.Write("Features, comma separated (or blank): ");
            string line = _cin.ReadLine();
            foreach (string raw in line.Split(','))
            {
                string feature = raw;
                if (feature.Length > 0 && feature[0] == ' ') feature = feature.Substring(1);
                if (feature.Length > 0) brief.Features.Add(feature);
            }
            _briefEngine.CreateBrief(brief);
            _architect.ConfirmBrief(_briefEngine.GetBrief());
            _logger.Log("Brief created for " + brief.BusinessName);
        }

        public void BuildSite()
        {
            if (!_briefEngine.HasCurrentBrief()) { Console.WriteLine("Describe a site first (option 1)."); return; }
            SiteBuilderModule.BuildReport report = _siteBuilder.BuildSite(_briefEngine.GetBrief());
            _architect.PresentSite(report);
            if (report.Ok)
            {
                _memory.Record("site", _briefEngine.GetBrief(), report.Files);
                _logger.Log("Site built for " + _briefEngine.GetBrief().BusinessName);
            }
        }

        public void BuildProgram()
        {
            if (!_briefEngine.HasCurrentBrief()) { Console.WriteLine("Describe a site first (option 1)."); return; }
            ProgramBuilderModule.ProgramReport report = _programBuilder.BuildProgram(_briefEngine.GetBrief());
            _architect.PresentProgram(report);
            if (report.Ok)
            {
                _memory.Record("program", _briefEngine.GetBrief(), report.Files);
                _logger.Log("Program built for " + _briefEngine.GetBrief().BusinessName);
            }
        }

        public void Talk()
        {
            Console.WriteLine("Say something to " + _architect.GetName() + " (blank to stop):");
            while (true)
            {
                Console.Write("You: ");
                string line = _cin.ReadLine();
                if (line.Length == 0) break;
                _architect.Respond(line);
            }
        }

        public void ShowBrief() { _briefEngine.ShowBrief(); }
        public void ListProjects() { _memory.ListProjects(); }
    }

    // ======= MAIN =======
    class Program
    {
        static void ShowMenu()
        {
            Console.WriteLine();
            Console.WriteLine("===== WEBSITE ENGINEERING SITE =====");
            Console.WriteLine("1. Describe a site (new customer brief)");
            Console.WriteLine("2. Show the current brief");
            Console.WriteLine("3. Build the site from the brief");
            Console.WriteLine("4. Build a program from the brief");
            Console.WriteLine("5. List built projects");
            Console.WriteLine("6. Talk to Architect");
            Console.WriteLine("7. Run demo (Rosewood Bakery)");
            Console.WriteLine("0. Exit");
            Console.Write("Choice: ");
        }

        static void Main(string[] args)
        {
            var cin = new Cin(Console.In);
            var centralNode = new CentralNode(cin);
            centralNode.Initialize();
            // --demo runs the Rosewood Bakery demo with no keyboard input, so
            // automated tests never depend on piping keystrokes into the menu.
            // (C# args[0] is the first argument; C++ argv[1] is the same one.)
            if (args.Length > 0 && args[0] == "--demo")
            {
                centralNode.RunDemo();
                centralNode.Shutdown();
                return;
            }
            int choice = -1;
            while (choice != 0)
            {
                ShowMenu();
                if (!cin.ReadInt(out choice)) break;
                cin.ReadLine(); // discard the rest of the line
                switch (choice)
                {
                    case 1: centralNode.DescribeSite(); break;
                    case 2: centralNode.ShowBrief(); break;
                    case 3: centralNode.BuildSite(); break;
                    case 4: centralNode.BuildProgram(); break;
                    case 5: centralNode.ListProjects(); break;
                    case 6: centralNode.Talk(); break;
                    case 7: centralNode.RunDemo(); break;
                    case 0: Console.WriteLine("Goodbye."); break;
                    default: Console.WriteLine("Unknown choice."); break;
                }
            }
            centralNode.Shutdown();
        }
    }
}
