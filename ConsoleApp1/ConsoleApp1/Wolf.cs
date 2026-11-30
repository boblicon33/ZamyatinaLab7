using System.Collections.Generic;

namespace ConsoleApp1
{
    internal class Wolf
    {
        public List<int> Path { get; set; }
        public double Fitness { get; set; }

        public Wolf()
        {
        }

        public Wolf(List<int> path)
        {
            Path = new List<int>(path);
        }

        public Wolf Clone()
        {
            return new Wolf(new List<int>(Path)) { Fitness = Fitness };
        }
    }
}
