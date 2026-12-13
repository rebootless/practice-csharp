using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StructSurveyVisual
{
    public partial class Form1 : Form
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

            public static string[] streets =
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

        List<Survey> database = new List<Survey>();

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void dataGridView1_CellContentClick(
            object sender, DataGridViewCellEventArgs e)
        {

        }

        private void chart1_Click(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            // Generate residents
            database.Clear();

            for (int i = 0; i < 1000; i++)
            {
                database.Add(new Survey(true));
            }

            // Clear previous results
            dataGridView1.Rows.Clear();
            chart1.Series[0].Points.Clear();

            // Count residents and children on each street
            for (int i = 0; i < Survey.streets.Length; i++)
            {
                int residentsCount = 0;
                int childrenCount = 0;

                for (int j = 0; j < database.Count; j++)
                {
                    if (database[j].street == Survey.streets[i])
                    {
                        residentsCount++;

                        if (database[j].age < 7)
                        {
                            childrenCount++;
                        }
                    }
                }

                // Add results to table
                dataGridView1.Rows.Add(
                    Survey.streets[i],
                    residentsCount,
                    childrenCount
                );

                // Add results to chart
                chart1.Series[0].Points.AddXY(
                    Survey.streets[i],
                    childrenCount
                );
            }
        }
    }
}
