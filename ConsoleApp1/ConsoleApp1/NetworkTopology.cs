using System;
using System.Collections.Generic;

namespace ConsoleApp1
{
    internal class NetworkTopology
    {
        private readonly int _nodeCount;
        private readonly double _commRadius;
        private readonly double _areaSize;
        private readonly int _sourceId;
        private readonly int _destId;
        private readonly Random _rng = new Random();

        public Node[] Nodes { get; private set; }
        private bool[,] _adj;
        private List<int>[] _neighbors;

        public NetworkTopology(int nodeCount, double commRadius, double areaSize, int sourceId, int destId)
        {
            _nodeCount = nodeCount;
            _commRadius = commRadius;
            _areaSize = areaSize;
            _sourceId = sourceId;
            _destId = destId;

            Nodes = new Node[nodeCount];
            _neighbors = new List<int>[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                _neighbors[i] = new List<int>();
            }
            _adj = new bool[nodeCount, nodeCount];
        }

        public void Initialize()
        {
            for (int i = 0; i < _nodeCount; i++)
            {
                Nodes[i] = new Node(i, 0, 0);
            }
            PlaceNodes();
            RebuildEdges();
            EnsureReachable();
        }

        public void Regenerate()
        {
            PlaceNodes();
            RebuildEdges();
            EnsureReachable();
        }

        private void PlaceNodes()
        {
            double margin = 5.0;
            Nodes[_sourceId].X = margin;
            Nodes[_sourceId].Y = _areaSize / 2.0;
            Nodes[_destId].X = _areaSize - margin;
            Nodes[_destId].Y = _areaSize / 2.0;

            for (int i = 0; i < _nodeCount; i++)
            {
                if (i == _sourceId || i == _destId)
                {
                    continue;
                }
                Nodes[i].X = margin + _rng.NextDouble() * (_areaSize - 2.0 * margin);
                Nodes[i].Y = margin + _rng.NextDouble() * (_areaSize - 2.0 * margin);
            }
        }

        private void EnsureReachable()
        {
            int guard = 0;
            while (!IsReachable(_sourceId, _destId) && guard < 500)
            {
                PlaceNodes();
                RebuildEdges();
                guard++;
            }
        }

        private void RebuildEdges()
        {
            _adj = new bool[_nodeCount, _nodeCount];
            for (int i = 0; i < _nodeCount; i++)
            {
                _neighbors[i].Clear();
                for (int j = 0; j < _nodeCount; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }
                    if (Distance(i, j) <= _commRadius)
                    {
                        _adj[i, j] = true;
                        _neighbors[i].Add(j);
                    }
                }
            }
        }

        public double Distance(int u, int v)
        {
            double dx = Nodes[u].X - Nodes[v].X;
            double dy = Nodes[u].Y - Nodes[v].Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        public bool AreConnected(int u, int v)
        {
            return _adj[u, v];
        }

        public List<int> Neighbors(int u)
        {
            return _neighbors[u];
        }

        public double LinkQuality(int u, int v)
        {
            return 1.0 - Distance(u, v) / _commRadius;
        }

        public bool IsReachable(int s, int d)
        {
            var visited = new bool[_nodeCount];
            var queue = new Queue<int>();
            queue.Enqueue(s);
            visited[s] = true;

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                if (cur == d)
                {
                    return true;
                }
                foreach (int n in _neighbors[cur])
                {
                    if (!visited[n])
                    {
                        visited[n] = true;
                        queue.Enqueue(n);
                    }
                }
            }
            return false;
        }

        public int ShortestHops(int s, int d)
        {
            var dist = new int[_nodeCount];
            for (int i = 0; i < _nodeCount; i++)
            {
                dist[i] = -1;
            }

            var queue = new Queue<int>();
            queue.Enqueue(s);
            dist[s] = 0;

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                if (cur == d)
                {
                    return dist[cur];
                }
                foreach (int n in _neighbors[cur])
                {
                    if (dist[n] == -1)
                    {
                        dist[n] = dist[cur] + 1;
                        queue.Enqueue(n);
                    }
                }
            }
            return -1;
        }

        public List<int> BfsPath(int s, int d)
        {
            var parent = new int[_nodeCount];
            var visited = new bool[_nodeCount];
            for (int i = 0; i < _nodeCount; i++)
            {
                parent[i] = -1;
            }

            var queue = new Queue<int>();
            queue.Enqueue(s);
            visited[s] = true;

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                if (cur == d)
                {
                    break;
                }
                foreach (int n in _neighbors[cur])
                {
                    if (!visited[n])
                    {
                        visited[n] = true;
                        parent[n] = cur;
                        queue.Enqueue(n);
                    }
                }
            }

            if (!visited[d])
            {
                return new List<int> { s, d };
            }

            var path = new List<int>();
            for (int at = d; at != -1; at = parent[at])
            {
                path.Add(at);
            }
            path.Reverse();
            return path;
        }

        public void Print(string header)
        {
            Console.WriteLine();
            Console.WriteLine(header);
            Console.WriteLine("Координаты узлов (радиус связи R = " + _commRadius + "):");
            for (int i = 0; i < _nodeCount; i++)
            {
                Console.WriteLine("  Узел" + i + "(" + Nodes[i].X.ToString("0.##") + ", " + Nodes[i].Y.ToString("0.##") + ")");
            }

            Console.WriteLine("Матрица смежности:");
            Console.Write("      ");
            for (int j = 0; j < _nodeCount; j++)
            {
                Console.Write(j + " ");
            }
            Console.WriteLine();

            for (int i = 0; i < _nodeCount; i++)
            {
                Console.Write("  " + i + ": ");
                for (int j = 0; j < _nodeCount; j++)
                {
                    Console.Write((_adj[i, j] ? "1" : ".") + " ");
                }
                Console.WriteLine();
            }

            Console.WriteLine("Связность " + _sourceId + " → " + _destId + ": " + (IsReachable(_sourceId, _destId) ? "OK" : "НЕТ"));
            Console.WriteLine("Кратчайший путь (hops): " + ShortestHops(_sourceId, _destId));
        }
    }
}
