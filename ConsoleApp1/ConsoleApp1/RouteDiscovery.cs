using System;
using System.Collections.Generic;

namespace ConsoleApp1
{
    internal class RouteResult
    {
        public List<int> Path;
        public int Hops
        {
            get { return Path.Count - 1; }
        }
        public int Iterations;
        public double Fitness;
    }

    internal class RouteDiscovery
    {
        public static RouteResult FindRoute(NetworkTopology topology, int source, int dest)
        {
            var neighbors = topology.Neighbors(source);
            Console.WriteLine("[RREQ] Узел" + source + " рассылает запрос соседям {" + string.Join(", ", neighbors) + "}");
            Console.WriteLine("Запуск GWO: популяция = " + Config.WolfCount + ", итерации = " + Config.MaxIterations);

            var gwo = new GreyWolfOptimizer(topology);
            Wolf alpha = gwo.Optimize(source, dest,
                line => Console.WriteLine(line),
                line => Console.WriteLine(line));

            Console.WriteLine();

            var reverse = new List<int>(alpha.Path);
            reverse.Reverse();
            Console.WriteLine("[RREP] Получатель " + dest + " отправляет подтверждение обратно: " + string.Join(" → ", reverse));
            Console.WriteLine("[RREP] Источник " + source + " получил подтверждение. Маршрут установлен.");

            return new RouteResult
            {
                Path = alpha.Path,
                Iterations = gwo.IterationsUsed,
                Fitness = alpha.Fitness
            };
        }
    }
}
