// PlatinumDome — the C# mimic of PlatinumDomeAI (Leg 1, C++).
//
// Same architecture as PlatinumDomeAI.cpp: a Config, a time
// engine, an Event and a Sensor, a SensorNetwork, a ThreatLevel
// with an AIEngine that classifies readings, a ProtectiveDome,
// an AlertSystem, an EventLogger that can export its log to a
// file, and a PlatinumCore that wires them together behind a
// menu. Only the language changed.
//
// Notes on fidelity:
// - The sensor readings are random in the original — seeded
//   from the operating system, a fresh draw every run — so
//   they are random here too. Two runs never match each other
//   in either language, and the classification follows the
//   reading: under 50 is NONE, under 65 LOW, under 80
//   MODERATE, under 95 HIGH, the rest CRITICAL. A reading of
//   MODERATE or worse is logged, and HIGH or worse also raises
//   an alert while alerts are on.
// - Every number prints the way the C++ prints it. The
//   readings print with two decimals, the way the C++ does
//   after fixed(2) is set, and everything else is a plain
//   integer or word.
// - Timestamps come from the local clock, "yyyy-MM-dd
//   HH:mm:ss", and appear in the event history, the alert, and
//   the exported log file.
// - The exported log, PlatinumDomeAI_Log.txt, is written in
//   the directory the program runs from, with one line per
//   event, the way the C++ writes it.
// - Every number is read the way C++ operator>> reads an int,
//   and the rest of the line is thrown away after a good read,
//   the way the C++ ignores to the end of the line — so a
//   description typed on the same line as the 9 is thrown away
//   with it, and the manual event reads the next line.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace PlatinumDomeApp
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

    // The C++ fixed(2) format, for the sensor readings.
    static class Fmt
    {
        public static string F2(double v)
        {
            return v.ToString("F2", CultureInfo.InvariantCulture);
        }
    }

    // ---------------- CONFIGURATION ----------------

    class Config
    {
        public string SystemName = "PlatinumDomeAI";
        public string Version = "1.0";
        public string Directive =
            "Protect, monitor, detect, report, and preserve human safety.";
        public bool SystemActive = true;
        public bool AlertsEnabled = true;
        public bool SimulationMode = true;
    }

    // ---------------- TIME ENGINE ----------------

    static class TimeEngine
    {
        public static string GetTime()
        {
            return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }
    }

    // ---------------- EVENT SYSTEM ----------------

    struct Event
    {
        public int Id;
        public string Category;
        public string Description;
        public int Severity;
        public string Timestamp;
        public bool Resolved;
    }

    // ---------------- SENSOR SYSTEM ----------------

    struct Sensor
    {
        public int Id;
        public string Name;
        public string Location;
        public bool Operational;
        public double Reading;
    }

    class SensorNetwork
    {
        private List<Sensor> _sensors = new List<Sensor>();

        public void AddSensor(int id, string name, string location)
        {
            _sensors.Add(new Sensor
            {
                Id = id,
                Name = name,
                Location = location,
                Operational = true,
                Reading = 0.0,
            });

            Console.Write("[SENSOR] Added: " + name + "\n");
        }

        public void DisplaySensors()
        {
            Console.Write("\n--- SENSOR NETWORK ---\n");

            foreach (Sensor sensor in _sensors)
            {
                Console.Write("ID: " + sensor.Id
                    + " | " + sensor.Name
                    + " | Location: " + sensor.Location
                    + " | Status: "
                    + (sensor.Operational ? "ONLINE" : "OFFLINE")
                    + "\n");
            }
        }

        public void SimulateReadings()
        {
            // Random in both languages: a fresh draw from the
            // operating system every run, uniform 0 to 100.
            for (int i = 0; i < _sensors.Count; i++)
            {
                if (_sensors[i].Operational)
                {
                    Sensor s = _sensors[i];
                    s.Reading = Random.Shared.NextDouble() * 100.0;
                    _sensors[i] = s;
                }
            }
        }

        public IReadOnlyList<Sensor> GetSensors()
        {
            return _sensors;
        }
    }

    // ---------------- THREAT CLASSIFICATION ----------------

    enum ThreatLevel
    {
        None,
        Low,
        Moderate,
        High,
        Critical,
    }

    static class ThreatNames
    {
        public static string Name(ThreatLevel level)
        {
            switch (level)
            {
                case ThreatLevel.None: return "NONE";
                case ThreatLevel.Low: return "LOW";
                case ThreatLevel.Moderate: return "MODERATE";
                case ThreatLevel.High: return "HIGH";
                case ThreatLevel.Critical: return "CRITICAL";
            }

            return "UNKNOWN";
        }
    }

    // ---------------- AI ANALYSIS ENGINE ----------------

    class AIEngine
    {
        public ThreatLevel Analyze(double reading)
        {
            if (reading < 50.0)
                return ThreatLevel.None;

            if (reading < 65.0)
                return ThreatLevel.Low;

            if (reading < 80.0)
                return ThreatLevel.Moderate;

            if (reading < 95.0)
                return ThreatLevel.High;

            return ThreatLevel.Critical;
        }

        public string Recommendation(ThreatLevel level)
        {
            switch (level)
            {
                case ThreatLevel.None:
                    return "Continue normal monitoring.";

                case ThreatLevel.Low:
                    return "Record anomaly and continue monitoring.";

                case ThreatLevel.Moderate:
                    return "Request additional sensor verification.";

                case ThreatLevel.High:
                    return "Notify authorized human operator.";

                case ThreatLevel.Critical:
                    return "Issue emergency notification and request human assessment.";
            }

            return "Manual review required.";
        }
    }

    // ---------------- PROTECTIVE DOME ----------------

    class ProtectiveDome
    {
        private bool _perimeterActive = true;
        private int _protectionLayers = 5;

        public void DisplayStatus()
        {
            Console.Write("\n--- PLATINUM DOME STATUS ---\n");

            Console.Write("Perimeter: "
                + (_perimeterActive ? "ACTIVE" : "INACTIVE")
                + "\n");

            Console.Write("Protection Layers: "
                + _protectionLayers + "\n");

            Console.Write("Mode: MONITORING / SIMULATION\n");
        }

        public void SetPerimeter(bool state)
        {
            _perimeterActive = state;

            Console.Write("[DOME] Perimeter monitoring "
                + (state ? "enabled" : "disabled")
                + "\n");
        }

        public void SetLayers(int layers)
        {
            _protectionLayers = Math.Max(1, Math.Min(10, layers));

            Console.Write("[DOME] Protection layers set to "
                + _protectionLayers + "\n");
        }

        public int GetLayers()
        {
            return _protectionLayers;
        }

        public bool IsActive()
        {
            return _perimeterActive;
        }
    }

    // ---------------- ALERT SYSTEM ----------------

    class AlertSystem
    {
        public void SendAlert(Event ev)
        {
            Console.Write("\n!!! PLATINUM DOME ALERT !!!\n");

            Console.Write("Event: " + ev.Description + "\n");
            Console.Write("Severity: " + ev.Severity + "\n");
            Console.Write("Time: " + ev.Timestamp + "\n");

            Console.Write("Action: Human review requested.\n");
        }
    }

    // ---------------- EVENT LOGGER ----------------

    class EventLogger
    {
        private List<Event> _events = new List<Event>();
        private int _nextID = 1;

        public void Log(string category, string description, int severity)
        {
            Event ev = new Event
            {
                Id = _nextID++,
                Category = category,
                Description = description,
                Severity = severity,
                Timestamp = TimeEngine.GetTime(),
                Resolved = false,
            };

            _events.Add(ev);

            Console.Write("[LOG] " + description + "\n");
        }

        public void DisplayEvents()
        {
            Console.Write("\n--- EVENT HISTORY ---\n");

            if (_events.Count == 0)
            {
                Console.Write("No events recorded.\n");
                return;
            }

            foreach (Event ev in _events)
            {
                Console.Write("#" + ev.Id
                    + " | " + ev.Timestamp
                    + " | " + ev.Category
                    + " | Severity: " + ev.Severity
                    + " | " + ev.Description
                    + "\n");
            }
        }

        public void ExportEvents()
        {
            try
            {
                using (StreamWriter file = new StreamWriter("PlatinumDomeAI_Log.txt"))
                {
                    foreach (Event ev in _events)
                    {
                        file.Write(ev.Id + " | "
                            + ev.Timestamp + " | "
                            + ev.Category + " | "
                            + ev.Severity + " | "
                            + ev.Description + "\n");
                    }
                }
            }
            catch (Exception)
            {
                Console.Write("[ERROR] Unable to create log file.\n");
                return;
            }

            Console.Write("[EXPORT] Log saved successfully.\n");
        }
    }

    // ---------------- CENTRAL ORCHESTRATOR ----------------

    class PlatinumCore
    {
        private Config _config = new Config();
        private SensorNetwork _sensors = new SensorNetwork();
        private AIEngine _ai = new AIEngine();
        private ProtectiveDome _dome = new ProtectiveDome();
        private AlertSystem _alerts = new AlertSystem();
        private EventLogger _logger = new EventLogger();
        private readonly Cin _cin;

        public PlatinumCore(Cin cin)
        {
            _cin = cin;
        }

        public void Initialize()
        {
            Console.Write("\n====================================\n");
            Console.Write("       PLATINUMDOMEAI v1.0\n");
            Console.Write("====================================\n");

            Console.Write("Initializing protective systems...\n");

            _sensors.AddSensor(1, "Environmental Monitor", "Zone A");
            _sensors.AddSensor(2, "Infrastructure Monitor", "Zone B");
            _sensors.AddSensor(3, "Network Monitor", "Zone C");
            _sensors.AddSensor(4, "Perimeter Monitor", "Zone D");

            _logger.Log(
                "SYSTEM",
                "PlatinumDomeAI initialized.",
                0
            );

            Console.Write("\nSYSTEM READY.\n");
        }

        public void Dashboard()
        {
            Console.Write("\n====================================\n");
            Console.Write("        PLATINUM DOME CONTROL\n");
            Console.Write("====================================\n");

            Console.Write("System: " + _config.SystemName + "\n");
            Console.Write("Version: " + _config.Version + "\n");
            Console.Write("Status: "
                + (_config.SystemActive ? "ONLINE" : "OFFLINE")
                + "\n");

            Console.Write("Directive: " + _config.Directive + "\n");

            _dome.DisplayStatus();
            _sensors.DisplaySensors();
        }

        public void RunAnalysis()
        {
            if (!_config.SystemActive)
            {
                Console.Write("[ERROR] System is offline.\n");
                return;
            }

            Console.Write("\n[AI] Beginning sensor analysis...\n");

            _sensors.SimulateReadings();

            foreach (Sensor sensor in _sensors.GetSensors())
            {
                ThreatLevel level = _ai.Analyze(sensor.Reading);

                Console.Write("\nSensor: " + sensor.Name + "\n");

                Console.Write("Reading: "
                    + Fmt.F2(sensor.Reading) + "\n");

                Console.Write("Classification: "
                    + ThreatNames.Name(level) + "\n");

                Console.Write("Recommendation: "
                    + _ai.Recommendation(level) + "\n");

                int severity = (int)level;

                if (severity >= 2)
                {
                    string description =
                        sensor.Name + " reported an anomaly.";

                    _logger.Log(
                        "DETECTION",
                        description,
                        severity
                    );

                    if (severity >= 3 && _config.AlertsEnabled)
                    {
                        Event ev = new Event
                        {
                            Id = 0,
                            Category = "ALERT",
                            Description = description,
                            Severity = severity,
                            Timestamp = TimeEngine.GetTime(),
                            Resolved = false,
                        };

                        _alerts.SendAlert(ev);
                    }
                }
            }

            Console.Write("\n[AI] Analysis complete.\n");
        }

        public void ManualEvent()
        {
            Console.Write("Enter event description: ");

            string description = _cin.ReadLine();

            if (description.Length == 0)
            {
                Console.Write("Empty event rejected.\n");
                return;
            }

            _logger.Log(
                "MANUAL",
                description,
                1
            );
        }

        public void Menu()
        {
            int choice = -1;

            while (choice != 0)
            {
                Console.Write("\n========== MAIN MENU ==========\n");
                Console.Write("1. Dashboard\n");
                Console.Write("2. Run AI Analysis\n");
                Console.Write("3. Sensor Network\n");
                Console.Write("4. Dome Status\n");
                Console.Write("5. Enable Perimeter Monitoring\n");
                Console.Write("6. Disable Perimeter Monitoring\n");
                Console.Write("7. Set Protection Layers\n");
                Console.Write("8. Event History\n");
                Console.Write("9. Record Manual Event\n");
                Console.Write("10. Export Event Logs\n");
                Console.Write("11. Toggle Alerts\n");
                Console.Write("0. Exit\n");
                Console.Write("Select: ");
                Console.Out.Flush();

                if (!_cin.ReadInt(out choice))
                {
                    _cin.ClearInput();
                    Console.Write("Invalid input.\n");
                    continue;
                }

                _cin.IgnoreToEol();

                switch (choice)
                {
                    case 1:
                        Dashboard();
                        break;

                    case 2:
                        RunAnalysis();
                        break;

                    case 3:
                        _sensors.DisplaySensors();
                        break;

                    case 4:
                        _dome.DisplayStatus();
                        break;

                    case 5:
                        _dome.SetPerimeter(true);
                        break;

                    case 6:
                        _dome.SetPerimeter(false);
                        break;

                    case 7:
                    {
                        int layers;

                        Console.Write("Enter layers (1-10): ");

                        if (!_cin.ReadInt(out layers))
                        {
                            _cin.ClearInput();
                            Console.Write("Invalid input.\n");
                            break;
                        }

                        _cin.IgnoreToEol();

                        _dome.SetLayers(layers);
                        break;
                    }

                    case 8:
                        _logger.DisplayEvents();
                        break;

                    case 9:
                        ManualEvent();
                        break;

                    case 10:
                        _logger.ExportEvents();
                        break;

                    case 11:
                        _config.AlertsEnabled = !_config.AlertsEnabled;

                        Console.Write("Alerts: "
                            + (_config.AlertsEnabled ? "ENABLED" : "DISABLED")
                            + "\n");
                        break;

                    case 0:
                        Console.Write("Shutting down PlatinumDomeAI.\n");
                        _config.SystemActive = false;
                        break;

                    default:
                        Console.Write("Unknown command.\n");
                        break;
                }
            }
        }
    }

    class Program
    {
        static int Main()
        {
            Cin cin = new Cin(Console.In);
            PlatinumCore system = new PlatinumCore(cin);

            system.Initialize();

            system.Menu();

            return 0;
        }
    }
}
