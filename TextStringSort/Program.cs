using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.IO;

namespace TextStringSort
{
    class Program
    {
        static void Main(string[] args)
        {
            // READ
            StreamReader sr = new StreamReader("../../input.txt");

            string[] lines = new string[100];
            int count = 0;

            while (sr.Peek() > -1)
            {
                lines[count] = sr.ReadLine();
                count++;
            }

            sr.Close();

            // SORT
            Array.Sort(lines, 0, count);

            // WRITE
            StreamWriter sw = new StreamWriter("../../output.txt");

            for (int i = 0; i < count; i++)
            {
                sw.WriteLine(lines[i]);
            }

            sw.Close();
            Console.WriteLine("Written output.txt");
            Console.ReadLine();
        }
    }
}