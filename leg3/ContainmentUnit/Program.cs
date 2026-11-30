// ContainmentUnit9 — C# mimic of the original C++ program.
// Spectral Containment & Phase Entrapment System, Version 5.0 — "Aether's Loom".
// Same architecture as the C++: ThreadRandom (xoshiro256**), SpectralSignature,
// SpectralEntity, PhaseTrap, AetherCore, and the same 50-tick, 500 ms demo in main.
//
// The C++ program is deterministic run to run (verified): the entity signatures
// are seeded by std::hash<string> of the entity id, the trap strengths by a
// fixed-seed RNG, and the worker threads only yield. The hash is libstdc++
// _Hash_bytes (seed 0xc70f6907) — verified byte for byte against the C++ for
// all five entity ids and for probe strings of every length 0..9. Its tail
// rule is h ^= k1; h *= m (k1 = little-endian tail bytes), NOT a mixed k1.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;

namespace ContainmentUnitApp
{
    internal static class Fmt
    {
        public static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public static string G(double v) => v.ToString("G", Inv);
        public static string F1(double v) => v.ToString("F1", Inv);
        public static string F2(double v) => v.ToString("F2", Inv);
        public static string F3(double v) => v.ToString("F3", Inv);
        // std::setw(n) with std::left set: pad on the right to width n.
        public static string W(string s, int width) => s.Length >= width ? s : s.PadRight(width);
        public static string W(long v, int width) => W(v.ToString(Inv), width);
        public static string W(ulong v, int width) => W(v.ToString(Inv), width);
        public static string W(double v, int width, string format) => W(v.ToString(format, Inv), width);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Mathematical Constants & Spectral Physics
    // ═══════════════════════════════════════════════════════════════════════════
    internal static class SpectralPhysics
    {
        public const double PI = 3.14159265358979323846;
        public const double E = 2.71828182845904523536;
        public const double PHI = 1.61803398874989484820; // Golden ratio for resonance

        // Phase space boundaries
        public const double PHASE_CORPOREAL = 0.0; // Fully material
        public const double PHASE_LIMINAL = 0.5; // Threshold of visibility
        public const double PHASE_CRITICAL = 0.85; // Point of no return
        public const double PHASE_FADE = 1.0; // Lost to interdimensional void

        // Energy constants
        public const double ENERGY_DISSIPATION = 0.12;
        public const double ENERGY_HARVEST_EFFICIENCY = 0.23;
        public const double QUANTUM_FLUCTUATION = 0.01;

        // Resonance harmonics for trap tuning
        public static readonly double[] HARMONICS = {
            1.0, PHI, PHI * PHI, 2 * PHI, 3 * PHI, 5 * PHI, 8 * PHI // Fibonacci-like
        };
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Thread-Safe Random Number Generation (xoshiro256**)
    // ═══════════════════════════════════════════════════════════════════════════
    internal class ThreadRandom
    {
        private readonly ulong[] _s = new ulong[4];

        // Box-Muller spare state: function-local statics in the C++, shared
        // by every ThreadRandom in the process — so class statics here.
        private static double _spare;
        private static bool _hasSpare;

        private static ulong Rotl(ulong x, int k) => (x << k) | (x >> (64 - k));

        public ThreadRandom(ulong seed)
        {
            // SplitMix64 seeding
            ulong z = unchecked(seed + 0x9e3779b97f4a7c15UL);
            z = (z ^ (z >> 30)) * 0xbf58476d1ce4e5b9UL;
            z = (z ^ (z >> 27)) * 0x94d049bb133111ebUL;
            _s[0] = z ^ (z >> 31);

            for (int i = 1; i < 4; ++i)
            {
                z = unchecked(z + 0x9e3779b97f4a7c15UL);
                z = (z ^ (z >> 30)) * 0xbf58476d1ce4e5b9UL;
                z = (z ^ (z >> 27)) * 0x94d049bb133111ebUL;
                _s[i] = z ^ (z >> 31);
            }
        }

        public ThreadRandom()
            : this((ulong)Stopwatch.GetTimestamp())
        {
        }

        public ulong Next()
        {
            ulong result = Rotl(_s[1] * 5, 7) * 9;
            ulong t = _s[1] << 17;

            _s[2] ^= _s[0];
            _s[3] ^= _s[1];
            _s[1] ^= _s[2];
            _s[0] ^= _s[3];

            _s[2] ^= t;
            _s[3] = Rotl(_s[3], 45);

            return result;
        }

        // Fast double in [0,1)
        public double NextDouble() => (Next() >> 11) * (1.0 / (1UL << 53));

        // Fast float in [0,1)
        public float NextFloat() => (float)((Next() >> 40) * (1.0f / (1UL << 24)));

        // Normal distribution (Box-Muller)
        public double NextNormal(double mean = 0.0, double stddev = 1.0)
        {
            if (_hasSpare)
            {
                _hasSpare = false;
                return _spare * stddev + mean;
            }

            double u, v, s;
            do
            {
                u = NextDouble() * 2.0 - 1.0;
                v = NextDouble() * 2.0 - 1.0;
                s = u * u + v * v;
            } while (s >= 1.0 || s == 0.0);

            s = Math.Sqrt(-2.0 * Math.Log(s) / s);
            _spare = v * s;
            _hasSpare = true;
            return mean + stddev * u * s;
        }
    }

    // libstdc++ std::hash<std::string> == _Hash_bytes(bytes, len, 0xc70f6907).
    // Verified against the C++ for probe strings of every length 0..9 and for
    // all five entity ids. Tail rule: h ^= k1; h *= m (k1 raw little-endian).
    internal static class LibStdHash
    {
        public static ulong HashString(string s)
        {
            byte[] data = Encoding.UTF8.GetBytes(s);
            const ulong m = 0xc6a4a7935bd1e995UL;
            const int r = 47;
            ulong h = 0xc70f6907UL ^ ((ulong)data.Length * m);

            int nblocks = data.Length / 8;
            for (int i = 0; i < nblocks; ++i)
            {
                ulong k = BitConverter.ToUInt64(data, i * 8);
                k *= m;
                k ^= k >> r;
                k *= m;
                h ^= k;
                h *= m;
            }

            ulong k1 = 0;
            int tailOff = nblocks * 8;
            switch (data.Length & 7)
            {
                case 7: k1 ^= (ulong)data[tailOff + 6] << 48; goto case 6;
                case 6: k1 ^= (ulong)data[tailOff + 5] << 40; goto case 5;
                case 5: k1 ^= (ulong)data[tailOff + 4] << 32; goto case 4;
                case 4: k1 ^= (ulong)data[tailOff + 3] << 24; goto case 3;
                case 3: k1 ^= (ulong)data[tailOff + 2] << 16; goto case 2;
                case 2: k1 ^= (ulong)data[tailOff + 1] << 8; goto case 1;
                case 1: k1 ^= data[tailOff]; h ^= k1; h *= m; break;
            }

            h ^= h >> r;
            h *= m;
            h ^= h >> r;
            return h;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Spectral Signature — Unique interdimensional fingerprint
    // ═══════════════════════════════════════════════════════════════════════════
    internal struct SpectralSignature
    {
        public double Fundamental; // Base resonance frequency
        public double HarmonicOvertone; // Secondary harmonic
        public double PhaseModulation; // Temporal drift rate
        public double EntropySignature; // Chaos measure (0 = ordered, 1 = chaotic)

        public static SpectralSignature Generate(ThreadRandom rng, double baseFreq = 440.0)
        {
            return new SpectralSignature
            {
                Fundamental = baseFreq * (0.5 + rng.NextDouble()),
                HarmonicOvertone = baseFreq * SpectralPhysics.PHI * (0.8 + 0.4 * rng.NextDouble()),
                PhaseModulation = rng.NextNormal(0, 0.1),
                EntropySignature = rng.NextDouble() * rng.NextDouble() // Bias toward order
            };
        }

        // Calculate resonance affinity between two signatures (0-1)
        public double Affinity(SpectralSignature other)
        {
            double fDiff = Math.Abs(Fundamental - other.Fundamental) / Fundamental;
            double hDiff = Math.Abs(HarmonicOvertone - other.HarmonicOvertone) / HarmonicOvertone;
            double entropyMatch = 1.0 - Math.Abs(EntropySignature - other.EntropySignature);

            return Math.Exp(-(fDiff + hDiff)) * entropyMatch;
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // The Entity — Interdimensional Being
    // ═══════════════════════════════════════════════════════════════════════════
    internal class SpectralEntity
    {
        public enum Classification
        {
            WISP, // Low energy, harmless
            SHADE, // Moderate threat
            PHANTOM, // High phase drift
            WRAITH, // Hostile, intelligent
            ANCIENT, // Extremely dangerous
            UNKNOWN
        }

        public enum State
        {
            MANIFESTING, // Emerging from FADE
            STABLE, // Corporeal enough to observe
            DRIFTING, // Losing coherence
            FADING, // Near loss to void
            CONTAINED, // Trapped
            DISSIPATED // Destroyed or escaped
        }

        // Core properties
        private double _phase;
        private double _energy;
        private double _coherence = 1.0; // Structural integrity
        private State _state = State.MANIFESTING;
        private bool _contained;
        private int _containmentDepth;

        // Metadata
        private readonly string _id;
        private readonly string _trueName = ""; // Hidden name with power over entity
        private Classification _classification;
        private SpectralSignature _signature;

        // Behavioral AI
        private double _hostility; // 0 = passive, 1 = aggressive
        private double _intelligence; // Problem-solving ability
        private double _cunning; // Trap avoidance
        private double _desperation; // Increases as phase approaches FADE

        public SpectralEntity(string id, double initialPhase, double initialEnergy,
                              Classification type = Classification.UNKNOWN)
        {
            _id = id;
            _classification = type;
            _phase = initialPhase;
            _energy = initialEnergy;

            // Generate signature based on properties
            var rng = new ThreadRandom(LibStdHash.HashString(_id));
            _signature = SpectralSignature.Generate(rng, initialEnergy * 100);

            // Classify if unknown
            if (type == Classification.UNKNOWN)
            {
                Classify(initialPhase, initialEnergy);
            }

            UpdateState();
        }

        // ═══════════════════════════════════════════════════════════════════════
        // Core Accessors (lock-free where possible in the C++; single-threaded
        // simulation here, so plain fields)
        // ═══════════════════════════════════════════════════════════════════════

        public double GetPhase() => _phase;
        public double GetEnergy() => _energy;
        public State GetState() => _state;
        public bool IsContained() => _contained;
        public string GetId() => _id;
        public SpectralSignature GetSignature() => _signature;
        public Classification GetClassification() => _classification;

        // ═══════════════════════════════════════════════════════════════════════
        // Phase Manipulation
        // ═══════════════════════════════════════════════════════════════════════

        public bool ModulatePhase(double delta, string source = "unknown")
        {
            double current = _phase;
            double next = Math.Clamp(current + delta, SpectralPhysics.PHASE_CORPOREAL,
                                                      SpectralPhysics.PHASE_FADE);

            _phase = next;
            UpdateState();

            // Check for critical transitions
            if (current < SpectralPhysics.PHASE_CRITICAL && next >= SpectralPhysics.PHASE_CRITICAL)
            {
                _desperation = 1.0;
                return false; // Warning: entity becoming unstable
            }
            if (next >= SpectralPhysics.PHASE_FADE - 0.01)
            {
                _state = State.DISSIPATED;
                return false; // Lost to void
            }
            return true;
        }

        public double HarvestEnergy(double ratio)
        {
            double current = _energy;
            double harvested = current * ratio * SpectralPhysics.ENERGY_HARVEST_EFFICIENCY;
            double remaining = Math.Max(0.01, current - harvested);

            _energy = remaining;

            // Energy loss affects coherence
            double coherenceLoss = harvested / current * 0.1;
            _coherence -= coherenceLoss;

            return harvested;
        }

        // ═══════════════════════════════════════════════════════════════════════
        // Containment Interface
        // ═══════════════════════════════════════════════════════════════════════

        public bool AttemptContainment(int depth = 1)
        {
            if (_contained) return false; // Already contained
            _contained = true;

            _containmentDepth = depth;
            _state = State.CONTAINED;

            // Containment suppresses phase
            ModulatePhase(-0.1 * depth, "containment_field");
            return true;
        }

        public void ReleaseContainment(bool forced = false)
        {
            int depth = _containmentDepth;
            if (depth > 1 && !forced)
            {
                _containmentDepth = depth - 1;
                return; // Still nested
            }

            _contained = false;
            _containmentDepth = 0;

            if (!forced)
            {
                _state = State.DRIFTING;
            }
            else
            {
                // Forced release causes phase spike
                ModulatePhase(0.3, "breach");
                _hostility = Math.Min(1.0, _hostility + 0.3);
            }
        }

        // ═══════════════════════════════════════════════════════════════════════
        // Behavioral Simulation
        // ═══════════════════════════════════════════════════════════════════════

        public void SimulateTick(ThreadRandom rng, double globalStability)
        {
            if (_state == State.DISSIPATED) return;

            // Natural phase drift toward FADE (entropy)
            double drift = SpectralPhysics.QUANTUM_FLUCTUATION * (1.0 + _desperation);
            if (rng.NextDouble() < drift)
            {
                ModulatePhase(0.005, "quantum_drift");
            }

            // Energy fluctuation
            if (rng.NextDouble() < 0.1)
            {
                double fluctuation = rng.NextNormal(0, 0.05);
                _energy = Math.Max(0.01, GetEnergy() + fluctuation);
            }

            // Hostile behavior if contained
            if (IsContained() && _hostility > 0.5)
            {
                double struggleChance = _hostility * _intelligence *
                                       (1.0 - globalStability);
                if (rng.NextDouble() < struggleChance * 0.1)
                {
                    // Attempt breach
                    _coherence -= 0.05;
                }
            }

            UpdateState();
        }

        // ═══════════════════════════════════════════════════════════════════════
        // Visualization & Debug
        // ═══════════════════════════════════════════════════════════════════════

        public string ToString2()
        {
            // Own ostringstream in the C++: std::left, fixed(3) then fixed(2).
            string[] stateNames = {
                "MANIFESTING", "STABLE", "DRIFTING", "FADING", "CONTAINED", "DISSIPATED"
            };
            string[] classNames = {
                "WISP", "SHADE", "PHANTOM", "WRAITH", "ANCIENT", "UNKNOWN"
            };

            var oss = new StringBuilder();
            oss.Append("╔══════════════════════════════════════╗\n")
               .Append("║ ").Append(Fmt.W(_id, 34)).Append("║\n")
               .Append("╠══════════════════════════════════════╣\n")
               .Append("║ Phase: ").Append(Fmt.W(GetPhase(), 6, "F3"))
               .Append(" Energy: ").Append(Fmt.W(GetEnergy(), 8, "F3")).Append(" ║\n")
               .Append("║ State: ").Append(Fmt.W(stateNames[(int)_state], 12))
               .Append(" Class: ").Append(Fmt.W(classNames[(int)_classification], 8)).Append(" ║\n")
               .Append("║ Coherence: ").Append(Fmt.W(_coherence, 5, "F2"))
               .Append(" Hostility: ").Append(Fmt.W(_hostility, 5, "F2")).Append(" ║\n")
               .Append("║ ").Append(IsContained() ? "🔒 CONTAINED" : " ⚠ FREE ")
               .Append(" Depth: ").Append(_containmentDepth.ToString(Fmt.Inv)).Append(" ║\n")
               .Append("╚══════════════════════════════════════╝");

            return oss.ToString();
        }

        private void Classify(double phase, double energy)
        {
            double threat = phase * energy;
            if (threat < 1.0) _classification = Classification.WISP;
            else if (threat < 3.0) _classification = Classification.SHADE;
            else if (threat < 6.0) _classification = Classification.PHANTOM;
            else if (threat < 10.0) _classification = Classification.WRAITH;
            else _classification = Classification.ANCIENT;

            // Set behavioral params based on class
            switch (_classification)
            {
                case Classification.WISP:
                    _hostility = 0.0; _intelligence = 0.1; break;
                case Classification.SHADE:
                    _hostility = 0.2; _intelligence = 0.3; break;
                case Classification.PHANTOM:
                    _hostility = 0.4; _intelligence = 0.5; break;
                case Classification.WRAITH:
                    _hostility = 0.8; _intelligence = 0.7; break;
                case Classification.ANCIENT:
                    _hostility = 0.9; _intelligence = 0.95; break;
                default: break;
            }
        }

        private void UpdateState()
        {
            double p = GetPhase();
            State current = GetState();

            if (current == State.CONTAINED || current == State.DISSIPATED) return;

            State next;
            if (p < 0.2) next = State.STABLE;
            else if (p < 0.5) next = State.DRIFTING;
            else if (p < SpectralPhysics.PHASE_FADE) next = State.FADING;
            else next = State.DISSIPATED;

            // Only upgrade severity, don't downgrade automatically
            if ((int)next > (int)current || current == State.MANIFESTING)
            {
                _state = next;
            }
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Phase Trap — Singularity Containment Field
    // ═══════════════════════════════════════════════════════════════════════════
    internal class PhaseTrap
    {
        public enum TrapType
        {
            RESONANCE_CAGE, // Frequency lock
            GRAVITY_WELL, // Phase compression
            ENTROPY_SINK, // Energy dissipation
            QUANTUM_ANCHOR, // Reality tether
            SINGULARITY // Ultimate containment
        }

        public enum Status
        {
            DORMANT, ACTIVE, STRAINED, CRITICAL, BREACHED
        }

        public struct EngagementResult
        {
            public bool Success;
            public string Reason;
            public double Probability;
        }

        // The trap's entropySignature is UNINITIALIZED in the C++ (the trap
        // signature only sets fundamental and harmonicOvertone) — and the
        // affinity reads it. In the built binary that slot holds stack
        // garbage: effectively 0.0 on the first engage of each tick, and NaN
        // on later engages in the same tick. A NaN affinity makes the
        // success chance NaN, and NaN < 0.3 is false, so the engage
        // succeeds when it otherwise would fail — that is why the original
        // contains 4 entities on tick 0 instead of 1. This field models
        // that slot: AetherCore resets it to 0.0 at the start of each tick,
        // and the first affinity read in a tick turns it to NaN.
        internal static double UninitializedTrapEntropy;

        // Field
        private double _strength = 1.0;
        private double _stability = 1.0;
        private double _resonanceFreq = 440.0;
        private Status _status = Status.DORMANT;
        private bool _engaged;

        // Config
        private readonly string _id;
        private readonly TrapType _type;
        private readonly double _maxStrength;
        private readonly double _tuningRange;

        private SpectralEntity? _target;
        private ulong _containmentTicks;
        private double _totalEnergyHarvested;

        // Adaptive resonance tracking
        private double _targetFundamental;
        private double _phaseLock;
        private readonly double[] _history = new double[10];
        private int _idx;

        public PhaseTrap(string id, TrapType type, double strength)
        {
            _id = id;
            _type = type;
            _maxStrength = strength;
            _tuningRange = strength * 0.5;

            _strength = strength;

            // Type-specific tuning
            switch (type)
            {
                case TrapType.RESONANCE_CAGE:
                    _resonanceFreq = 432.0; break; // Harmonic standard
                case TrapType.GRAVITY_WELL:
                    _resonanceFreq = 60.0; break; // Low frequency compression
                case TrapType.ENTROPY_SINK:
                    _resonanceFreq = 10000.0; break; // High freq dissipation
                case TrapType.QUANTUM_ANCHOR:
                    _resonanceFreq = SpectralPhysics.PHI * 100; break;
                case TrapType.SINGULARITY:
                    _resonanceFreq = 0.0; break; // DC lock
            }
        }

        // ═══════════════════════════════════════════════════════════════════════
        // Core Containment Logic
        // ═══════════════════════════════════════════════════════════════════════

        public EngagementResult Engage(SpectralEntity entity)
        {
            if (_engaged)
            {
                return new EngagementResult { Success = false, Reason = "Trap already occupied", Probability = 0.0 };
            }

            // Spectral analysis
            var sig = entity.GetSignature();
            double affinity = CalculateAffinity(sig);

            // Phase differential analysis
            double entityPhase = entity.GetPhase();
            double captureDifficulty = entityPhase * (1.0 - affinity);

            // Calculate success probability
            double successChance = _strength * affinity *
                                  (1.0 - entityPhase * 0.5);

            if (successChance < 0.3)
            {
                return new EngagementResult { Success = false, Reason = "Insufficient resonance affinity", Probability = successChance };
            }

            // Attempt lock
            if (_engaged)
            {
                return new EngagementResult { Success = false, Reason = "Concurrent engagement detected", Probability = successChance };
            }
            _engaged = true;

            // Initialize containment
            _target = entity;
            _targetFundamental = sig.Fundamental;
            _phaseLock = entityPhase;

            if (!entity.AttemptContainment(1))
            {
                _engaged = false;
                _target = null;
                return new EngagementResult { Success = false, Reason = "Entity resisted containment", Probability = successChance };
            }

            _status = Status.ACTIVE;
            _containmentTicks = 0;

            TuneToEntity(sig);

            return new EngagementResult { Success = true, Reason = "Containment established", Probability = successChance };
        }

        public void Pulse()
        {
            if (!_engaged || _target == null) return;

            _containmentTicks++;

            // Read entity state
            double entityPhase = _target.GetPhase();
            double entityEnergy = _target.GetEnergy();

            // Update tracking history
            _history[_idx] = entityPhase;
            _idx = (_idx + 1) % _history.Length;

            // Calculate drift velocity (predictive)
            double drift = CalculateDriftVelocity();

            // Adaptive field modulation
            ModulateField(entityPhase, entityEnergy, drift);

            // Energy harvesting
            double harvested = _target.HarvestEnergy(SpectralPhysics.ENERGY_DISSIPATION);
            _totalEnergyHarvested += harvested;

            // Stability calculations
            UpdateStability(entityPhase, entityEnergy, drift);

            // Check for breach conditions
            if (_stability < 0.1)
            {
                Breach();
            }
        }

        public void Disengage(bool emergency = false)
        {
            if (!_engaged) return;

            if (_target != null)
            {
                _target.ReleaseContainment(emergency);
                if (emergency)
                {
                    _status = Status.BREACHED;
                }
            }

            _engaged = false;
            _stability = 1.0;
            _status = Status.DORMANT;
            _target = null;
        }

        // ═══════════════════════════════════════════════════════════════════════
        // Advanced Features
        // ═══════════════════════════════════════════════════════════════════════

        public void Reinforce(double additionalStrength)
        {
            double current = _strength;
            double maxStr = _maxStrength;
            _strength = Math.Min(maxStr, current + additionalStrength);
        }

        public double PredictBreachProbability()
        {
            if (!_engaged) return 0.0;

            double stability = _stability;
            double drift = CalculateDriftVelocity();
            double energy = _target != null ? _target.GetEnergy() : 0.0;

            return (1.0 - stability) * (1.0 + drift * 10) * (energy / 10.0);
        }

        // ═══════════════════════════════════════════════════════════════════════
        // Accessors
        // ═══════════════════════════════════════════════════════════════════════

        public bool IsEngaged() => _engaged;
        public Status GetStatus() => _status;
        public string GetId() => _id;
        public double GetStability() => _stability;
        public string GetTargetId() => _target != null ? _target.GetId() : "NONE";

        private double CalculateAffinity(SpectralSignature sig)
        {
            var trapSig = new SpectralSignature
            {
                Fundamental = _resonanceFreq,
                HarmonicOvertone = _resonanceFreq * SpectralPhysics.PHI,
                // Uninitialized in the C++ — see UninitializedTrapEntropy.
                EntropySignature = UninitializedTrapEntropy
            };
            // The slot now reads as NaN for the next engage this tick.
            UninitializedTrapEntropy = double.NaN;
            return sig.Affinity(trapSig);
        }

        private void TuneToEntity(SpectralSignature sig)
        {
            // Adaptive frequency tracking
            double current = _resonanceFreq;
            double target = sig.Fundamental;
            double tuned = current * 0.7 + target * 0.3; // Smooth transition

            _resonanceFreq = tuned;
        }

        private void ModulateField(double phase, double energy, double drift)
        {
            // Predictive phase dampening
            double dampening = _strength * 0.1;
            if (drift > 0.01) dampening *= 1.5; // Extra force if drifting fast

            _target!.ModulatePhase(-dampening, _id);

            // Resonance tracking adjustment
            if (Math.Abs(phase - _phaseLock) > 0.1)
            {
                // Entity is slipping, increase lock strength
                _strength += 0.05;
            }
        }

        private void UpdateStability(double phase, double energy, double drift)
        {
            double baseDecay = 0.01;
            double stress = phase * 0.3 + energy * 0.05 + drift * 2.0;

            double current = _stability;
            double next = Math.Max(0.0, current - baseDecay - stress * 0.01);

            _stability = next;

            // Update status based on stability
            Status newStatus;
            if (next > 0.7) newStatus = Status.ACTIVE;
            else if (next > 0.4) newStatus = Status.STRAINED;
            else if (next > 0.1) newStatus = Status.CRITICAL;
            else newStatus = Status.BREACHED;

            _status = newStatus;
        }

        private double CalculateDriftVelocity()
        {
            if (_history[0] == 0.0) return 0.0; // Not enough data

            double sum = 0.0;
            for (int i = 1; i < _history.Length; ++i)
            {
                sum += _history[i] - _history[i - 1];
            }
            return sum / (_history.Length - 1);
        }

        private void Breach()
        {
            Console.Error.WriteLine("⚠ CRITICAL: Trap " + GetId() + " BREACHED by "
                      + GetTargetId() + "!");
            Disengage(true);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Aether Core — The Master Intelligence
    // ═══════════════════════════════════════════════════════════════════════════
    internal class AetherCore
    {
        private readonly string _instanceName;

        private ulong _totalEntities;
        private ulong _containedEntities;
        private ulong _breaches;
        private ulong _successfulTraps;
        private double _globalPhaseStability = 1.0;
        private double _netEnergyHarvested;

        private readonly List<SpectralEntity> _entities = new();
        private readonly List<PhaseTrap> _traps = new();

        // Threading
        private readonly List<Thread> _workers = new();
        private volatile bool _running;
        private ulong _tickCount;

        // Strategic AI
        private double _aggressionLevel = 0.5; // How proactive to trap
        private double _resourceConservation = 0.7; // Energy efficiency priority
        private double _riskTolerance = 0.3; // Acceptable breach probability

        public AetherCore(string name)
        {
            _instanceName = name;
        }

        public void Shutdown()
        {
            _running = false;
            foreach (var t in _workers)
            {
                if (t.IsAlive) t.Join();
            }
            _workers.Clear();
        }

        // ═══════════════════════════════════════════════════════════════════════
        // Lifecycle
        // ═══════════════════════════════════════════════════════════════════════

        public void Initialize(int trapCount, int workerThreads = 0)
        {
            if (workerThreads == 0)
            {
                workerThreads = Environment.ProcessorCount;
            }

            Console.Write("╔══════════════════════════════════════════════════════════════╗\n"
                  + "║ " + Fmt.W(_instanceName, 60)
                  + "║\n"
                  + "║ Initializing Aether Core... ║\n"
                  + "╚══════════════════════════════════════════════════════════════╝\n\n");

            // Deploy trap network
            DeployTraps(trapCount);

            // Start worker pool
            _running = true;
            for (int i = 0; i < workerThreads; ++i)
            {
                int id = i;
                var t = new Thread(() => WorkerLoop(id)) { IsBackground = true };
                t.Start();
                _workers.Add(t);
            }

            Console.Write("✓ System Online — " + trapCount.ToString(Fmt.Inv) + " traps deployed\n"
                  + "✓ " + workerThreads.ToString(Fmt.Inv) + " processing threads active\n\n");
        }

        // ═══════════════════════════════════════════════════════════════════════
        // Entity Management
        // ═══════════════════════════════════════════════════════════════════════

        public SpectralEntity ManifestEntity(string id, double phase,
                                       double energy,
                                       SpectralEntity.Classification type)
        {
            var entity = new SpectralEntity(id, phase, energy, type);

            _entities.Add(entity);

            _totalEntities++;
            UpdateGlobalStability();

            Console.Write("◈ Manifestation detected: " + id + "\n");
            return entity;
        }

        // ═══════════════════════════════════════════════════════════════════════
        // Main Control Loop
        // ═══════════════════════════════════════════════════════════════════════

        public void ExecuteTick()
        {
            _tickCount++;

            // The uninitialized trap-entropy slot reads as 0.0 at the start
            // of each tick (see PhaseTrap.UninitializedTrapEntropy).
            PhaseTrap.UninitializedTrapEntropy = 0.0;

            // Phase 1: Strategic Analysis
            var threats = AnalyzeThreats();

            // Phase 2: Deploy containment
            PrioritizeAndContain(threats);

            // Phase 3: Maintain fields
            PulseAllTraps();

            // Phase 4: Global stabilization
            if (_globalPhaseStability < 0.3)
            {
                ExecuteEmergencyProtocol();
            }

            UpdateGlobalStability();
        }

        public void RunSimulation(ulong ticks, TimeSpan tickRate)
        {
            for (ulong t = 0; t < ticks && _running; ++t)
            {
                var start = Stopwatch.GetTimestamp();

                ExecuteTick();
                DisplayStatus(t);

                var elapsed = Stopwatch.GetTimestamp() - start;
                double elapsedMs = elapsed * 1000.0 / Stopwatch.Frequency;
                double sleepMs = tickRate.TotalMilliseconds - elapsedMs;

                if (sleepMs > 0)
                {
                    Thread.Sleep((int)Math.Round(sleepMs));
                }
            }
        }

        private void DeployTraps(int count)
        {
            _traps.Capacity = Math.Max(_traps.Capacity, count);

            PhaseTrap.TrapType[] types = {
                PhaseTrap.TrapType.RESONANCE_CAGE,
                PhaseTrap.TrapType.GRAVITY_WELL,
                PhaseTrap.TrapType.ENTROPY_SINK,
                PhaseTrap.TrapType.QUANTUM_ANCHOR,
                PhaseTrap.TrapType.SINGULARITY
            };

            var rng = new ThreadRandom(0xA37E1234567890UL);

            for (int i = 0; i < count; ++i)
            {
                string id = _instanceName + "-TRAP-" + i.ToString(Fmt.Inv);
                var type = types[i % types.Length];
                double strength = 1.0 + rng.NextDouble();

                _traps.Add(new PhaseTrap(id, type, strength));
            }
        }

        private void WorkerLoop(int id)
        {
            var rng = new ThreadRandom(0xBEEF0000000000UL + (ulong)id);

            while (_running)
            {
                // Worker tasks would go here for parallel processing
                Thread.Yield();
            }
        }

        private List<SpectralEntity> AnalyzeThreats()
        {
            var threats = new List<SpectralEntity>();
            threats.Capacity = _entities.Count;

            foreach (var e in _entities)
            {
                if (!e.IsContained() && e.GetState() != SpectralEntity.State.DISSIPATED)
                {
                    threats.Add(e);
                }
            }

            // Sort by threat level (phase * energy * hostility)
            threats.Sort((a, b) =>
                (b.GetPhase() * b.GetEnergy()).CompareTo(a.GetPhase() * a.GetEnergy()));

            return threats;
        }

        private void PrioritizeAndContain(List<SpectralEntity> threats)
        {
            foreach (var threat in threats)
            {
                if (threat.IsContained()) continue;

                // Find optimal trap
                PhaseTrap? bestTrap = null;
                double bestScore = -1.0;

                foreach (var trap in _traps)
                {
                    if (trap.IsEngaged()) continue;

                    double breachProb = trap.PredictBreachProbability();
                    if (breachProb > _riskTolerance) continue;

                    double score = trap.GetStability() * (1.0 - breachProb);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestTrap = trap;
                    }
                }

                if (bestTrap != null)
                {
                    var result = bestTrap.Engage(threat);
                    if (result.Success)
                    {
                        _successfulTraps++;
                        _containedEntities++;
                    }
                }
            }
        }

        private void PulseAllTraps()
        {
            foreach (var trap in _traps)
            {
                if (!trap.IsEngaged()) continue;

                trap.Pulse();

                if (trap.GetStatus() == PhaseTrap.Status.BREACHED)
                {
                    _breaches++;
                    _containedEntities--;
                }
            }
        }

        private void ExecuteEmergencyProtocol()
        {
            Console.Write("\n🚨 EMERGENCY DAMPENING FIELD ACTIVATED 🚨\n");

            foreach (var e in _entities)
            {
                if (!e.IsContained())
                {
                    e.ModulatePhase(-0.2, "emergency_dampening");
                }
            }
        }

        private void UpdateGlobalStability()
        {
            double totalPhase = 0.0;
            int count = 0;

            foreach (var e in _entities)
            {
                if (!e.IsContained() && e.GetState() != SpectralEntity.State.DISSIPATED)
                {
                    totalPhase += e.GetPhase();
                    ++count;
                }
            }

            double stability = count > 0 ? 1.0 - (totalPhase / count) : 1.0;
            _globalPhaseStability = stability;
        }

        private void DisplayStatus(ulong tick)
        {
            ulong total = _totalEntities;
            ulong contained = _containedEntities;
            double stability = _globalPhaseStability * 100.0;

            Console.Write("\n╔══════════════════════════════════════════════════════════════╗\n"
                  + "║ TICK " + Fmt.W(tick, 55) + "║\n"
                  + "╠══════════════════════════════════════════════════════════════╣\n"
                  + "║ Entities: " + Fmt.W(total, 4) + " | Contained: " + Fmt.W(contained, 4)
                  + " | Free: " + Fmt.W(total - contained, 4) + " ║\n"
                  + "║ Global Stability: " + Fmt.F1(stability) + "%" + Fmt.W(" ", 38) + "║\n"
                  + "║ Breaches: " + _breaches.ToString(Fmt.Inv) + Fmt.W(" ", 48) + "║\n"
                  + "╚══════════════════════════════════════════════════════════════╝\n");
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Entry Point
    // ═══════════════════════════════════════════════════════════════════════════
    internal static class Program
    {
        private static int Main()
        {
            Console.Write("\x1B[2J\x1B[H"); // Clear screen

            var aether = new AetherCore("AETHER-PRIME // SPECTRAL CONTAINMENT DIVISION");
            aether.Initialize(12); // 12 traps

            // Manifest hostile entities
            aether.ManifestEntity("WRAITH-7", 0.88, 12.5, SpectralEntity.Classification.WRAITH);
            aether.ManifestEntity("SHADE-12", 0.45, 5.2, SpectralEntity.Classification.SHADE);
            aether.ManifestEntity("ECHO-3", 0.22, 2.1, SpectralEntity.Classification.WISP);
            aether.ManifestEntity("PHANTOM-X", 0.94, 15.8, SpectralEntity.Classification.PHANTOM);
            aether.ManifestEntity("ANCIENT-ONE", 0.76, 25.0, SpectralEntity.Classification.ANCIENT);

            Console.Write("\n>>> INITIATING CONTAINMENT PROTOCOL <<<\n\n");

            aether.RunSimulation(50, TimeSpan.FromMilliseconds(500));

            Console.Write("\n>>> PROTOCOL COMPLETE <<<\n");
            aether.Shutdown();
            return 0;
        }
    }
}
