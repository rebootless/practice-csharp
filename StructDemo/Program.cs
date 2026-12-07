using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StructDemo
{
    struct Student
    {
        public string Surname;
        public DateTime BirthDate;
        public char Gender;
        public int Course;

        public Student(string surname, DateTime birthDate, char gender, int course)
        {
            Surname = surname;
            BirthDate = birthDate;
            Gender = gender;
            Course = course;
        }

        public int GetAge()
        {
            int age = DateTime.Today.Year - BirthDate.Year;
            if (BirthDate.AddYears(age) > DateTime.Today) age--;
            return age;
        }

        public string GetInfo()
        {
            return $"Student {Surname}, gender: {Gender}, age: {GetAge()}, course: {Course}";
        }
    };

    class StudentClass
    {
        public int Course;
    }

    class Program
    {
        static Student st;
        static bool hasData = false;

        static void Main(string[] args)
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("===== Structures in C# =====");
                Console.WriteLine("1. Enter student data");
                Console.WriteLine("2. Show student data");
                Console.WriteLine("3. Move to the next course");
                Console.WriteLine("4. Struct and class: copying");
                Console.WriteLine("5. DateTime and TimeSpan");
                Console.WriteLine("0. Exit");
                Console.Write("Your choice: ");

                switch (Console.ReadLine())
                {
                    case "1": EnterStudent(); break;
                    case "2": ShowStudent(); break;
                    case "3": NextCourse(); break;
                    case "4": CopyDemo(); break;
                    case "5": DateDemo(); break;
                    case "0": return;
                    default: Console.WriteLine("Wrong choice."); break;
                }
            }
        }

        static void EnterStudent()
        {
            Console.Write("Surname: ");
            string surname = Console.ReadLine() ?? "";

            DateTime birth;
            Console.Write("Birth date (dd.mm.yyyy): ");
            while (!DateTime.TryParse(Console.ReadLine(), out birth))
                Console.Write("Wrong date, try again: ");

            Console.Write("Gender (F/M): ");
            string g = (Console.ReadLine() ?? "").Trim().ToUpper();
            char gender = g == "M" ? 'M' : 'F';

            int course;
            Console.Write("Course: ");
            while (!int.TryParse(Console.ReadLine(), out course))
                Console.Write("Wrong number, try again: ");

            st = new Student(surname, birth, gender, course);
            hasData = true;
            Console.WriteLine("Data saved.");
        }

        static void ShowStudent()
        {
            if (!hasData) { Console.WriteLine("No data. Use option 1 first."); return; }
            Console.WriteLine(st.GetInfo());
        }

        static void NextCourse()
        {
            if (!hasData) { Console.WriteLine("No data. Use option 1 first."); return; }
            st.Course++;
            Console.WriteLine($"{st.Surname} moved to course {st.Course}.");
        }

        static void CopyDemo()
        {
            Student a = new Student() { Course = 2 };
            Student b = a;
            b.Course = 3;
            Console.WriteLine($"Struct: a.Course = {a.Course}, b.Course = {b.Course}");

            StudentClass c = new StudentClass() { Course = 2 };
            StudentClass d = c;
            d.Course = 3;
            Console.WriteLine($"Class:  c.Course = {c.Course}, d.Course = {d.Course}");
        }

        static void DateDemo()
        {
            DateTime d1 = DateTime.Today;
            DateTime d2 = new DateTime(2027, 1, 1);
            TimeSpan r = d2 - d1;
            Console.WriteLine($"Days until 01.01.2027: {r.Days}");
            DateTime d3 = d1.AddDays(100);
            Console.WriteLine($"Date in 100 days: {d3:dd.MM.yyyy}");
        }
    }
}