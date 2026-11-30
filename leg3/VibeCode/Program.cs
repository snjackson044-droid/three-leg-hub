// VibeCode — the C# mimic of VibeCodeAcademyAI (Leg 1, C++).
//
// Same architecture as src/main.cpp: a VibecodingAcademy with
// two courses (C++ Fundamentals with four lessons, Python
// Fundamentals with two), a menu that views courses, enters
// one, shows progress, or runs a coding quiz, and a lesson
// flow that can mark a lesson completed. Only the language
// changed.
//
// Notes on fidelity:
// - Every number is read the way C++ operator>> reads an int:
//   leading whitespace is skipped, an optional sign and digits
//   are taken, and the read stops at the first character that
//   is not a digit. A failed read sets the value to 0 and puts
//   the stream into a failed state, and the next read fails
//   too until clearInput runs — the way a bad answer to "Mark
//   lesson completed?" makes the menu print "Please enter a
//   number." on its next turn. The failed read does not eat the
//   bad character; clearInput throws the rest of the line away.
// - The overall progress is a plain double, so 1 of 6 lessons
//   prints as 16.6667%, not 16.67%.
// - The "Mark lesson completed?" answer is read without a
//   failure check, the way the C++ reads it: a bad answer just
//   counts as 0.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace VibeCodeApp
{
    // C++ iostreams, for the int reads this program does: a
    // peek-buffered character reader with a failed state that
    // stays set until it is cleared, the way failbit does.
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

        public bool Failed => _failed;

        // cin.clear() then ignore to the end of the line.
        public void ClearInput()
        {
            _failed = false;
            while (true)
            {
                int c = ReadChar();
                if (c == -1 || c == '\n') break;
            }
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

    struct Lesson
    {
        public string Title;
        public string Description;
        public bool Completed;

        public Lesson(string title, string description)
        {
            Title = title;
            Description = description;
            Completed = false;
        }
    }

    struct Course
    {
        public string Name;
        public string Language;
        public List<Lesson> Lessons;
    }

    class VibecodingAcademy
    {
        private string _academyName = "VibecodingAcademy";
        private List<Course> _courses = new List<Course>();
        private readonly Cin _cin;

        public VibecodingAcademy(Cin cin)
        {
            _cin = cin;

            Course cpp = new Course
            {
                Name = "C++ Fundamentals",
                Language = "C++",
                Lessons = new List<Lesson>(),
            };

            cpp.Lessons.Add(new Lesson(
                "Introduction to C++",
                "Learn the basics of C++ programming."));

            cpp.Lessons.Add(new Lesson(
                "Variables and Data Types",
                "Learn int, double, bool, and string."));

            cpp.Lessons.Add(new Lesson(
                "Functions",
                "Learn how to create reusable functions."));

            cpp.Lessons.Add(new Lesson(
                "Classes and Objects",
                "Learn object-oriented programming."));

            _courses.Add(cpp);

            Course python = new Course
            {
                Name = "Python Fundamentals",
                Language = "Python",
                Lessons = new List<Lesson>(),
            };

            python.Lessons.Add(new Lesson(
                "Introduction to Python",
                "Learn Python programming basics."));

            python.Lessons.Add(new Lesson(
                "Variables and Loops",
                "Learn variables, loops, and conditions."));

            _courses.Add(python);
        }

        public void DisplayCourses()
        {
            Console.Write("\n===== AVAILABLE COURSES =====\n");

            for (int i = 0; i < _courses.Count; i++)
            {
                Console.Write((i + 1) + ". "
                    + _courses[i].Name
                    + " [" + _courses[i].Language + "]\n");
            }
        }

        public void DisplayLessons(int courseIndex)
        {
            if (courseIndex < 0 || courseIndex >= _courses.Count)
            {
                Console.Write("Invalid course.\n");
                return;
            }

            Course course = _courses[courseIndex];

            Console.Write("\n===== " + course.Name + " =====\n");

            for (int i = 0; i < course.Lessons.Count; i++)
            {
                Console.Write((i + 1) + ". " + course.Lessons[i].Title);

                if (course.Lessons[i].Completed)
                {
                    Console.Write(" [COMPLETED]");
                }

                Console.Write("\n");
            }

            Console.Write("\nSelect a lesson number: ");

            int lessonChoice;
            if (!_cin.ReadInt(out lessonChoice))
            {
                _cin.ClearInput();
                Console.Write("Invalid input.\n");
                return;
            }

            lessonChoice--;

            if (lessonChoice < 0 || lessonChoice >= course.Lessons.Count)
            {
                Console.Write("Invalid lesson.\n");
                return;
            }

            Lesson lesson = course.Lessons[lessonChoice];

            Console.Write("\nLesson: " + lesson.Title + "\n");
            Console.Write(lesson.Description + "\n");

            Console.Write("\nMark lesson completed? (1 = Yes, 0 = No): ");

            // Read without a failure check, the way the C++
            // reads it: a bad answer just counts as 0.
            int completed;
            _cin.ReadInt(out completed);

            if (completed == 1)
            {
                lesson.Completed = true;
                course.Lessons[lessonChoice] = lesson;
                Console.Write("Lesson completed!\n");
            }
        }

        public void DisplayProgress()
        {
            int totalLessons = 0;
            int completedLessons = 0;

            Console.Write("\n===== LEARNING PROGRESS =====\n");

            foreach (Course course in _courses)
            {
                int courseCompleted = 0;

                foreach (Lesson lesson in course.Lessons)
                {
                    totalLessons++;

                    if (lesson.Completed)
                    {
                        completedLessons++;
                        courseCompleted++;
                    }
                }

                Console.Write(course.Name + ": "
                    + courseCompleted + "/"
                    + course.Lessons.Count
                    + " lessons completed.\n");
            }

            double percentage = 0.0;

            if (totalLessons > 0)
            {
                percentage = ((double)completedLessons / totalLessons) * 100.0;
            }

            Console.Write("\nOverall progress: " + Fmt.G(percentage) + "%\n");
        }

        public void CodingQuiz()
        {
            Console.Write("\n===== C++ CODING QUIZ =====\n");

            Console.Write("What is the correct way to display Hello World?\n");
            Console.Write("1. print(Hello World)\n");
            Console.Write("2. cout << \"Hello World\";\n");
            Console.Write("3. display Hello World\n");

            Console.Write("\nYour answer: ");

            int answer;
            if (!_cin.ReadInt(out answer))
            {
                _cin.ClearInput();
                Console.Write("Invalid input.\n");
                return;
            }

            if (answer == 2)
            {
                Console.Write("Correct! You earned 100 points.\n");
            }
            else
            {
                Console.Write("Incorrect. The correct answer is 2.\n");
            }
        }

        public void Run()
        {
            int choice;

            Console.Write("================================\n");
            Console.Write("     " + _academyName + "\n");
            Console.Write("     Learn. Build. Create.\n");
            Console.Write("================================\n");

            do
            {
                Console.Write("\n===== MAIN MENU =====\n");
                Console.Write("1. View Courses\n");
                Console.Write("2. Enter Course\n");
                Console.Write("3. View Progress\n");
                Console.Write("4. Take Coding Quiz\n");
                Console.Write("5. Exit\n");

                Console.Write("\nSelect an option: ");
                Console.Out.Flush();
                if (!_cin.ReadInt(out choice))
                {
                    _cin.ClearInput();
                    Console.Write("Please enter a number.\n");
                    continue;
                }

                switch (choice)
                {
                    case 1:
                        DisplayCourses();
                        break;

                    case 2:
                    {
                        DisplayCourses();

                        Console.Write("\nEnter course number: ");

                        int courseChoice;
                        if (!_cin.ReadInt(out courseChoice))
                        {
                            _cin.ClearInput();
                            Console.Write("Invalid input.\n");
                            break;
                        }

                        DisplayLessons(courseChoice - 1);
                        break;
                    }

                    case 3:
                        DisplayProgress();
                        break;

                    case 4:
                        CodingQuiz();
                        break;

                    case 5:
                        Console.Write("\nThank you for using " + _academyName + "!\n");
                        break;

                    default:
                        Console.Write("Invalid option.\n");
                        break;
                }
            } while (choice != 5);
        }
    }

    class Program
    {
        static int Main()
        {
            Cin cin = new Cin(Console.In);
            VibecodingAcademy academy = new VibecodingAcademy(cin);

            academy.Run();

            return 0;
        }
    }
}
