using System;
using System.Collections.Generic;
using System.Messaging;
using System.Text;
using System.Threading;

namespace ConsoleApp1
{
    internal class Program
    {
        private class StepResult
        {
            public int Step;
            public int TopologyNumber;
            public string Route;
            public int Hops;
            public int Iterations;
            public double Fitness;
        }

        private static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            PrintHeader();

            var transport = new MsmqTransport();
            try
            {
                transport.Initialize(Config.NodeCount);
            }
            catch (MessageQueueException)
            {
                Console.WriteLine();
                Console.WriteLine("[ОШИБКА] Не удалось инициализировать MSMQ.");
                Console.WriteLine("Убедитесь, что включён компонент Windows «Message Queuing (MSMQ) Server»:");
                Console.WriteLine("  Панель управления → Программы → Включение/отключение компонентов Windows →");
                Console.WriteLine("  Microsoft Message Queue (MSMQ) Server.");
                return;
            }

            var topology = new NetworkTopology(Config.NodeCount, Config.CommRadius, Config.AreaSize, Config.SourceId, Config.DestId);
            topology.Initialize();
            topology.Print("[ТОПОЛОГИЯ #1] Начальная топология");

            var threads = new List<Thread>();
            for (int i = 0; i < Config.NodeCount; i++)
            {
                Node node = topology.Nodes[i];
                var t = new Thread(() => node.Run(transport));
                t.IsBackground = true;
                threads.Add(t);
            }

            transport.Start();
            foreach (var t in threads)
            {
                t.Start();
            }

            var results = new List<StepResult>();

            for (int step = 1; step <= Config.TotalSteps; step++)
            {
                int topoNumber = (step - 1) / Config.TopologyRegenPeriod + 1;

                if (step > 1 && (step - 1) % Config.TopologyRegenPeriod == 0)
                {
                    topology.Regenerate();
                    topology.Print("[ТОПОЛОГИЯ #" + topoNumber + "] ТОПОЛОГИЯ ИЗМЕНИЛАСЬ (после " + (step - 1) + " шагов)");
                }

                Console.WriteLine();
                Console.WriteLine("----------------------------- ШАГ " + step + " -----------------------------");

                RouteResult route = RouteDiscovery.FindRoute(topology, Config.SourceId, Config.DestId);

                Console.WriteLine();
                Console.WriteLine("[МАРШРУТ] " + string.Join(" → ", route.Path) + "      hops = " + route.Hops +
                    "      фитнес = " + route.Fitness.ToString("0.000"));
                Console.WriteLine();

                DeliverMessage(transport, route.Path, Config.SourceId, Config.DestId);

                results.Add(new StepResult
                {
                    Step = step,
                    TopologyNumber = topoNumber,
                    Route = string.Join(" → ", route.Path),
                    Hops = route.Hops,
                    Iterations = route.Iterations,
                    Fitness = route.Fitness
                });
            }

            transport.Stop();
            foreach (var t in threads)
            {
                t.Join();
            }
            transport.Cleanup();

            PrintSummary(results);
        }

        private static void DeliverMessage(MsmqTransport transport, List<int> route, int source, int dest)
        {
            transport.ResetDelivery();

            var payload = new MessagePayload
            {
                FromId = source,
                ToId = dest,
                Route = new List<int>(route),
                Text = "Сообщение, переданное по маршруту, найденному алгоритмом GWO",
                HopCount = 0,
                SentAt = DateTime.Now
            };

            int next = route[1];
            Console.WriteLine("[DATA] Узел" + source + " отправил сообщение → Узел" + next);
            transport.Send(next, payload);

            if (transport.WaitDelivery(TimeSpan.FromSeconds(10)))
            {
                // Доставка подтверждена получателем (вывод уже сделан в Node.HandleMessage).
            }
            else
            {
                Console.WriteLine("[DATA] ВНИМАНИЕ: подтверждение доставки не получено за отведённое время.");
            }
        }

        private static void PrintHeader()
        {
            Console.WriteLine("================= MANET: GWO-маршрутизация (7 узлов) =================");
            Console.WriteLine("Транспорт: MSMQ (System.Messaging).  Источник: Узел 0,  Получатель: Узел 6");
            Console.WriteLine();
        }

        private static void PrintSummary(List<StepResult> results)
        {
            Console.WriteLine();
            Console.WriteLine("=========================================================================");
            Console.WriteLine("ИТОГОВАЯ СВОДКА");
            Console.WriteLine("  Шаг  |  Топология  |  Маршрут                    |  hops  |  Итераций  |  Фитнес");
            foreach (var r in results)
            {
                string route = r.Route.Length > 24 ? r.Route : r.Route.PadRight(24);
                Console.WriteLine(
                    "   " + r.Step.ToString().PadRight(3) +
                    "  |     T" + r.TopologyNumber + "      |  " + route +
                    "  |   " + r.Hops + "    |     " + r.Iterations.ToString().PadRight(5) +
                    "   |  " + r.Fitness.ToString("0.000"));
            }
            Console.WriteLine("=========================================================================");
        }
    }
}
