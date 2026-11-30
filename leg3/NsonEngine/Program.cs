// NsonEngine — the C# mimic of NsonEngine1-2-3AI (Leg 1, C++).
//
// Computer code maker: generates C++ classes and projects, Python
// scripts, and HTML pages from templates. Same architecture as
// "Nsonengine1 2 3 AI.cpp": CodeValidator, FileMaker,
// TemplateLibrary, CodeGenerator, and NsonCore, with the same menu
// (1-6, 0 exit). Only the language changed.
//
// Note: the C++ reads the menu choice with operator>> (an int token)
// and the name with operator>> (one word), so the port carries the
// same small Cin reader as the other mimics. The C++ also loops
// forever on empty stdin (a failed read is cleared and the menu
// reprints); the port does the same, and the hub feeds it "0\n" as
// the original does.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NsonEngineApp
{
    // Reads stdin the way C++ iostreams do: operator>> skips
    // whitespace and reads one int token or one word.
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

        // ignore to EOL: reads to '\n', which is consumed; "" on EOF.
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

    class GeneratedFile
    {
        public string Name = "";
        public string Language = "";
        public string Path = "";
    }

    static class CodeValidator
    {
        // The C++ uses the C locale: ASCII letters and digits only.
        public static bool ValidName(string name)
        {
            if (name.Length == 0 ||
                !((name[0] >= 'a' && name[0] <= 'z') ||
                  (name[0] >= 'A' && name[0] <= 'Z') ||
                  name[0] == '_'))
            {
                return false;
            }

            foreach (char c in name)
            {
                if (!((c >= 'a' && c <= 'z') ||
                      (c >= 'A' && c <= 'Z') ||
                      (c >= '0' && c <= '9') ||
                      c == '_'))
                    return false;
            }

            return true;
        }
    }

    class FileMaker
    {
        public bool Write(string path, string content)
        {
            try
            {
                string? parent = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(parent))
                    Directory.CreateDirectory(parent);

                if (File.Exists(path) || Directory.Exists(path))
                {
                    Console.WriteLine("File already exists: " + path);
                    return false;
                }

                File.WriteAllText(path, content, new UTF8Encoding(false));
                return true;
            }
            catch (Exception error)
            {
                Console.WriteLine("File error: " + error.Message);
                return false;
            }
        }
    }

    static class TemplateLibrary
    {
        public static string CppMain() =>
            "#include <iostream>\n"
            + "#include <string>\n"
            + "\n"
            + "int main() {\n"
            + "    std::cout << \"Hello from NsonEngine generated code!\" << std::endl;\n"
            + "    return 0;\n"
            + "}\n";

        public static string PythonMain() =>
            "def main():\n"
            + "    print(\"Hello from NsonEngine generated code!\")\n"
            + "\n"
            + "if __name__ == \"__main__\":\n"
            + "    main()\n";

        public static string HTMLMain() =>
            "<!DOCTYPE html>\n"
            + "<html lang=\"en\">\n"
            + "<head>\n"
            + "    <meta charset=\"UTF-8\">\n"
            + "    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">\n"
            + "    <title>NsonEngine Generated Page</title>\n"
            + "</head>\n"
            + "<body>\n"
            + "    <h1>Hello from NsonEngine!</h1>\n"
            + "    <p>Your generated web page is ready.</p>\n"
            + "</body>\n"
            + "</html>\n";

        public static string CppHeader(string name)
        {
            // The C++ computes a guard name here but never uses it;
            // the file starts with #pragma once.
            string guard = name + "_H";
            _ = guard;

            return "#pragma once\n\n"
                + "#include <string>\n\n"
                + "class " + name + " {\n"
                + "public:\n"
                + "    " + name + "();\n"
                + "    void Execute();\n"
                + "};\n";
        }

        public static string CppImplementation(string name) =>
            "#include \"" + name + ".h\"\n"
            + "#include <iostream>\n\n"
            + name + "::" + name + "() = default;\n\n"
            + "void " + name + "::Execute() {\n"
            + "    std::cout << \"" + name + " is running.\\n\";\n"
            + "}\n";

        public static string CMake(string name) =>
            "cmake_minimum_required(VERSION 3.16)\n"
            + "project(" + name + " LANGUAGES CXX)\n\n"
            + "set(CMAKE_CXX_STANDARD 17)\n"
            + "set(CMAKE_CXX_STANDARD_REQUIRED ON)\n\n"
            + "add_executable(" + name + " main.cpp)\n";

        public static string Readme(string name) =>
            "# " + name + "\n\n"
            + "Generated by NsonEngine.\n\n"
            + "C++17 project.\n\n"
            + "## Build\n\n"
            + "cmake -S . -B build\n"
            + "cmake --build build\n";
    }

    class CodeGenerator
    {
        private readonly FileMaker _files = new FileMaker();
        private readonly List<GeneratedFile> _history = new List<GeneratedFile>();

        private void Record(string name, string language, string path)
        {
            _history.Add(new GeneratedFile { Name = name, Language = language, Path = path });
        }

        private static bool Exists(string path) =>
            File.Exists(path) || Directory.Exists(path);

        public bool GenerateCpp(string name)
        {
            if (!CodeValidator.ValidName(name))
            {
                Console.WriteLine("Invalid class name.");
                return false;
            }

            string folder = "NsonOutput/" + name;

            if (Exists(folder))
            {
                Console.WriteLine("Project folder already exists.");
                return false;
            }

            bool header = _files.Write(
                folder + "/" + name + ".h",
                TemplateLibrary.CppHeader(name)
            );

            bool source = _files.Write(
                folder + "/" + name + ".cpp",
                TemplateLibrary.CppImplementation(name)
            );

            if (header && source)
            {
                Record(name, "C++", folder);
                Console.WriteLine("C++ class generated successfully.");
                return true;
            }

            return false;
        }

        public bool GenerateCppProject(string name)
        {
            if (!CodeValidator.ValidName(name))
            {
                Console.WriteLine("Invalid project name.");
                return false;
            }

            string folder = "NsonOutput/" + name;

            if (Exists(folder))
            {
                Console.WriteLine("Project folder already exists.");
                return false;
            }

            bool main = _files.Write(
                folder + "/main.cpp",
                TemplateLibrary.CppMain()
            );

            bool cmake = _files.Write(
                folder + "/CMakeLists.txt",
                TemplateLibrary.CMake(name)
            );

            bool readme = _files.Write(
                folder + "/README.md",
                TemplateLibrary.Readme(name)
            );

            if (main && cmake && readme)
            {
                Record(name, "C++ Project", folder);
                Console.WriteLine("C++ project generated successfully.");
                return true;
            }

            return false;
        }

        public bool GeneratePython(string name)
        {
            if (!CodeValidator.ValidName(name))
            {
                Console.WriteLine("Invalid Python filename.");
                return false;
            }

            string path = "NsonOutput/" + name + ".py";

            if (_files.Write(path, TemplateLibrary.PythonMain()))
            {
                Record(name, "Python", path);
                Console.WriteLine("Python file generated successfully.");
                return true;
            }

            return false;
        }

        public bool GenerateHTML(string name)
        {
            if (!CodeValidator.ValidName(name))
            {
                Console.WriteLine("Invalid HTML filename.");
                return false;
            }

            string path = "NsonOutput/" + name + ".html";

            if (_files.Write(path, TemplateLibrary.HTMLMain()))
            {
                Record(name, "HTML", path);
                Console.WriteLine("HTML page generated successfully.");
                return true;
            }

            return false;
        }

        public void DisplayHistory()
        {
            Console.WriteLine("\n===== GENERATION HISTORY =====");

            if (_history.Count == 0)
            {
                Console.WriteLine("No generated files this session.");
                return;
            }

            foreach (GeneratedFile item in _history)
            {
                Console.WriteLine(item.Name + " | " + item.Language + " | " + item.Path);
            }
        }

        public void DisplayTemplates()
        {
            Console.WriteLine("\n===== TEMPLATE LIBRARY =====");
            Console.WriteLine("1. C++ Main Program");
            Console.WriteLine("2. C++ Class");
            Console.WriteLine("3. C++ Project");
            Console.WriteLine("4. Python Script");
            Console.WriteLine("5. HTML Page");
        }
    }

    class NsonCore
    {
        private readonly CodeGenerator _generator = new CodeGenerator();
        private readonly Cin _cin;
        private bool _running = true;

        public NsonCore(Cin cin)
        {
            _cin = cin;
        }

        public void Initialize()
        {
            Console.WriteLine();
            Console.WriteLine("====================================");
            Console.WriteLine("          NSON ENGINE");
            Console.WriteLine("       COMPUTER CODE MAKER");
            Console.WriteLine("====================================");

            Console.WriteLine("Code generation system initialized.");
            Console.WriteLine("Output directory: NsonOutput/");
        }

        public void Run()
        {
            Initialize();

            while (_running)
            {
                DisplayMenu();

                Console.Write("\nSelect operation: ");

                if (!_cin.ReadInt(out int choice))
                {
                    _cin.ReadLine(); // discard the rest of the line
                    Console.WriteLine("Invalid input.");
                    continue;
                }

                Process(choice);
            }
        }

        private void DisplayMenu()
        {
            Console.WriteLine("\n====================================");
            Console.WriteLine("          NSON ENGINE MENU");
            Console.WriteLine("====================================");

            Console.WriteLine("1. Generate C++ Class");
            Console.WriteLine("2. Generate C++ Project");
            Console.WriteLine("3. Generate Python Script");
            Console.WriteLine("4. Generate HTML Page");
            Console.WriteLine("5. View Template Library");
            Console.WriteLine("6. View Generation History");
            Console.WriteLine("0. Exit");
        }

        private string GetName()
        {
            Console.Write("Enter project or file name: ");
            return _cin.ReadToken();
        }

        private void Process(int choice)
        {
            switch (choice)
            {
                case 1:
                    _generator.GenerateCpp(GetName());
                    break;

                case 2:
                    _generator.GenerateCppProject(GetName());
                    break;

                case 3:
                    _generator.GeneratePython(GetName());
                    break;

                case 4:
                    _generator.GenerateHTML(GetName());
                    break;

                case 5:
                    _generator.DisplayTemplates();
                    break;

                case 6:
                    _generator.DisplayHistory();
                    break;

                case 0:
                    _running = false;
                    Console.WriteLine("\nNsonEngine shutting down.");
                    break;

                default:
                    Console.WriteLine("Unknown operation.");
                    break;
            }
        }
    }

    class Program
    {
        static void Main()
        {
            var engine = new NsonCore(new Cin(Console.In));
            engine.Run();
        }
    }
}
