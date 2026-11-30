// RealityBridge — the C# mimic of RealityBridge (Leg 1, C++).
//
// Bridges observations between a physical environment and a
// digital one: receives and verifies observations, translates
// positions, measures distances, validates reality, and reports.
// Same architecture as RealityBridge.cpp: Vector3, Observation,
// BridgeEvent, RealityState, ValidationResult, and
// TheRealityBridge, with the same straight-line demo in Main (no
// menu — the original runs once and waits for ENTER). Only the
// language changed.
//
// Note: every event and observation carries the current epoch
// timestamp, so two runs never print the same numbers — the side
// by side check normalizes timestamps before comparing. Numbers
// print with the C++ default 6-significant-digit format, which the
// port mirrors with "G6".

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace RealityBridgeApp
{
    struct Vector3
    {
        public double X;
        public double Y;
        public double Z;

        public Vector3(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }
    }

    class Observation
    {
        public string Id = "";
        public string Source = "";
        public string Description = "";
        public Vector3 Position;
        public double Confidence = 0.0;
        public long Timestamp = 0;
        public bool Verified = false;

        public Observation Clone()
        {
            return new Observation
            {
                Id = Id,
                Source = Source,
                Description = Description,
                Position = Position,
                Confidence = Confidence,
                Timestamp = Timestamp,
                Verified = Verified
            };
        }
    }

    class BridgeEvent
    {
        public string EventType = "";
        public string Description = "";
        public long Timestamp = 0;

        public BridgeEvent Clone()
        {
            return new BridgeEvent
            {
                EventType = EventType,
                Description = Description,
                Timestamp = Timestamp
            };
        }
    }

    class RealityState
    {
        public string EnvironmentName = "";
        public List<Observation> Observations = new List<Observation>();
        public List<BridgeEvent> Events = new List<BridgeEvent>();
        public ulong Revision = 0;

        public RealityState Clone()
        {
            var copy = new RealityState
            {
                EnvironmentName = EnvironmentName,
                Revision = Revision
            };
            foreach (Observation o in Observations)
                copy.Observations.Add(o.Clone());
            foreach (BridgeEvent e in Events)
                copy.Events.Add(e.Clone());
            return copy;
        }
    }

    class ValidationResult
    {
        public bool Valid = false;
        public List<string> Errors = new List<string>();
    }

    class TheRealityBridge
    {
        private RealityState _state = new RealityState();
        private readonly List<RealityState> _history = new List<RealityState>();

        public TheRealityBridge()
        {
            _state.EnvironmentName = "Reality Bridge Environment";

            RecordEvent(
                "SYSTEM_START",
                "TheRealityBridge initialized."
            );
        }

        public void SetEnvironment(string name)
        {
            if (name.Length == 0) return;

            _state.EnvironmentName = name;
            _state.Revision++;

            RecordEvent(
                "ENVIRONMENT_CHANGED",
                "Environment changed to: " + name
            );
        }

        public bool ReceiveObservation(Observation observation)
        {
            if (!IsValidObservation(observation))
            {
                RecordEvent(
                    "OBSERVATION_REJECTED",
                    "Invalid observation received."
                );

                return false;
            }

            if (FindObservation(observation.Id) != null)
            {
                RecordEvent(
                    "DUPLICATE_REJECTED",
                    "Duplicate observation: " + observation.Id
                );

                return false;
            }

            Observation incoming = observation.Clone();

            if (incoming.Timestamp <= 0)
            {
                incoming.Timestamp = GetCurrentTimestamp();
            }

            _state.Observations.Add(incoming);
            _state.Revision++;

            RecordEvent(
                "OBSERVATION_RECEIVED",
                "Observation received: " + incoming.Id
            );

            return true;
        }

        public bool VerifyObservation(string id)
        {
            Observation? observation = FindObservation(id);

            if (observation == null) return false;

            observation.Verified = true;
            _state.Revision++;

            RecordEvent(
                "OBSERVATION_VERIFIED",
                "Observation verified: " + id
            );

            return true;
        }

        public bool RemoveObservation(string id)
        {
            int originalSize = _state.Observations.Count;

            _state.Observations.RemoveAll(o => o.Id == id);

            if (_state.Observations.Count == originalSize)
            {
                return false;
            }

            _state.Revision++;

            RecordEvent(
                "OBSERVATION_REMOVED",
                "Observation removed: " + id
            );

            return true;
        }

        public Observation? FindObservation(string id)
        {
            foreach (Observation observation in _state.Observations)
            {
                if (observation.Id == id)
                {
                    return observation;
                }
            }

            return null;
        }

        public Vector3 TranslatePosition(Vector3 position, Vector3 offset)
        {
            return new Vector3(
                position.X + offset.X,
                position.Y + offset.Y,
                position.Z + offset.Z
            );
        }

        public double CalculateDistance(Vector3 a, Vector3 b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            double dz = a.Z - b.Z;

            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public ValidationResult ValidateReality()
        {
            var result = new ValidationResult();
            result.Valid = true;

            var identifiers = new Dictionary<string, bool>();

            foreach (Observation observation in _state.Observations)
            {
                if (observation.Id.Length == 0)
                {
                    result.Errors.Add("Empty observation ID.");
                }

                if (identifiers.TryGetValue(observation.Id, out bool seen) && seen)
                {
                    result.Errors.Add("Duplicate ID: " + observation.Id);
                }

                identifiers[observation.Id] = true;

                if (observation.Confidence < 0.0 ||
                    observation.Confidence > 1.0 ||
                    !double.IsFinite(observation.Confidence))
                {
                    result.Errors.Add("Invalid confidence: " + observation.Id);
                }

                if (!double.IsFinite(observation.Position.X) ||
                    !double.IsFinite(observation.Position.Y) ||
                    !double.IsFinite(observation.Position.Z))
                {
                    result.Errors.Add("Invalid coordinates: " + observation.Id);
                }

                if (observation.Source.Length == 0)
                {
                    result.Errors.Add("Missing source: " + observation.Id);
                }
            }

            result.Valid = result.Errors.Count == 0;

            return result;
        }

        public void RecordEvent(string eventType, string description)
        {
            var evt = new BridgeEvent();

            evt.EventType = eventType;
            evt.Description = description;
            evt.Timestamp = GetCurrentTimestamp();

            _state.Events.Add(evt);
        }

        public void GenerateSnapshot()
        {
            _history.Add(_state.Clone());

            RecordEvent(
                "SNAPSHOT_CREATED",
                "Reality state snapshot created."
            );
        }

        public RealityState GetState()
        {
            return _state;
        }

        public int ObservationCount()
        {
            return _state.Observations.Count;
        }

        public int VerifiedCount()
        {
            return _state.Observations.Count(o => o.Verified);
        }

        public void DisplayObservations()
        {
            Console.WriteLine("\n========== OBSERVATIONS ==========");

            if (_state.Observations.Count == 0)
            {
                Console.WriteLine("No observations recorded.");
                return;
            }

            foreach (Observation observation in _state.Observations)
            {
                Console.WriteLine("\nID: " + observation.Id);
                Console.WriteLine("Source: " + observation.Source);
                Console.WriteLine("Description: " + observation.Description);
                Console.WriteLine("Position: "
                    + Format(observation.Position.X) + ", "
                    + Format(observation.Position.Y) + ", "
                    + Format(observation.Position.Z));
                Console.WriteLine("Confidence: "
                    + Format(observation.Confidence * 100.0) + "%");
                Console.WriteLine("Verified: "
                    + (observation.Verified ? "YES" : "NO"));
                Console.WriteLine("Timestamp: " + observation.Timestamp);
            }
        }

        public void DisplayEvents()
        {
            Console.WriteLine("\n========== EVENT HISTORY ==========");

            foreach (BridgeEvent evt in _state.Events)
            {
                Console.WriteLine("\n[" + evt.EventType + "] " + evt.Description);
                Console.WriteLine("Timestamp: " + evt.Timestamp);
            }
        }

        public void DisplayReport()
        {
            ValidationResult validation = ValidateReality();

            Console.WriteLine("\n====================================");
            Console.WriteLine("         THE REALITY BRIDGE");
            Console.WriteLine("====================================");

            Console.WriteLine("Environment: " + _state.EnvironmentName);
            Console.WriteLine("Observations: " + ObservationCount());
            Console.WriteLine("Verified: " + VerifiedCount());
            Console.WriteLine("Unverified: " + (ObservationCount() - VerifiedCount()));
            Console.WriteLine("Revision: " + _state.Revision);
            Console.WriteLine("Validation: " + (validation.Valid ? "PASSED" : "FAILED"));

            foreach (string error in validation.Errors)
            {
                Console.WriteLine("ERROR: " + error);
            }

            Console.WriteLine("====================================");
        }

        private static long GetCurrentTimestamp()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        private static bool IsValidObservation(Observation observation)
        {
            return
                observation.Id.Length != 0 &&
                observation.Source.Length != 0 &&
                double.IsFinite(observation.Confidence) &&
                observation.Confidence >= 0.0 &&
                observation.Confidence <= 1.0 &&
                double.IsFinite(observation.Position.X) &&
                double.IsFinite(observation.Position.Y) &&
                double.IsFinite(observation.Position.Z);
        }

        // The C++ default number format: 6 significant digits.
        private static string Format(double value) =>
            value.ToString("G6", CultureInfo.InvariantCulture);
    }

    class Program
    {
        static void Main()
        {
            Console.WriteLine("\n************************************");
            Console.WriteLine("         THE REALITY BRIDGE");
            Console.WriteLine("************************************");

            var bridge = new TheRealityBridge();

            bridge.SetEnvironment(
                "Earth Digital Observation Environment"
            );

            var first = new Observation();

            first.Id = "REALITY-001";
            first.Source = "Sensor Input";
            first.Description = "Initial spatial observation";

            first.Position = new Vector3(100.0, 200.0, 50.0);
            first.Confidence = 0.95;

            bridge.ReceiveObservation(first);

            var second = new Observation();

            second.Id = "REALITY-002";
            second.Source = "Manual Input";
            second.Description = "Secondary environmental observation";

            second.Position = new Vector3(150.0, 250.0, 75.0);
            second.Confidence = 0.85;

            bridge.ReceiveObservation(second);

            bridge.VerifyObservation("REALITY-001");

            var offset = new Vector3(10.0, 10.0, 10.0);

            Vector3 translated =
                bridge.TranslatePosition(first.Position, offset);

            Console.WriteLine("\nTranslated Position:");

            Console.WriteLine("X: " + translated.X.ToString("G6", CultureInfo.InvariantCulture));
            Console.WriteLine("Y: " + translated.Y.ToString("G6", CultureInfo.InvariantCulture));
            Console.WriteLine("Z: " + translated.Z.ToString("G6", CultureInfo.InvariantCulture));

            double distance = bridge.CalculateDistance(
                first.Position,
                second.Position
            );

            Console.WriteLine("\nDistance Between Observations: "
                + distance.ToString("G6", CultureInfo.InvariantCulture));

            ValidationResult validation =
                bridge.ValidateReality();

            Console.WriteLine("\nReality Validation: "
                + (validation.Valid ? "PASSED" : "FAILED"));

            bridge.GenerateSnapshot();

            bridge.DisplayObservations();
            bridge.DisplayEvents();
            bridge.DisplayReport();

            Console.WriteLine("\nTheRealityBridge execution complete.");

            Console.Write("\nPress ENTER to exit.");

            Console.Read();
        }
    }
}
