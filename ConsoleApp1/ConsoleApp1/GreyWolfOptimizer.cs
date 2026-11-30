using System;
using System.Collections.Generic;
using System.Linq;

namespace ConsoleApp1
{
    internal class GreyWolfOptimizer
    {
        private readonly NetworkTopology _topology;
        private readonly Random _rng = new Random();

        public int IterationsUsed { get; private set; }

        public GreyWolfOptimizer(NetworkTopology topology)
        {
            _topology = topology;
        }

        public Wolf Optimize(int source, int dest, Action<string> iterationLog, Action<string> improvementLog)
        {
            var wolves = new List<Wolf>();
            var seenPaths = new HashSet<string>();
            for (int i = 0; i < Config.WolfCount; i++)
            {
                List<int> path = GenerateRandomPath(source, dest);
                string key = string.Join(",", path);
                int attempt = 0;
                while (seenPaths.Contains(key) && attempt++ < 50)
                {
                    path = GenerateRandomPath(source, dest);
                    key = string.Join(",", path);
                }
                seenPaths.Add(key);
                wolves.Add(new Wolf(path));
            }

            Evaluate(wolves);

            Wolf alpha, beta, delta;
            SelectLeaders(wolves, out alpha, out beta, out delta);

            Console.WriteLine("  Инициализация: сгенерировано " + Config.WolfCount + " случайных маршрутов (волков)");
            Console.WriteLine("  Нач. α: " + FormatPath(alpha.Path) + " (f=" + alpha.Fitness.ToString("0.000") + ")" +
                "  β: " + FormatPath(beta.Path) + " (f=" + beta.Fitness.ToString("0.000") + ")" +
                "  δ: " + FormatPath(delta.Path) + " (f=" + delta.Fitness.ToString("0.000") + ")");

            int stagnation = 0;
            bool minHopsReached = false;
            int minHops = _topology.ShortestHops(source, dest);
            IterationsUsed = 0;

            for (int t = 1; t <= Config.MaxIterations; t++)
            {
                IterationsUsed = t;
                double a = 2.0 * (1.0 - (double)t / Config.MaxIterations);

                var newWolves = new List<Wolf>(Config.WolfCount);
                foreach (Wolf w in wolves)
                {
                    List<int> yAlpha = Crossover(w.Path, alpha.Path);
                    List<int> yBeta = Crossover(w.Path, beta.Path);
                    List<int> yDelta = Crossover(w.Path, delta.Path);

                    List<int> best = new List<int>[] { yAlpha, yBeta, yDelta }
                        .OrderBy(p => EvaluatePath(p))
                        .First();

                    double r1 = _rng.NextDouble();
                    double A = 2.0 * a * r1 - a;
                    if (Math.Abs(A) >= 1.0 && _rng.NextDouble() < Config.MutationProbability)
                    {
                        best = _rng.NextDouble() < 0.5
                            ? Mutate(best)
                            : GenerateRandomPath(source, dest);
                    }

                    newWolves.Add(new Wolf(best));
                }

                newWolves.Add(alpha.Clone());
                newWolves.Add(beta.Clone());
                newWolves.Add(delta.Clone());

                Evaluate(newWolves);
                var sorted = newWolves.OrderBy(w => w.Fitness).ToList();
                wolves = sorted.Take(Config.WolfCount).ToList();

                Wolf newAlpha, newBeta, newDelta;
                SelectLeaders(wolves, out newAlpha, out newBeta, out newDelta);

                if (newAlpha.Fitness < alpha.Fitness - 1e-9)
                {
                    stagnation = 0;
                    if (improvementLog != null)
                    {
                        improvementLog("  [RREQ] улучшение: " + FormatPath(newAlpha.Path) +
                            " (hops=" + Hops(newAlpha.Path) + ", f=" + newAlpha.Fitness.ToString("0.000") + ")");
                    }
                }
                else
                {
                    stagnation++;
                }

                alpha = newAlpha;
                beta = newBeta;
                delta = newDelta;

                if (iterationLog != null)
                {
                    iterationLog("  Итер " + t + "/" + Config.MaxIterations +
                        "  a=" + a.ToString("0.00") +
                        "  α: " + FormatPath(alpha.Path) + " (f=" + alpha.Fitness.ToString("0.000") + ")" +
                        "  β: " + FormatPath(beta.Path) + " (f=" + beta.Fitness.ToString("0.000") + ")" +
                        "  δ: " + FormatPath(delta.Path) + " (f=" + delta.Fitness.ToString("0.000") + ")");
                }

                if (!minHopsReached && Hops(alpha.Path) <= minHops)
                {
                    minHopsReached = true;
                    Console.WriteLine("  (α достиг кратчайшего пути: hops = " + minHops + ")");
                }

                if (stagnation >= Config.StagnationLimit)
                {
                    Console.WriteLine("  (ранний останов: фитнес α не улучшался " + Config.StagnationLimit + " итераций)");
                    break;
                }
            }

            return alpha;
        }

        private void Evaluate(List<Wolf> wolves)
        {
            foreach (Wolf w in wolves)
            {
                w.Fitness = EvaluatePath(w.Path);
            }
        }

        private static void SelectLeaders(List<Wolf> wolves, out Wolf alpha, out Wolf beta, out Wolf delta)
        {
            var byFitness = wolves.OrderBy(w => w.Fitness).ToList();
            var seen = new HashSet<string>();
            var leaders = new List<Wolf>();

            foreach (Wolf w in byFitness)
            {
                string key = string.Join(",", w.Path);
                if (seen.Add(key))
                {
                    leaders.Add(w.Clone());
                    if (leaders.Count == 3)
                    {
                        break;
                    }
                }
            }

            foreach (Wolf w in byFitness)
            {
                if (leaders.Count == 3)
                {
                    break;
                }
                leaders.Add(w.Clone());
            }

            alpha = leaders[0];
            beta = leaders[1];
            delta = leaders[2];
        }

        private double EvaluatePath(List<int> path)
        {
            int hops = path.Count - 1;
            if (hops <= 0)
            {
                return double.MaxValue;
            }

            double totalQ = 0.0;
            for (int i = 0; i < hops; i++)
            {
                if (!_topology.AreConnected(path[i], path[i + 1]))
                {
                    return double.MaxValue;
                }
                totalQ += _topology.LinkQuality(path[i], path[i + 1]);
            }

            double avgQ = totalQ / hops;
            return hops + (1.0 - avgQ);
        }

        private List<int> GenerateRandomPath(int source, int dest)
        {
            var path = new List<int>();
            var inPath = new HashSet<int>();
            path.Add(source);
            inPath.Add(source);

            int guard = 0;
            while (path.Count > 0 && path[path.Count - 1] != dest && guard++ < 20000)
            {
                int cur = path[path.Count - 1];
                var candidates = _topology.Neighbors(cur).Where(n => !inPath.Contains(n)).ToList();
                if (candidates.Count == 0)
                {
                    inPath.Remove(cur);
                    path.RemoveAt(path.Count - 1);
                }
                else
                {
                    int next = candidates[_rng.Next(candidates.Count)];
                    path.Add(next);
                    inPath.Add(next);
                }
            }

            if (path.Count == 0 || path[path.Count - 1] != dest)
            {
                return _topology.BfsPath(source, dest);
            }
            return path;
        }

        private List<int> Crossover(List<int> w, List<int> leader)
        {
            var wSet = new HashSet<int>();
            for (int i = 1; i < w.Count - 1; i++)
            {
                wSet.Add(w[i]);
            }

            int c = -1;
            for (int i = 1; i < leader.Count - 1; i++)
            {
                if (wSet.Contains(leader[i]))
                {
                    c = leader[i];
                    break;
                }
            }

            if (c == -1)
            {
                return new List<int>(leader);
            }

            int wi = w.IndexOf(c);
            int li = leader.IndexOf(c);

            var result = new List<int>();
            result.AddRange(w.GetRange(0, wi + 1));
            result.AddRange(leader.GetRange(li + 1, leader.Count - li - 1));

            if (!IsValidPath(result, w[0], w[w.Count - 1]))
            {
                return new List<int>(leader);
            }
            return result;
        }

        private List<int> Mutate(List<int> path)
        {
            var result = new List<int>(path);
            if (result.Count <= 3)
            {
                return result;
            }

            var pathSet = new HashSet<int>(result);
            int k = _rng.Next(1, result.Count - 1);
            int prev = result[k - 1];
            int next = result[k + 1];

            var candidates = _topology.Neighbors(prev)
                .Where(n => !pathSet.Contains(n) && _topology.AreConnected(n, next))
                .ToList();

            if (candidates.Count > 0)
            {
                result[k] = candidates[_rng.Next(candidates.Count)];
            }
            return result;
        }

        private bool IsValidPath(List<int> path, int source, int dest)
        {
            if (path == null || path.Count < 2)
            {
                return false;
            }
            if (path[0] != source || path[path.Count - 1] != dest)
            {
                return false;
            }

            var seen = new HashSet<int>();
            foreach (int n in path)
            {
                if (!seen.Add(n))
                {
                    return false;
                }
            }

            for (int i = 0; i < path.Count - 1; i++)
            {
                if (!_topology.AreConnected(path[i], path[i + 1]))
                {
                    return false;
                }
            }
            return true;
        }

        private static int Hops(List<int> path)
        {
            return path.Count - 1;
        }

        private static string FormatPath(List<int> path)
        {
            return string.Join("→", path);
        }
    }
}
