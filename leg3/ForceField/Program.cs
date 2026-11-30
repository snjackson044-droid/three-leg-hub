// ForceField — the C# mimic of ForceFieldAI9 (Leg 1, C++), v2.0.
//
// Advanced N-Dimensional Force Field System. Same architecture as
// forcefield.cpp: VecN, Particle, ForceField, HyperSphericalField
// (4 falloff types), ReflectiveField, TensorField, CoupledField,
// VortexField, DragField, OscillatingField, FieldStack (with spatial
// hashing), and the Simulation engine. Only the language changed.
//
// Note: the C++ template is fixed at 5 dimensions in the demo, so the
// port carries the dimension as a constructor argument (VecN(5, ...)).
// The C++ prints positions fixed to 3 decimals and speeds and times
// fixed to 2, so the port formats those the same way (F3 / F2).

using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForceFieldApp
{
    // ============================================================
    // N-D VECTOR
    // ============================================================

    class VecN
    {
        public int N { get; }
        private readonly double[] _data;

        public VecN(int n)
        {
            N = n;
            _data = new double[n];
        }

        public VecN(int n, double val) : this(n)
        {
            for (int i = 0; i < n; ++i) _data[i] = val;
        }

        public VecN(int n, params double[] values) : this(n)
        {
            int i = 0;
            foreach (double v in values)
            {
                if (i < n) _data[i++] = v;
            }
        }

        public double this[int i]
        {
            get => _data[i];
            set => _data[i] = value;
        }

        public static VecN operator +(VecN a, VecN b)
        {
            var r = new VecN(a.N);
            for (int i = 0; i < a.N; ++i) r[i] = a[i] + b[i];
            return r;
        }

        public static VecN operator -(VecN a, VecN b)
        {
            var r = new VecN(a.N);
            for (int i = 0; i < a.N; ++i) r[i] = a[i] - b[i];
            return r;
        }

        public static VecN operator *(VecN a, double s)
        {
            var r = new VecN(a.N);
            for (int i = 0; i < a.N; ++i) r[i] = a[i] * s;
            return r;
        }

        public static VecN operator /(VecN a, double s)
        {
            var r = new VecN(a.N);
            double inv = 1.0 / s;
            for (int i = 0; i < a.N; ++i) r[i] = a[i] * inv;
            return r;
        }

        // Hadamard product
        public static VecN operator *(VecN a, VecN b)
        {
            var r = new VecN(a.N);
            for (int i = 0; i < a.N; ++i) r[i] = a[i] * b[i];
            return r;
        }

        public double Dot(VecN o)
        {
            double sum = 0.0;
            for (int i = 0; i < N; ++i)
                sum += _data[i] * o[i];
            return sum;
        }

        public double Magnitude() => Math.Sqrt(Dot(this));

        public double MagnitudeSquared() => Dot(this);

        public VecN Normalize()
        {
            double mag = Magnitude();
            if (mag < 1e-10) return new VecN(N);
            return this * (1.0 / mag);
        }

        public double Distance(VecN o) => (this - o).Magnitude();

        public VecN Lerp(VecN o, double t) => this * (1.0 - t) + o * t;

        public VecN Min(VecN o)
        {
            var r = new VecN(N);
            for (int i = 0; i < N; ++i) r[i] = Math.Min(_data[i], o[i]);
            return r;
        }

        public VecN Max(VecN o)
        {
            var r = new VecN(N);
            for (int i = 0; i < N; ++i) r[i] = Math.Max(_data[i], o[i]);
            return r;
        }

        public void Print()
        {
            Console.Write("(");
            for (int i = 0; i < N; ++i)
            {
                Console.Write(_data[i].ToString("F3", CultureInfo.InvariantCulture));
                if (i < N - 1) Console.Write(", ");
            }
            Console.Write(")");
        }

        // For spatial hashing
        public int Hash()
        {
            int h = 0;
            for (int i = 0; i < N; ++i)
            {
                h ^= _data[i].GetHashCode() + unchecked((int)0x9e3779b9) + (h << 6) + (h >> 2);
            }
            return h;
        }
    }

    // ============================================================
    // PARTICLE WITH EXTENDED PROPERTIES
    // ============================================================

    class Particle
    {
        public VecN Position;
        public VecN Velocity;
        public VecN Acceleration;
        public double Mass = 1.0;
        public double Charge = 0.0;
        public double Radius = 1.0;
        public double Restitution = 0.8;  // Bounciness
        public uint Id = 0;
        public bool Active = true;

        public Particle(int n)
        {
            Position = new VecN(n);
            Velocity = new VecN(n);
            Acceleration = new VecN(n);
        }

        public Particle(VecN position, VecN velocity, VecN acceleration,
            double mass, double charge, double radius, double restitution,
            uint id, bool active)
        {
            Position = position;
            Velocity = velocity;
            Acceleration = acceleration;
            Mass = mass;
            Charge = charge;
            Radius = radius;
            Restitution = restitution;
            Id = id;
            Active = active;
        }

        public double KineticEnergy() =>
            0.5 * Mass * Velocity.MagnitudeSquared();

        public double Momentum() => Mass * Velocity.Magnitude();

        public void Integrate(double dt)
        {
            Velocity += Acceleration * dt;
            Position += Velocity * dt;
            Acceleration = new VecN(Position.N);  // Reset acceleration
        }
    }

    // ============================================================
    // BASE FORCE FIELD (ENHANCED INTERFACE)
    // ============================================================

    abstract class ForceField
    {
        public abstract VecN ComputeForce(Particle p, double time = 0.0);
        public virtual double PotentialEnergy(Particle p, double time = 0.0) => 0.0;
        public virtual void Update(double dt) { }  // For time-varying fields
        public virtual bool Contains(VecN pos) => true;
        public virtual double AbsorbedEnergy() => 0.0;
        public virtual void Reset() { }
    }

    // ============================================================
    // 1. HYPERSPHERICAL FIELD (ENHANCED)
    // ============================================================

    class HyperSphericalField : ForceField
    {
        public enum FalloffType { Linear, Quadratic, Inverse, Gaussian }

        private readonly VecN _center;
        private readonly double _radius;
        private readonly double _strength;
        private readonly FalloffType _falloffType;
        private double _energyAbsorbed = 0.0;
        private readonly double _minDistance = 0.01;  // Prevent singularity

        public HyperSphericalField(VecN c, double r, double s, FalloffType ft = FalloffType.Linear)
        {
            _center = c;
            _radius = r;
            _strength = s;
            _falloffType = ft;
        }

        public override VecN ComputeForce(Particle p, double time = 0.0)
        {
            VecN dir = p.Position - _center;
            double dist = Math.Max(dir.Magnitude(), _minDistance);

            if (dist > _radius) return new VecN(dir.N);

            double factor;
            double normalizedDist = dist / _radius;

            switch (_falloffType)
            {
                case FalloffType.Linear:
                    factor = 1.0 - normalizedDist;
                    break;
                case FalloffType.Quadratic:
                    factor = (1.0 - normalizedDist) * (1.0 - normalizedDist);
                    break;
                case FalloffType.Inverse:
                    factor = 1.0 / (normalizedDist * normalizedDist) - 1.0;
                    break;
                case FalloffType.Gaussian:
                    factor = Math.Exp(-normalizedDist * normalizedDist * 5.0);
                    break;
                default:
                    factor = 0.0;
                    break;
            }

            double forceMag = _strength * factor;
            _energyAbsorbed += forceMag * 0.001;

            return dir.Normalize() * (-forceMag);  // Attractive by default
        }

        public override double PotentialEnergy(Particle p, double time = 0.0)
        {
            double dist = Math.Min(p.Position.Distance(_center), _radius);
            double normalizedDist = dist / _radius;

            switch (_falloffType)
            {
                case FalloffType.Linear:
                    return _strength * _radius * (1.0 - normalizedDist) * (1.0 - normalizedDist) / 2.0;
                case FalloffType.Quadratic:
                    return _strength * _radius * (1.0 - normalizedDist) * (1.0 - normalizedDist) * (1.0 - normalizedDist) / 3.0;
                default:
                    return 0.0;
            }
        }

        public override double AbsorbedEnergy() => _energyAbsorbed;
        public override void Reset() { _energyAbsorbed = 0.0; }
    }

    // ============================================================
    // 2. REFLECTIVE SHIELD (ENHANCED WITH DAMPING)
    // ============================================================

    class ReflectiveField : ForceField
    {
        private readonly VecN _center;
        private readonly double _radius;
        private readonly double _damping;  // Energy loss on reflection (0-1)
        private int _reflectionCount = 0;

        public ReflectiveField(VecN c, double r, double d = 1.0)
        {
            _center = c;
            _radius = r;
            _damping = Math.Clamp(d, 0.0, 1.0);
        }

        public override VecN ComputeForce(Particle p, double time = 0.0)
        {
            VecN dir = p.Position - _center;
            double dist = dir.Magnitude();

            if (dist >= _radius) return new VecN(dir.N);

            VecN normal = dir.Normalize();
            double velocityDot = p.Velocity.Dot(normal);

            if (velocityDot < 0)
            {
                // Reflect velocity with damping
                VecN reflection = normal * (2.0 * velocityDot);
                p.Velocity = (p.Velocity - reflection) * _damping;
                _reflectionCount++;
            }

            // Push out if inside (soft collision response)
            double penetration = _radius - dist;
            if (penetration > 0)
            {
                return normal * (penetration * 100.0);  // Strong repulsion
            }

            return new VecN(dir.N);
        }

        public int GetReflectionCount() => _reflectionCount;
        public override void Reset() { _reflectionCount = 0; }
    }

    // ============================================================
    // 3. ANISOTROPIC TENSOR FIELD (ENHANCED)
    // ============================================================

    class TensorField : ForceField
    {
        private double[][] _tensor;
        private readonly VecN _origin;

        public TensorField(VecN? origin = null)
        {
            int n = origin?.N ?? 5;
            _origin = origin ?? new VecN(n);
            _tensor = new double[n][];
            for (int i = 0; i < n; ++i)
            {
                _tensor[i] = new double[n];
                for (int j = 0; j < n; ++j)
                    _tensor[i][j] = (i == j) ? 1.0 : 0.0;
            }
        }

        public void SetCoefficient(int i, int j, double value)
        {
            if (i < _tensor.Length && j < _tensor.Length) _tensor[i][j] = value;
        }

        public void SetDiagonal(VecN diag)
        {
            for (int i = 0; i < _tensor.Length; ++i) _tensor[i][i] = diag[i];
        }

        public void Rotate2D(int axis1, int axis2, double angle)
        {
            if (axis1 >= _tensor.Length || axis2 >= _tensor.Length) return;
            double c = Math.Cos(angle), s = Math.Sin(angle);

            var newTensor = new double[_tensor.Length][];
            for (int i = 0; i < _tensor.Length; ++i)
            {
                newTensor[i] = (double[])_tensor[i].Clone();
                double a = _tensor[i][axis1], b = _tensor[i][axis2];
                newTensor[i][axis1] = a * c - b * s;
                newTensor[i][axis2] = a * s + b * c;
            }
            _tensor = newTensor;
        }

        public override VecN ComputeForce(Particle p, double time = 0.0)
        {
            VecN relativePos = p.Position - _origin;
            var result = new VecN(relativePos.N);

            for (int i = 0; i < relativePos.N; ++i)
            {
                for (int j = 0; j < relativePos.N; ++j)
                    result[i] += _tensor[i][j] * relativePos[j];
            }
            return result;
        }

        // Apply tensor to velocity (for viscosity effects)
        public VecN ApplyToVelocity(VecN vel)
        {
            var result = new VecN(vel.N);
            for (int i = 0; i < vel.N; ++i)
                for (int j = 0; j < vel.N; ++j)
                    result[i] += _tensor[i][j] * vel[j];
            return result;
        }
    }

    // ============================================================
    // 4. DIMENSIONAL COUPLING FIELD (ENHANCED)
    // ============================================================

    class CoupledField : ForceField
    {
        private readonly double _couplingStrength;
        private readonly List<(int, int)> _coupledPairs = new List<(int, int)>();
        private readonly double _restLength;
        private readonly int _n;

        public CoupledField(int n, double c, double rest = 0.0)
        {
            _n = n;
            _couplingStrength = c;
            _restLength = rest;
            // Default: chain coupling (0-1, 1-2, 2-3, etc.)
            for (int i = 0; i < n - 1; ++i)
            {
                _coupledPairs.Add((i, i + 1));
            }
        }

        public void AddCoupling(int i, int j)
        {
            if (i < _n && j < _n) _coupledPairs.Add((i, j));
        }

        public override VecN ComputeForce(Particle p, double time = 0.0)
        {
            var result = new VecN(_n);

            foreach (var pair in _coupledPairs)
            {
                int i = pair.Item1, j = pair.Item2;
                double diff = p.Position[j] - p.Position[i];
                double displacement = diff - _restLength;
                double force = _couplingStrength * displacement;

                result[i] += force;
                result[j] -= force;
            }

            return result;
        }
    }

    // ============================================================
    // 5. ROTATIONAL/VORTEX FIELD
    // ============================================================

    class VortexField : ForceField
    {
        private readonly VecN _center;
        private readonly double _strength;
        private readonly double _radius;
        private int _plane1, _plane2;  // Which 2D plane to rotate in

        public VortexField(VecN c, double s, double r, int p1 = 0, int p2 = 1)
        {
            _center = c;
            _strength = s;
            _radius = r;
            _plane1 = p1;
            _plane2 = p2;
            if (_plane1 >= c.N) _plane1 = 0;
            if (_plane2 >= c.N) _plane2 = 1;
        }

        public override VecN ComputeForce(Particle p, double time = 0.0)
        {
            VecN dir = p.Position - _center;
            double dist = dir.Magnitude();

            if (dist > _radius || dist < 0.001) return new VecN(dir.N);

            var result = new VecN(dir.N);
            double factor = _strength * (1.0 - dist / _radius) / dist;

            // Perpendicular force in the specified plane
            result[_plane1] = -dir[_plane2] * factor;
            result[_plane2] = dir[_plane1] * factor;

            return result;
        }
    }

    // ============================================================
    // 6. DRAG/FRICTION FIELD
    // ============================================================

    class DragField : ForceField
    {
        private readonly double _linearCoeff;      // Stokes drag
        private readonly double _quadraticCoeff;   // Turbulent drag

        public DragField(double linear = 0.1, double quadratic = 0.01)
        {
            _linearCoeff = linear;
            _quadraticCoeff = quadratic;
        }

        public override VecN ComputeForce(Particle p, double time = 0.0)
        {
            double speed = p.Velocity.Magnitude();
            double dragMag = _linearCoeff * speed + _quadraticCoeff * speed * speed;

            return p.Velocity.Normalize() * (-dragMag);
        }
    }

    // ============================================================
    // 7. TIME-VARYING FIELD (SINE MODULATION)
    // ============================================================

    class OscillatingField : ForceField
    {
        private readonly ForceField _baseField;
        private readonly double _frequency;
        private readonly double _phase;
        private readonly double _amplitudeMod;

        public OscillatingField(ForceField baseField, double freq,
            double ph = 0.0, double amp = 1.0)
        {
            _baseField = baseField;
            _frequency = freq;
            _phase = ph;
            _amplitudeMod = amp;
        }

        public override VecN ComputeForce(Particle p, double time = 0.0)
        {
            double modulation = _amplitudeMod * Math.Sin(_frequency * time + _phase);
            return _baseField.ComputeForce(p, time) * modulation;
        }

        public override void Update(double dt)
        {
            _baseField.Update(dt);
        }
    }

    // ============================================================
    // ENHANCED FIELD STACKING WITH SPATIAL HASHING
    // ============================================================

    class FieldStack
    {
        private readonly List<ForceField> _fields = new List<ForceField>();
        private bool _useParallel = false;

        // Spatial hashing for optimization
        private readonly double _cellSize = 10.0;
        private readonly Dictionary<int[], List<int>> _spatialGrid = new Dictionary<int[], List<int>>();

        public void AddField(ForceField field)
        {
            _fields.Add(field);
        }

        public void SetParallel(bool parallel) { _useParallel = parallel; }

        public void Clear() { _fields.Clear(); }

        public VecN ComputeTotalForce(Particle p, double time = 0.0)
        {
            var total = new VecN(p.Position.N);

            if (_useParallel && _fields.Count > 4)
            {
                // Parallel reduction (simplified - real impl would use OpenMP/TBB)
                var partials = new VecN[_fields.Count];
                for (int i = 0; i < _fields.Count; ++i)
                {
                    partials[i] = _fields[i].ComputeForce(p, time);
                }
                foreach (VecN f in partials) total += f;
            }
            else
            {
                foreach (ForceField f in _fields)
                {
                    total += f.ComputeForce(p, time);
                }
            }
            return total;
        }

        public double TotalPotentialEnergy(Particle p, double time = 0.0)
        {
            double total = 0.0;
            foreach (ForceField f in _fields)
            {
                total += f.PotentialEnergy(p, time);
            }
            return total;
        }

        public void UpdateAll(double dt)
        {
            foreach (ForceField f in _fields) f.Update(dt);
        }

        public void ResetAll()
        {
            foreach (ForceField f in _fields) f.Reset();
        }

        public int Count() => _fields.Count;
    }

    // ============================================================
    // SIMULATION ENGINE
    // ============================================================

    class Simulation
    {
        private readonly List<Particle> _particles = new List<Particle>();
        private readonly FieldStack _fields = new FieldStack();
        private double _time = 0.0;
        private readonly double _timeStep;

        public Simulation(double dt = 0.01)
        {
            _timeStep = dt;
        }

        public void AddParticle(Particle p)
        {
            _particles.Add(p);
        }

        public void AddField(ForceField f)
        {
            _fields.AddField(f);
        }

        public void Step()
        {
            _fields.UpdateAll(_timeStep);

            foreach (Particle p in _particles)
            {
                if (!p.Active) continue;

                VecN force = _fields.ComputeTotalForce(p, _time);
                p.Acceleration = force * (1.0 / p.Mass);
                p.Integrate(_timeStep);
            }

            _time += _timeStep;
        }

        public void Run(int steps, int logInterval = 10)
        {
            for (int i = 0; i < steps; ++i)
            {
                Step();

                if (i % logInterval == 0)
                {
                    Console.WriteLine("Step " + i + " (t="
                        + _time.ToString("F2", CultureInfo.InvariantCulture) + ")");
                    foreach (Particle p in _particles)
                    {
                        Console.Write("  Particle " + p.Id + ": ");
                        p.Position.Print();
                        Console.WriteLine(" v="
                            + p.Velocity.Magnitude().ToString("F2", CultureInfo.InvariantCulture));
                    }
                }
            }
        }

        public double GetTime() => _time;
        public int ParticleCount() => _particles.Count;
    }

    // ============================================================
    // DEMONSTRATION
    // ============================================================

    class Program
    {
        static void Main()
        {
            const int Dim = 5;

            Console.WriteLine("========================================");
            Console.WriteLine("N-DIMENSIONAL FORCE FIELD SYSTEM v2.0");
            Console.WriteLine("Dimensions: " + Dim);
            Console.WriteLine("========================================");
            Console.WriteLine();

            var sim = new Simulation(0.001);

            // Create particles
            var p1 = new Particle(new VecN(Dim, 5, 0, 0, 0, 0), new VecN(Dim, 0, 1, 0, 0, 0), new VecN(Dim), 1.0, 1.0, 0.5, 0.9, 1, true);
            var p2 = new Particle(new VecN(Dim, -5, 0, 0, 0, 0), new VecN(Dim, 0, -1, 0, 0, 0), new VecN(Dim), 1.0, -1.0, 0.5, 0.9, 2, true);
            var p3 = new Particle(new VecN(Dim, 0, 5, 0, 0, 0), new VecN(Dim, -1, 0, 0, 0, 0), new VecN(Dim), 2.0, 0.0, 0.8, 0.7, 3, true);

            sim.AddParticle(p1);
            sim.AddParticle(p2);
            sim.AddParticle(p3);

            // Create fields
            var gravity = new HyperSphericalField(
                new VecN(Dim, 0, 0, 0, 0, 0), 20.0, 100.0,
                HyperSphericalField.FalloffType.Inverse
            );

            var shield = new ReflectiveField(
                new VecN(Dim, 0, 0, 0, 0, 0), 15.0, 0.95
            );

            var drag = new DragField(0.5, 0.05);

            var vortex = new VortexField(
                new VecN(Dim, 0, 0, 0, 0, 0), 50.0, 20.0, 0, 1
            );

            var coupling = new CoupledField(Dim, 10.0, 0.0);

            sim.AddField(gravity);
            sim.AddField(shield);
            sim.AddField(drag);
            sim.AddField(vortex);
            sim.AddField(coupling);

            Console.WriteLine("Fields active: " + 5);
            Console.WriteLine("Particles: " + sim.ParticleCount());
            Console.WriteLine();

            Console.WriteLine("Running simulation...");
            sim.Run(1000, 100);

            Console.WriteLine();
            Console.WriteLine("Simulation complete. Final time: "
                + sim.GetTime().ToString("F2", CultureInfo.InvariantCulture));
        }
    }
}
