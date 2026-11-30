// Observer — the C# mimic of ObserverEngine (Leg 1, C++),
// the last of the thirty tracker projects.
//
// Same architecture as ObserverEngine.cpp and ObserverEngine.H:
// an ObserverEngine with seven states — NO_SIGNAL,
// SIGNAL_ACTIVE, SIGNAL_DRIFT, SIGNAL_DROP, ANOMALY_DETECTED,
// LIKELY_COERCION, SEARCH_ZONE_EXPANSION — a loop that reads a
// line at a time, lowercases it, and dispatches it, a signal
// history, and a case slot. Only the language changed.
//
// Notes on fidelity:
// - The prompt is "\n> ", a blank line and then the angle
//   bracket, the way the C++ prints it.
// - Shutting down happens twice: once when the exit command
//   runs it, and once more when main runs it after the loop
//   ends. Both print the shutdown line and the state change
//   to NO_SIGNAL.
// - The simulate command injects one sample signal —
//   "SampleSignal" with confidence 0 — and then walks the
//   states in order: ACTIVE, DRIFT, DROP, ANOMALY_DETECTED,
//   SEARCH_ZONE_EXPANSION, back to NO_SIGNAL. LIKELY_COERCION
//   is a state the engine knows but never reaches here.
// - After the second shutdown, main prints "Press Enter to
//   exit..." with no newline and reads one character. On a
//   closed input that read returns at once.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ObserverApp
{
    // std::getline, one line at a time, plus a single
    // character read for the end of main.
    class Cin
    {
        private readonly TextReader _in;
        private int _peeked = -2; // -2 = nothing buffered

        public Cin(TextReader input)
        {
            _in = input;
        }

        public int ReadChar()
        {
            if (_peeked != -2)
            {
                int c = _peeked;
                _peeked = -2;
                return c;
            }
            return _in.Read();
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

    // The C++ default double format: 6 significant digits.
    static class Fmt
    {
        public static string G(double v)
        {
            if (double.IsNaN(v)) return "nan";
            if (double.IsPositiveInfinity(v)) return "inf";
            if (double.IsNegativeInfinity(v)) return "-inf";
            return v.ToString("G6", CultureInfo.InvariantCulture).Replace("E", "e");
        }
    }

    // ===============================
    // Engine States
    // ===============================
    enum ObserverState
    {
        NoSignal,
        SignalActive,
        SignalDrift,
        SignalDrop,
        AnomalyDetected,
        LikelyCoercion,
        SearchZoneExpansion,
    }

    static class StateNames
    {
        public static string Name(ObserverState state)
        {
            switch (state)
            {
                case ObserverState.NoSignal: return "NO_SIGNAL";
                case ObserverState.SignalActive: return "SIGNAL_ACTIVE";
                case ObserverState.SignalDrift: return "SIGNAL_DRIFT";
                case ObserverState.SignalDrop: return "SIGNAL_DROP";
                case ObserverState.AnomalyDetected: return "ANOMALY_DETECTED";
                case ObserverState.LikelyCoercion: return "LIKELY_COERCION";
                case ObserverState.SearchZoneExpansion: return "SEARCH_ZONE_EXPANSION";
            }
            return "UNKNOWN";
        }
    }

    // ===============================
    // Minimal placeholder classes
    // ===============================
    class Case
    {
        public string CaseID = "";
        public string AuthorizationType = "";
        public string TimeWindow = "";
    }

    class SignalEvent
    {
        public string SignalType = "";
        public double ConfidenceLevel;
    }

    // ===============================
    // Observer Engine Class
    // ===============================
    class ObserverEngine
    {
        private ObserverState _currentState;
        private bool _running;

        private Case? _currentCase;
        private List<SignalEvent> _signalHistory = new List<SignalEvent>();

        private Dictionary<string, Action> _commandMap = new Dictionary<string, Action>();

        private readonly Cin _cin;

        public ObserverEngine(Cin cin)
        {
            _cin = cin;
            _currentState = ObserverState.NoSignal;
            _running = false;
        }

        // ===============================
        // Lifecycle
        // ===============================
        public void Init()
        {
            Console.Write("Observer Engine Init\n");
        }

        public void Run()
        {
            _running = true;
            string input;

            Console.Write("Observer Engine is running. Type 'help' for commands.\n");

            while (_running)
            {
                Console.Write("\n> ");
                Console.Out.Flush();
                input = _cin.ReadLine();

                input = input.ToLowerInvariant();

                ExecuteCommand(input);
            }
        }

        public void Shutdown()
        {
            Console.Write("Shutting down Observer Engine...\n");
            _running = false;
            SetState(ObserverState.NoSignal);
        }

        // ===============================
        // State management
        // ===============================
        public void SetState(ObserverState newState)
        {
            _currentState = newState;
            Console.Write("[State Change] New state: " + StateNames.Name(_currentState) + "\n");
        }

        public ObserverState GetState()
        {
            return _currentState;
        }

        // ===============================
        // Command system
        // ===============================
        public void RegisterCommand(string name, Action action)
        {
            // For future expansion
        }

        public void ExecuteCommand(string input)
        {
            if (input.Length == 0)
                return;

            if (input == "help")
            {
                Console.Write("Commands:\n"
                    + " - help     : list commands\n"
                    + " - exit     : exit engine\n"
                    + " - state    : print current state\n"
                    + " - simulate : inject a sample signal\n");
            }
            else if (input == "exit")
            {
                Shutdown();
            }
            else if (input == "state")
            {
                Console.Write("Current state: " + StateNames.Name(_currentState) + "\n");
            }
            else if (input == "simulate")
            {
                Console.Write("[Simulation] Injecting a sample signal...\n");
                SignalEvent sample = new SignalEvent
                {
                    SignalType = "SampleSignal",
                    ConfidenceLevel = 0.0,
                };
                InjectSignal(sample);

                SetState(ObserverState.SignalActive);
                SetState(ObserverState.SignalDrift);
                SetState(ObserverState.SignalDrop);
                SetState(ObserverState.AnomalyDetected);
                SetState(ObserverState.SearchZoneExpansion);
                SetState(ObserverState.NoSignal);
            }
            else
            {
                Console.Write("Unknown command. Type 'help'.\n");
            }
        }

        // ===============================
        // Case management
        // ===============================
        public void LoadCase(Case? newCase)
        {
            _currentCase = newCase;
        }

        public Case? GetCurrentCase()
        {
            return _currentCase;
        }

        // ===============================
        // Signal handling
        // ===============================
        public void InjectSignal(SignalEvent signal)
        {
            _signalHistory.Add(signal);
            Console.Write("[Signal] Type: " + signal.SignalType
                + ", Confidence: " + Fmt.G(signal.ConfidenceLevel) + "\n");
        }
    }

    // ===============================
    // Main
    // ===============================
    class Program
    {
        static int Main()
        {
            Cin cin = new Cin(Console.In);
            ObserverEngine engine = new ObserverEngine(cin);
            engine.Init();
            engine.Run();
            engine.Shutdown();

            Console.Write("\nPress Enter to exit...");
            Console.Out.Flush();
            cin.ReadChar();
            return 0;
        }
    }
}
