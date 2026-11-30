// FoxMail — the C# mimic of FoxMail (Leg 1, C++).
//
// Same architecture as foxmail.cpp: StandardMath vs FoxMath dual
// multiplication, DualResult, and the FoxMail class with its message
// store, math engine, and inbox display. Only the language changed.

using System;
using System.Collections.Generic;
using System.Globalization;

namespace FoxMailApp
{
    static class StandardMath
    {
        public static double Multiply(double a, double b) => a * b;
    }

    static class FoxMath
    {
        public static double Multiply(double a, double b) => 2.0 * a * b;
    }

    struct DualResult
    {
        public double Standard;
        public double Alternative;
    }

    class FoxMail
    {
        private readonly List<string> _messages = new List<string>();

        public DualResult Calculate(double a, double b)
        {
            return new DualResult
            {
                Standard = StandardMath.Multiply(a, b),
                Alternative = FoxMath.Multiply(a, b)
            };
        }

        public void SendMessage(string message)
        {
            _messages.Add(message);
            Console.WriteLine("\n[FoxMail] Message stored.");
        }

        public void ShowMessages()
        {
            Console.WriteLine("\n=== FOXMAIL INBOX ===");
            foreach (string message in _messages)
                Console.WriteLine(message);
        }

        public void RunMath(double a, double b)
        {
            DualResult result = Calculate(a, b);

            Console.WriteLine("\n=== FOXMAIL MATH ENGINE ===");
            Console.WriteLine("Input A: " + a.ToString("F4", CultureInfo.InvariantCulture));
            Console.WriteLine("Input B: " + b.ToString("F4", CultureInfo.InvariantCulture));
            Console.WriteLine("Standard: " + result.Standard.ToString("F4", CultureInfo.InvariantCulture));
            Console.WriteLine("FoxMath: " + result.Alternative.ToString("F4", CultureInfo.InvariantCulture));
        }
    }

    class Program
    {
        static void Main()
        {
            var fox = new FoxMail();

            fox.SendMessage("Welcome to FoxMail: Dual Arithmetic Enabled.");

            fox.RunMath(1.0, 1.0);
            fox.RunMath(3.0, 4.0);
            fox.RunMath(10.0, 10.0);

            fox.ShowMessages();
        }
    }
}
