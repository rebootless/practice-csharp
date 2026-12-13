using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StructSurveyConsole
{
    class Program
    {
        struct Survey
        {
            public string name;
            public string surname;
            public string patronymic;
            public string street;
            public int building_number;
            public int apartment_number;
            public bool gender;
            public int age;

            private static Random random = new Random();

            private static string[] maleNames =
            {
                "James", "John", "Robert", "Michael", "William",
                "David", "Daniel", "Alexander", "Ivan", "Dmitry",
                "Sergey", "Nikolai", "Andrey", "Mikhail", "Vladimir",
                "Alex", "Mark", "Thomas", "Edward", "Nicholas"
            };

            private static string[] femaleNames =
            {
                "Anna", "Maria", "Olga", "Elena", "Sofia",
                "Natalia", "Irina", "Anastasia", "Emily", "Emma",
                "Olivia", "Charlotte", "Isabella", "Grace", "Alice",
                "Victoria", "Elizabeth", "Julia", "Diana", "Megan"
            };

            private static string[] malePatronymics =
            {
                "Ivanovich", "Petrovich", "Sergeevich", "Dmitrievich",
                "Alexandrovich", "Mikhailovich", "Andreevich",
                "Nikolaevich", "Vladimirovich", "Romanovich"
            };

            private static string[] femalePatronymics =
            {
                "Ivanovna", "Petrovna", "Sergeevna", "Dmitrievna",
                "Alexandrovna", "Mikhailovna", "Andreevna",
                "Nikolaevna", "Vladimirovna", "Romanovna"
            };

            private static string[] surnames =
            {
                "Smith", "Johnson", "Brown", "Williams", "Jones",
                "Miller", "Davis", "Wilson", "Anderson", "Taylor",
                "Ivanov", "Petrov", "Sidorov", "Smirnov", "Volkov",
                "Kuznetsov", "Popov", "Sokolov", "Lebedev", "Morozov",
                "Novak", "Kowalski", "Petrenko", "Shevchenko", "Bondarenko"
            };

            private static string[] streets =
            {
                "Main Street", "Oak Street", "Maple Avenue",
                "Washington Street", "Park Avenue", "Lake Road",
                "Sunset Boulevard", "Pine Street", "Central Street",
                "Lenina Street", "Pushkina Street", "Shevchenko Street",
                "Mira Street", "Gagarina Street", "Sovetskaya Street",
                "Sadovaya Street", "Lesnaya Street",
                "Molodezhnaya Street", "Svobody Street"
            };

            public Survey(bool generateRandom)
            {
                gender = random.Next(0, 2) == 1;

                name = gender
                    ? maleNames[random.Next(maleNames.Length)]
                    : femaleNames[random.Next(femaleNames.Length)];

                patronymic = gender
                    ? malePatronymics[random.Next(malePatronymics.Length)]
                    : femalePatronymics[random.Next(femalePatronymics.Length)];

                surname = surnames[random.Next(surnames.Length)];
                street = streets[random.Next(streets.Length)];

                building_number = random.Next(1, 201);
                apartment_number = random.Next(1, 151);

                age = random.Next(1, 86);
            }
        }

        static void Main(string[] args)
        {
            List<Survey> database = new List<Survey>();

            // Generate 1000 residents
            for (int i = 0; i < 1000; i++)
            {
                database.Add(new Survey(true));
            }

            // Display all residents
            for (int i = 0; i < database.Count; i += 20)
            {
                for (int j = i; j < i + 20 && j < database.Count; j++)
                {
                    Survey person = database[j];

                    Console.WriteLine(
                        $"{person.name} {person.surname} {person.patronymic}\n" +
                        $"{person.street}, {person.building_number}, Apt. {person.apartment_number}\n" +
                        $"Gender: {(person.gender ? "Male" : "Female")} | Age: {person.age}\n"
                    );
                }
            }

            // Count children under 7 years old on each street
            Console.WriteLine("\nChildren Under 7 by Street\n");

            for (int i = 0; i < database.Count; i++)
            {
                int childrenCount = 0;
                bool alreadyChecked = false;

                for (int j = 0; j < i; j++)
                {
                    if (database[i].street == database[j].street)
                    {
                        alreadyChecked = true;
                        break;
                    }
                }

                if (!alreadyChecked)
                {
                    // Count children on street
                    for (int j = 0; j < database.Count; j++)
                    {
                        if (database[i].street == database[j].street &&
                            database[j].age < 7)
                        {
                            childrenCount++;
                        }
                    }
                    Console.WriteLine($"{database[i].street}: {childrenCount} children");
                }
            }
        Console.WriteLine("\nPress Enter to exit...");
        Console.ReadLine();
        }
    }
}
