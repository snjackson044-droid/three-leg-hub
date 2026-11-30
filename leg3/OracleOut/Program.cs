// OracleOut — the C# mimic of Oracle Out, the Core Console
// Engine (Leg 1, C++).
//
// Same architecture as OracleOut_Eye.cpp.cpp: a banner, a help
// list, a status block, an oracle response, a clear-screen
// command, and a loop that reads one line at a time, lowercases
// it, and dispatches it. Only the language changed.
//
// Notes on fidelity:
// - Input is read a whole line at a time and lowercased, the way
//   the C++ does getline plus tolower. It is not trimmed: a
//   command with spaces around it is unknown, exactly as in the
//   original.
// - Clear runs the same external clear command the C++ runs
//   through system() — clear on Linux, cls on Windows — so
//   whatever the terminal does with it, both programs do the
//   same. When the terminal is not set, that command prints its
//   "TERM environment variable not set." to stderr and clears
//   nothing, in both.
// - On end of input the C++ keeps looping, printing its "> "
//   prompt again and again. The port does the same: a closed
//   input is read as an empty line and ignored.

using System;
using System.Diagnostics;

namespace OracleOutApp
{
    class Program
    {
        static void PrintBanner()
        {
            Console.Write("\n=============================\n");
            Console.Write("   ORACLE OUT :: CORE v1.1   \n");
            Console.Write("=============================\n");
            Console.Write("Type 'help' for commands.\n\n");
        }

        static void PrintHelp()
        {
            Console.Write("\nAvailable Commands:\n");
            Console.Write("  help    - Show this list\n");
            Console.Write("  status  - System status\n");
            Console.Write("  oracle  - Oracle response\n");
            Console.Write("  clear   - Clear screen\n");
            Console.Write("  exit    - Exit program\n\n");
        }

        static void PrintStatus()
        {
            Console.Write("\n[STATUS]\n");
            Console.Write("Core Engine : ONLINE\n");
            Console.Write("Mode        : STABLE\n");
            Console.Write("State       : LISTENING\n\n");
        }

        static void OracleResponse()
        {
            Console.Write("\n[ORACLE]\n");
            Console.Write("The signal is aligned.\n");
            Console.Write("Proceed without hesitation.\n\n");
        }

        static void ClearScreen()
        {
            // system("clear") / system("cls"): run the same
            // external command, with stdout and stderr inherited,
            // and ignore whether it worked.
            Console.Out.Flush();
            try
            {
                string file, args;
                if (OperatingSystem.IsWindows())
                {
                    file = "cmd";
                    args = "/c cls";
                }
                else
                {
                    file = "/bin/sh";
                    args = "-c clear";
                }
                var psi = new ProcessStartInfo(file, args)
                {
                    UseShellExecute = false,
                };
                using var p = Process.Start(psi);
                p?.WaitForExit();
            }
            catch (Exception)
            {
                // system() failing is ignored in the original too.
            }
        }

        static int Main()
        {
            string command;
            bool running = true;

            PrintBanner();

            while (running)
            {
                Console.Write("> ");
                Console.Out.Flush();
                // A closed input reads as an empty line, which the
                // loop ignores and prompts again — the way the
                // C++ loops on a failed getline.
                string? line = Console.ReadLine();
                command = (line ?? "").ToLowerInvariant();

                if (command == "help")
                {
                    PrintHelp();
                }
                else if (command == "status")
                {
                    PrintStatus();
                }
                else if (command == "oracle")
                {
                    OracleResponse();
                }
                else if (command == "clear")
                {
                    ClearScreen();
                }
                else if (command == "exit")
                {
                    Console.Write("\nShutting down Oracle Out...\n");
                    running = false;
                }
                else if (command.Length == 0)
                {
                    // ignore empty input
                }
                else
                {
                    Console.Write("Unknown command. Type 'help'.\n");
                }
            }

            Console.Write("System closed safely.\n");
            return 0;
        }
    }
}
