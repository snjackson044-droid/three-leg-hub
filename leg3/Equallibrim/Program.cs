// Equallibrim — the C# mimic of Equallibrim-Engine (Leg 1, C++).
//
// Equilibrium Engine, core system version 1.0. Same architecture as
// equallibrim.cpp: RealityLayer, EquilibriumCore, EnergyStorage,
// SuperpositionMemory, StateTransitionEngine, and the same demo run
// (three reality layers, stored energy, possible states). Only the
// language changed.
//
// Note: the C++ prints every number fixed to 4 decimals, so the port
// formats all doubles the same way (F4).

using System;
using System.Collections.Generic;
using System.Globalization;

namespace EquallibrimApp
{
    // 1. REALITY LAYER
    struct RealityLayer
    {
        public int LayerId;
        public string LayerName;
        public double Energy;
        public double Stability;
        public bool Active;
    }

    // 2. EQUILIBRIUM CORE
    class EquilibriumCore
    {
        public double CalculateBalance(double positive, double negative) =>
            positive - negative;

        public bool IsBalanced(double balance) =>
            Math.Abs(balance) < 0.001;

        public double CalculateStability(double balance) =>
            1.0 / (1.0 + Math.Abs(balance));
    }

    // 3. ENERGY STORAGE
    class EnergyStorage
    {
        private double _storedEnergy;
        private readonly double _capacity;

        public EnergyStorage(double maxCapacity)
        {
            _storedEnergy = 0.0;
            _capacity = maxCapacity;
        }

        public void StoreEnergy(double amount)
        {
            if (amount <= 0) return;
            double accepted = Math.Min(amount, _capacity - _storedEnergy);
            _storedEnergy += accepted;
        }

        public double ReleaseEnergy(double amount)
        {
            if (amount <= 0) return 0;
            double released = Math.Min(amount, _storedEnergy);
            _storedEnergy -= released;
            return released;
        }

        public double GetEnergy() => _storedEnergy;
        public double GetCapacity() => _capacity;
    }

    // 4. SUPERPOSITION MEMORY
    struct PossibleState
    {
        public string StateName;
        public double Probability;
    }

    class SuperpositionMemory
    {
        private readonly List<PossibleState> _memory = new List<PossibleState>();

        public void AddState(string name, double probability)
        {
            _memory.Add(new PossibleState { StateName = name, Probability = probability });
        }

        public void DisplayStates()
        {
            Console.WriteLine("\n--- SUPERPOSITION MEMORY ---");
            foreach (PossibleState state in _memory)
            {
                Console.WriteLine(state.StateName
                    + " | Probability: "
                    + (state.Probability * 100).ToString("F4", CultureInfo.InvariantCulture)
                    + "%");
            }
        }

        public void ClearMemory()
        {
            _memory.Clear();
        }
    }

    // 5. STATE TRANSITION ENGINE
    class StateTransitionEngine
    {
        public string DetermineState(double stability)
        {
            if (stability >= 0.90)
                return "STABLE";
            if (stability >= 0.50)
                return "TRANSITIONING";
            return "UNSTABLE";
        }
    }

    class Program
    {
        static string F4(double v) => v.ToString("F4", CultureInfo.InvariantCulture);

        static void Main()
        {
            Console.WriteLine("=================================");
            Console.WriteLine("       EQUILIBRIUM ENGINE");
            Console.WriteLine("          VERSION 1.0");
            Console.WriteLine("=================================");

            // Initialize systems
            var equilibrium = new EquilibriumCore();
            var storage = new EnergyStorage(1000.0);
            var memory = new SuperpositionMemory();
            var transition = new StateTransitionEngine();

            // Create reality layers
            var layers = new List<RealityLayer>
            {
                new RealityLayer { LayerId = 1, LayerName = "Physical Layer", Energy = 100, Stability = 0.95, Active = true },
                new RealityLayer { LayerId = 2, LayerName = "Energy Layer", Energy = 150, Stability = 0.85, Active = true },
                new RealityLayer { LayerId = 3, LayerName = "Information Layer", Energy = 200, Stability = 0.90, Active = true }
            };

            // Energy input
            storage.StoreEnergy(500);

            Console.WriteLine("\nENERGY STORAGE: " + F4(storage.GetEnergy()));

            // Load possible states
            memory.AddState("Stable", 0.50);
            memory.AddState("Transition", 0.30);
            memory.AddState("Unstable", 0.20);

            memory.DisplayStates();

            // Process reality layers
            Console.WriteLine("\n--- REALITY LAYERS ---");

            foreach (RealityLayer layer in layers)
            {
                double balance = equilibrium.CalculateBalance(
                    layer.Energy,
                    layer.Energy * 0.10
                );

                double stability =
                    equilibrium.CalculateStability(balance / 100.0);

                Console.WriteLine("\nLayer: " + layer.LayerName);
                Console.WriteLine("Energy: " + F4(layer.Energy));
                Console.WriteLine("Balance: " + F4(balance));
                Console.WriteLine("Stability: " + F4(stability));
                Console.WriteLine("State: " + transition.DetermineState(stability));
            }

            Console.WriteLine("\n=================================");
            Console.WriteLine(" EQUILIBRIUM ENGINE COMPLETE");
            Console.WriteLine("=================================");
        }
    }
}
