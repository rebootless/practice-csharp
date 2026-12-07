using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StructWinForms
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

    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void groupBox1_Enter(object sender, EventArgs e)
        {

        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void radioButton1_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void radioButton2_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void numericUpDown1_ValueChanged(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            Student st = new Student(textBox1.Text, dateTimePicker1.Value,
                                     radioButton1female.Checked ? 'F' : 'M',
                                     (int)numericUpDown1.Value);
            MessageBox.Show(st.GetInfo(), "Student data");
        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void label3_Click(object sender, EventArgs e)
        {

        }
    }
}