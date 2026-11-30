// AIDoors — the C# mimic of AIDoors9 (Leg 1, C++).
//
// AIDoors Hardened Core: work-stealing thread pool, cache-line
// optimized particles, lock-free PSO, and a real-time stigmergy
// field. Same architecture as DoorsAI9.cpp: Vector7D,
// WorkStealingQueue (Chase-Lev deque), ThreadPool, Particle,
// PSOEngine (Rastrigin fitness), AtomicStigmergyField, Door, and
// AIDoorsNexus, with the same CLI (create / destroy / list /
// bifurcate / quit). Only the language changed.
//
// Note: the C++ is threaded and random (swarm init and PSO steps use
// random draws, and each Door steps on its own thread), so the
// numbers in a session differ run to run — in both languages. What
// matches is the architecture, the commands, and the output shape.
// The hub runs it with empty stdin: banner, prompt, clean exit.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace AIDoorsApp
{
    // ============================================================
    // CACHE-LINE OPTIMIZATION
    // ============================================================

    static class CacheLine
    {
        public const int Size = 64;
    }

    // ============================================================
    // VECTOR7D
    // ============================================================

    class Vector7D
    {
        public double[] Data = new double[7];

        public Vector7D() { }

        public Vector7D(Vector7D other)
        {
            for (int i = 0; i < 7; ++i) Data[i] = other.Data[i];
        }

        public Vector7D Clone() => new Vector7D(this);
    }

    // ============================================================
    // WORK-STEALING QUEUE (Chase-Lev Deque)
    // ============================================================

    class WorkStealingQueue<T>
    {
        private readonly LinkedList<T> _deque = new LinkedList<T>();
        private readonly object _lock = new object();

        // Owner: push to bottom
        public void Push(T item)
        {
            lock (_lock) _deque.AddLast(item);
        }

        // Owner: pop from bottom
        public bool TryPop(out T item)
        {
            lock (_lock)
            {
                if (_deque.Count == 0)
                {
                    item = default!;
                    return false;
                }
                item = _deque.Last!.Value;
                _deque.RemoveLast();
                return true;
            }
        }

        // Thieves: steal from top
        public bool TrySteal(out T item)
        {
            lock (_lock)
            {
                if (_deque.Count == 0)
                {
                    item = default!;
                    return false;
                }
                item = _deque.First!.Value;
                _deque.RemoveFirst();
                return true;
            }
        }
    }

    // ============================================================
    // THREAD POOL WITH WORK-STEALING
    // ============================================================

    class ThreadPool : IDisposable
    {
        private readonly List<Thread> _workers = new List<Thread>();
        private readonly List<WorkStealingQueue<Action>> _localQueues = new List<WorkStealingQueue<Action>>();
        private readonly Queue<Action> _globalQueue = new Queue<Action>();
        private readonly object _globalLock = new object();
        private volatile bool _stop;
        private int _idleCount;

        [ThreadStatic]
        private static WorkStealingQueue<Action>? _localQueue;

        public ThreadPool(int numThreads = 0)
        {
            if (numThreads <= 0)
                numThreads = Environment.ProcessorCount;
            if (numThreads <= 0)
                numThreads = 1;

            for (int i = 0; i < numThreads; ++i)
                _localQueues.Add(new WorkStealingQueue<Action>());

            for (int i = 0; i < numThreads; ++i)
            {
                int index = i;
                var worker = new Thread(() =>
                {
                    _localQueue = _localQueues[index];

                    while (!_stop)
                    {
                        // Try local queue first
                        if (_localQueue.TryPop(out Action task))
                        {
                            task();
                            continue;
                        }

                        // Try stealing from others
                        bool stolen = false;
                        for (int j = 0; j < _localQueues.Count; ++j)
                        {
                            if (j == index) continue;
                            if (_localQueues[j].TrySteal(out task))
                            {
                                task();
                                stolen = true;
                                break;
                            }
                        }
                        if (stolen) continue;

                        // Try global queue
                        Action? next = null;
                        lock (_globalLock)
                        {
                            if (_globalQueue.Count > 0)
                            {
                                next = _globalQueue.Dequeue();
                            }
                            else
                            {
                                Interlocked.Increment(ref _idleCount);
                                Monitor.Wait(_globalLock, 100);
                                Interlocked.Decrement(ref _idleCount);
                                if (_stop) return;
                                if (_globalQueue.Count > 0)
                                    next = _globalQueue.Dequeue();
                            }
                        }
                        if (next != null) next();
                    }
                });
                worker.IsBackground = true;
                worker.Start();
                _workers.Add(worker);
            }
        }

        public void Enqueue(Action f)
        {
            if (_localQueue != null)
            {
                _localQueue.Push(f);
            }
            else
            {
                lock (_globalLock) _globalQueue.Enqueue(f);
            }
            lock (_globalLock) Monitor.Pulse(_globalLock);
        }

        public void ParallelFor(int begin, int end, Action<int> fn)
        {
            if (end <= begin) return;

            int counter = begin;
            int finished = 0;
            int numTasks = Math.Min(end - begin, _workers.Count);
            var done = new ManualResetEventSlim(false);

            for (int t = 0; t < numTasks; ++t)
            {
                Enqueue(() =>
                {
                    while (true)
                    {
                        int i = Interlocked.Increment(ref counter) - 1;
                        if (i >= end) break;
                        fn(i);
                    }
                    // Exactly one task completes the wait
                    if (Interlocked.Increment(ref finished) == numTasks)
                        done.Set();
                });
            }

            done.Wait();
        }

        public int WorkerCount() => _workers.Count;

        public void Dispose()
        {
            _stop = true;
            lock (_globalLock) Monitor.PulseAll(_globalLock);
            foreach (Thread w in _workers) w.Join();
        }
    }

    // ============================================================
    // LOCK-FREE PSO ENGINE
    // Cache-aligned particles, atomic global best
    // ============================================================

    class Particle
    {
        public Vector7D Position = new Vector7D();
        public Vector7D Velocity = new Vector7D();
        public Vector7D BestPosition = new Vector7D();
        public double BestFitness = 1e308;
    }

    class PSOEngine
    {
        private readonly List<Particle> _swarm = new List<Particle>();

        // Global best - guarded so the minimum and its position stay together
        private double _globalBestFitness = 1e308;
        private Vector7D _globalBestPosition = new Vector7D();
        private readonly object _bestLock = new object();

        private const double W = 0.729;
        private const double C1 = 1.49445;
        private const double C2 = 1.49445;

        private readonly ThreadPool _pool;

        public PSOEngine(int count, ThreadPool p)
        {
            _pool = p;
            var rng = new Random();
            for (int k = 0; k < count; ++k)
            {
                var particle = new Particle();
                for (int i = 0; i < 7; ++i)
                {
                    particle.Position.Data[i] = rng.NextDouble() * 2.0 - 1.0;
                    particle.Velocity.Data[i] = (rng.NextDouble() * 2.0 - 1.0) * 0.1;
                }
                particle.BestPosition = particle.Position.Clone();
                particle.BestFitness = Fitness(particle.Position);
                UpdateGlobalBest(particle.BestFitness, particle.BestPosition);
                _swarm.Add(particle);
            }
        }

        public static double Fitness(Vector7D v)
        {
            // Rastrigin-like function for testing convergence
            double sum = 0;
            for (int i = 0; i < 7; ++i)
            {
                sum += v.Data[i] * v.Data[i] - 10 * Math.Cos(2 * Math.PI * v.Data[i]);
            }
            return 10 * 7 + sum;
        }

        public void UpdateGlobalBest(double fitness, Vector7D pos)
        {
            // Mirrors the C++ exactly, including its quirk: the CAS sets
            // the fitness, then the check under the lock compares the new
            // fitness against itself, so it is never less — and the
            // position is never written. The original's best position
            // stays (0, 0, ...) forever; the status line always shows
            // [0.00, 0.00...]. Kept faithful so the mimic behaves like
            // the original; see the note in the report.
            double current = Volatile.Read(ref _globalBestFitness);
            while (fitness < current &&
                Interlocked.CompareExchange(ref _globalBestFitness, fitness, current) != current)
            {
                current = Volatile.Read(ref _globalBestFitness);
            }

            if (fitness < current)
            {
                lock (_bestLock)
                {
                    if (fitness < Volatile.Read(ref _globalBestFitness))
                    {
                        _globalBestPosition = pos.Clone();
                    }
                }
            }
        }

        public void Step()
        {
            _pool.ParallelFor(0, _swarm.Count, i =>
            {
                Particle p = _swarm[i];

                for (int d = 0; d < 7; ++d)
                {
                    double r1 = Random.Shared.NextDouble();
                    double r2 = Random.Shared.NextDouble();

                    p.Velocity.Data[d] = W * p.Velocity.Data[d] +
                                        C1 * r1 * (p.BestPosition.Data[d] - p.Position.Data[d]) +
                                        C2 * r2 * (_globalBestPosition.Data[d] - p.Position.Data[d]);

                    p.Velocity.Data[d] = Math.Clamp(p.Velocity.Data[d], -0.5, 0.5);
                    p.Position.Data[d] += p.Velocity.Data[d];
                    p.Position.Data[d] = Math.Clamp(p.Position.Data[d], -5.12, 5.12);
                }

                double f = Fitness(p.Position);
                if (f < p.BestFitness)
                {
                    p.BestFitness = f;
                    p.BestPosition = p.Position.Clone();
                    UpdateGlobalBest(f, p.Position);
                }
            });
        }

        public int SwarmSize() => _swarm.Count;
        public Vector7D GetGlobalBest() { lock (_bestLock) return _globalBestPosition.Clone(); }
        public double GetBestFitness() { lock (_bestLock) return _globalBestFitness; }
    }

    // ============================================================
    // ATOMIC STIGMERGY FIELD
    // Lock-free grid with relaxed memory ordering
    // ============================================================

    class AtomicStigmergyField : IDisposable
    {
        private const int Size = 64;
        private const double Decay = 0.99;

        private readonly double[,] _grid = new double[Size, Size];
        private readonly Thread _decayThread;
        private volatile bool _running = true;

        public AtomicStigmergyField()
        {
            _decayThread = new Thread(() =>
            {
                while (_running)
                {
                    Thread.Sleep(100);
                    for (int x = 0; x < Size; ++x)
                    {
                        for (int y = 0; y < Size; ++y)
                        {
                            double v = Volatile.Read(ref _grid[x, y]);
                            if (v > 0.001)
                            {
                                Volatile.Write(ref _grid[x, y], v * Decay);
                            }
                        }
                    }
                }
            });
            _decayThread.IsBackground = true;
            _decayThread.Start();
        }

        public void Dispose()
        {
            _running = false;
            _decayThread.Join();
        }

        public void Deposit(int x, int y, double v)
        {
            x = Math.Clamp(x, 0, Size - 1);
            y = Math.Clamp(y, 0, Size - 1);
            // Atomic double has no fetch-add: CAS loop
            double old = Volatile.Read(ref _grid[x, y]);
            while (true)
            {
                double desired = old + v;
                double observed = Interlocked.CompareExchange(ref _grid[x, y], desired, old);
                if (observed == old) break;
                old = observed;
            }
        }

        public double Sense(int x, int y)
        {
            x = Math.Clamp(x, 0, Size - 1);
            y = Math.Clamp(y, 0, Size - 1);
            return Volatile.Read(ref _grid[x, y]);
        }
    }

    // ============================================================
    // DOOR (Resource Container)
    // ============================================================

    class Door : IDisposable
    {
        private readonly string _id;
        private readonly PSOEngine _pso;
        private readonly AtomicStigmergyField _field;
        private volatile bool _running = true;
        private readonly Thread _loopThread;
        private readonly ThreadPool _pool;

        // Statistics
        private long _iterations;
        private readonly DateTime _startTime;

        public Door(string id, int swarmSize, ThreadPool p)
        {
            _id = id;
            _pool = p;

            _field = new AtomicStigmergyField();
            _pso = new PSOEngine(swarmSize, p);

            _startTime = DateTime.UtcNow;

            _loopThread = new Thread(() =>
            {
                while (_running)
                {
                    _pso.Step();

                    Vector7D best = _pso.GetGlobalBest();
                    int gx = (int)((best.Data[0] + 5.12) * 6.25);
                    int gy = (int)((best.Data[1] + 5.12) * 6.25);
                    _field.Deposit(gx, gy, 1.0 / (1.0 + _pso.GetBestFitness()));

                    Interlocked.Increment(ref _iterations);
                    Thread.Sleep(16);
                }
            });
            _loopThread.IsBackground = true;
            _loopThread.Start();
        }

        public void Dispose()
        {
            _running = false;
            _loopThread.Join();
            _field.Dispose();
        }

        public void Status()
        {
            long elapsed = (long)(DateTime.UtcNow - _startTime).TotalSeconds;

            Console.WriteLine("[" + string.Format(CultureInfo.InvariantCulture, "{0,20}", _id) + "] "
                + "Iter: " + string.Format(CultureInfo.InvariantCulture, "{0,8}", Interlocked.Read(ref _iterations))
                + " | Best: " + string.Format(CultureInfo.InvariantCulture, "{0,10:F6}", _pso.GetBestFitness())
                + " | Pos: [" + _pso.GetGlobalBest().Data[0].ToString("F2", CultureInfo.InvariantCulture)
                + ", " + _pso.GetGlobalBest().Data[1].ToString("F2", CultureInfo.InvariantCulture) + "...]"
                + " | Uptime: " + elapsed + "s");
        }

        public int SwarmSize() => _pso.SwarmSize();

        public Door Bifurcate(string newId, ThreadPool pool)
        {
            // Create new door with same config but forked PSO state
            return new Door(newId, _pso.SwarmSize(), pool);
        }
    }

    // ============================================================
    // NEXUS
    // ============================================================

    class AIDoorsNexus : IDisposable
    {
        // The pool is created first so it is disposed LAST: the Doors'
        // loop threads call pool.ParallelFor(), so the pool must
        // outlive them.
        private readonly ThreadPool _pool;
        private readonly SortedDictionary<string, Door> _doors = new SortedDictionary<string, Door>(StringComparer.Ordinal);
        private readonly object _doorsLock = new object();

        public AIDoorsNexus()
        {
            _pool = new ThreadPool();
        }

        public void Create(string id, int swarmSize = 64)
        {
            lock (_doorsLock)
            {
                if (_doors.TryGetValue(id, out Door? old)) old.Dispose();
                _doors[id] = new Door(id, swarmSize, _pool);
            }
        }

        public void Destroy(string id)
        {
            lock (_doorsLock)
            {
                if (_doors.TryGetValue(id, out Door? old))
                {
                    _doors.Remove(id);
                    old.Dispose();
                }
            }
        }

        public void List()
        {
            lock (_doorsLock)
            {
                Console.WriteLine("\n=== ACTIVE DOORS ===");
                foreach (KeyValuePair<string, Door> entry in _doors)
                {
                    entry.Value.Status();
                }
            }
        }

        public void Bifurcate(string id, string newId)
        {
            lock (_doorsLock)
            {
                if (_doors.TryGetValue(id, out Door? door))
                {
                    if (_doors.TryGetValue(newId, out Door? old)) old.Dispose();
                    _doors[newId] = door.Bifurcate(newId, _pool);
                }
            }
        }

        public void Dispose()
        {
            lock (_doorsLock)
            {
                foreach (Door door in _doors.Values) door.Dispose();
                _doors.Clear();
            }
            _pool.Dispose();
        }
    }

    // ============================================================
    // CLI
    // ============================================================

    class Program
    {
        static void Main()
        {
            using var nexus = new AIDoorsNexus();

            Console.WriteLine("AIDoors Hardened Core (Work-Stealing PSO)");
            Console.WriteLine("Commands: create <id> [swarm] | destroy <id> | list | bifurcate <id> <newid> | quit");
            Console.WriteLine();

            while (true)
            {
                Console.Write("> ");
                string? line = Console.ReadLine();
                if (line == null) break;

                // Sanitize the line: some Windows shells pipe a UTF-8 BOM
                // at the start of stdin and CRLF line endings. A BOM glued
                // to the first token would make "create" unrecognizable.
                if (line.Length >= 1 && line[0] == '\uFEFF')
                    line = line.Substring(1);
                if (line.EndsWith("\r", StringComparison.Ordinal))
                    line = line.Substring(0, line.Length - 1);

                string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                string cmd = parts.Length > 0 ? parts[0] : "";

                if (cmd == "quit") break;
                else if (cmd == "create")
                {
                    string id = parts.Length > 1 ? parts[1] : "";
                    int swarm = 64;
                    if (parts.Length > 2 && int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                        swarm = parsed;
                    if (id.Length > 0)
                    {
                        nexus.Create(id, swarm);
                        Console.WriteLine("Created door '" + id + "' (swarm " + swarm + ")");
                    }
                }
                else if (cmd == "destroy")
                {
                    string id = parts.Length > 1 ? parts[1] : "";
                    nexus.Destroy(id);
                }
                else if (cmd == "list")
                {
                    nexus.List();
                }
                else if (cmd == "bifurcate")
                {
                    string id = parts.Length > 1 ? parts[1] : "";
                    string newId = parts.Length > 2 ? parts[2] : "";
                    nexus.Bifurcate(id, newId);
                }
            }
        }
    }
}
