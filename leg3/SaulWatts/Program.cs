// SaulWatts — the C# mimic of SaulWattsTurbine (Leg 1, C++).
//
// Same architecture as the original: a ComputeBlade that turns
// spin into watts, a PotionReservoir that distills excess power
// into potion and pays it back as a boost, a ClockInverter that
// regulates power against demand, and a straight-line demo in
// main that runs them in order. Only the language changed.
//
// Notes on fidelity:
// - Every number prints with two decimals, the way the C++
//   does after std::fixed << std::setprecision(2) is set once
//   at the top of main and sticks for the whole demo.
// - The blade's setRPM clamps the change to 1000 RPM at a time,
//   so asking for 5000 from 3600 lands at 4600 — the demo's
//   label says 4600, and so does this port.
// - The mutexes in the C++ are carried over as locks; the demo
//   is single-threaded, so they never contend, in either.

using System;
using System.Globalization;

namespace SaulWattsApp
{
    // The C++ fixed(2) format, set once and kept for the demo.
    static class Fmt
    {
        public static string F2(double v)
        {
            return v.ToString("F2", CultureInfo.InvariantCulture);
        }
    }

    class ComputeBlade
    {
        public int Id;
        public double Rpm;
        public double Voltage;
        public double Current;
        public double Efficiency;
        public double Temperature;
        private readonly object _bladeMutex = new object();

        public ComputeBlade(int bladeId)
        {
            Id = bladeId;
            Rpm = 3600.0;
            Voltage = 24.0;
            Current = 1.0;
            Efficiency = 0.92;
            Temperature = 45.0;
        }

        public double ComputePower()
        {
            lock (_bladeMutex)
            {
                double thermalThrottle = Math.Exp(-0.02 * (Temperature - 50.0));
                return Voltage * Current * Efficiency * thermalThrottle;
            }
        }

        public void SetRPM(double targetRPM)
        {
            lock (_bladeMutex)
            {
                double delta = targetRPM - Rpm;
                if (delta > 1000.0) delta = 1000.0;
                if (delta < -1000.0) delta = -1000.0;

                Rpm = Rpm + delta;

                if (Rpm > 10000.0) Rpm = 10000.0;
                if (Rpm < 0.0) Rpm = 0.0;

                Voltage = 24.0 * (Rpm / 3600.0);
                Current = 1.0 + (Rpm / 3600.0) * 4.0;
            }
        }

        public void AdjustEfficiency(double loadFactor)
        {
            double optimal = 0.8;
            double deviation = Math.Abs(loadFactor - optimal);
            double newEff = 0.95 - (deviation * 0.15);

            if (newEff < 0.5) newEff = 0.5;
            if (newEff > 0.98) newEff = 0.98;

            Efficiency = newEff;
        }

        public void ApplyPotionBoost(double additiveRPM)
        {
            lock (_bladeMutex)
            {
                Rpm = Rpm + additiveRPM;
                if (Rpm > 10000.0) Rpm = 10000.0;
                if (Rpm < 0.0) Rpm = 0.0;

                Voltage = 24.0 * (Rpm / 3600.0);
                Current = 1.0 + (Rpm / 3600.0) * 4.0;
            }
        }
    }

    class PotionReservoir
    {
        private double _capacityUnits;
        private double _storedUnits;
        private double _concentrationFactor;
        private readonly object _reservoirMutex = new object();

        public PotionReservoir(double capacity, double concentration = 2.5)
        {
            _capacityUnits = capacity;
            _storedUnits = 0.0;
            _concentrationFactor = concentration;
        }

        public double Distill(double excessPower, double seconds)
        {
            double brewRate = excessPower * 0.001 * _concentrationFactor;
            double amount = brewRate * seconds;

            lock (_reservoirMutex)
            {
                double space = _capacityUnits - _storedUnits;
                double accepted = Math.Min(amount, space);
                _storedUnits += accepted;
                return accepted;
            }
        }

        public double Consume(double requestedUnits)
        {
            lock (_reservoirMutex)
            {
                double dispensed = Math.Min(requestedUnits, _storedUnits);
                _storedUnits -= dispensed;
                return dispensed * _concentrationFactor;
            }
        }

        public double GetLevel()
        {
            lock (_reservoirMutex)
            {
                return (_storedUnits / _capacityUnits) * 100.0;
            }
        }

        public double GetStored()
        {
            lock (_reservoirMutex)
            {
                return _storedUnits;
            }
        }
    }

    class ClockInverter
    {
        private double _baseFrequency;
        private double _efficiency;
        private double _phaseOffset;

        public ClockInverter(double freq = 3.6, double eff = 0.98)
        {
            _baseFrequency = freq;
            _efficiency = eff;
            _phaseOffset = 0.0;
        }

        // Regulate input power vs demand.
        public double Regulate(double inputPower, double demandPower)
        {
            // Limit available power.
            double available = inputPower;
            if (available > _baseFrequency * 1000.0) available = _baseFrequency * 1000.0;

            // Explicitly assign output with if/else (no ternary).
            double output = 0.0;
            if (available < demandPower)
            {
                output = available * _efficiency;
            }
            else
            {
                output = demandPower * _efficiency;
            }

            // Update phase offset safely.
            _phaseOffset += (output - demandPower) * 0.01;

            // Keep phaseOffset in 0..2*PI.
            while (_phaseOffset > 2.0 * Math.PI) _phaseOffset -= 2.0 * Math.PI;
            while (_phaseOffset < 0.0) _phaseOffset += 2.0 * Math.PI;

            return output;
        }

        // Return the effective frequency.
        public double GetCurrentFrequency()
        {
            return _baseFrequency * _efficiency;
        }
    }

    class Program
    {
        static int Main()
        {
            Console.Write("SaulWatts Turbine -- demo\n");

            ComputeBlade blade = new ComputeBlade(1);
            Console.Write("Blade 1 power at 3600 RPM: " + Fmt.F2(blade.ComputePower()) + " W\n");
            blade.SetRPM(5000.0);
            Console.Write("Blade 1 power at 4600 RPM: " + Fmt.F2(blade.ComputePower()) + " W\n");

            PotionReservoir reservoir = new PotionReservoir(100.0, 2.5);
            double distilled = reservoir.Distill(100.0, 10.0);
            Console.Write("Reservoir distilled " + Fmt.F2(distilled) + " units, level " + Fmt.F2(reservoir.GetLevel()) + "%\n");
            double boost = reservoir.Consume(1.0);
            Console.Write("Reservoir consumed 1.00 units -> " + Fmt.F2(boost) + " boost\n");
            blade.ApplyPotionBoost(boost);
            Console.Write("Blade 1 power after potion boost: " + Fmt.F2(blade.ComputePower()) + " W\n");

            ClockInverter inverter = new ClockInverter(3.6, 0.98);
            double output = inverter.Regulate(1000.0, 500.0);
            Console.Write("Inverter output for 1000 W in / 500 W demand: " + Fmt.F2(output) + " W at "
                + Fmt.F2(inverter.GetCurrentFrequency()) + " GHz\n");

            Console.Write("SaulWatts Turbine demo complete.\n");
            return 0;
        }
    }
}
