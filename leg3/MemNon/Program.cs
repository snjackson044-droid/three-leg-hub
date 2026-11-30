// MemNon — the C# mimic of MemNonAIME (Leg 1, C++).
//
// Same architecture as MEMNONAIME.cpp: a small struct with an id
// and a value, a vector of three of them, printed, then each value
// raised by half and printed again. Only the language changed.
//
// Notes on fidelity:
// - The values are float, the way the C++ is, so the half-step
//   lands on the same binary values (3.3f + 0.5f prints 3.8,
//   not 3.79999995).
// - Every number prints in the C++ default format (6 significant
//   digits, lowercase e).

using System;
using System.Collections.Generic;
using System.Globalization;

namespace MemNonApp
{
    // The C++ default float format: 6 significant digits.
    static class Fmt
    {
        public static string F(float v)
        {
            if (float.IsNaN(v)) return "nan";
            if (float.IsPositiveInfinity(v)) return "inf";
            if (float.IsNegativeInfinity(v)) return "-inf";
            return v.ToString("G6", CultureInfo.InvariantCulture).Replace("E", "e");
        }
    }

    // Struct with constructor for easy initialization.
    struct MyStruct
    {
        public int Id;
        public float Value;

        public MyStruct(int i = 0, float v = 0.0f)
        {
            Id = i;
            Value = v;
        }
    }

    class Program
    {
        static int Main()
        {
            try
            {
                // Vector with 3 elements, automatically initialized.
                var myVector = new List<MyStruct>
                {
                    new MyStruct(1, 1.1f),
                    new MyStruct(2, 2.2f),
                    new MyStruct(3, 3.3f),
                };

                Console.Write("Initial values:\n");
                for (int i = 0; i < myVector.Count; ++i)
                {
                    Console.Write("Element " + i
                        + ": id=" + myVector[i].Id
                        + ", value=" + Fmt.F(myVector[i].Value)
                        + "\n");
                }

                // Small update loop.
                Console.Write("\nUpdating values...\n");
                for (int i = 0; i < myVector.Count; ++i)
                {
                    var s = myVector[i];
                    s.Value += 0.5f; // increment each value
                    myVector[i] = s;
                    Console.Write("Element " + i
                        + ": id=" + myVector[i].Id
                        + ", value=" + Fmt.F(myVector[i].Value)
                        + "\n");
                }
            }
            catch (Exception e)
            {
                Console.Error.Write("Error: " + e.Message + "\n");
                return 1;
            }

            return 0;
        }
    }
}
