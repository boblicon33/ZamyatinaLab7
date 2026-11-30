using System;

namespace ConsoleApp1
{
    internal class Node
    {
        public int Id { get; }
        public double X { get; set; }
        public double Y { get; set; }

        public Node(int id, double x, double y)
        {
            Id = id;
            X = x;
            Y = y;
        }

        public string Label
        {
            get { return "Узел" + Id; }
        }

        public void Run(MsmqTransport transport)
        {
            while (transport.Running)
            {
                MessagePayload msg = transport.TryReceive(Id, TimeSpan.FromSeconds(1));
                if (msg != null)
                {
                    HandleMessage(transport, msg);
                }
            }
        }

        private void HandleMessage(MsmqTransport transport, MessagePayload msg)
        {
            int idx = msg.Route.IndexOf(Id);
            if (idx < 0)
            {
                return;
            }

            msg.HopCount++;

            if (idx == msg.Route.Count - 1)
            {
                Console.WriteLine("[DATA] " + Label + " получил сообщение. ИТОГ: hops = " + msg.HopCount);
                Console.WriteLine("[DATA] Текст сообщения: \"" + msg.Text + "\"");
                transport.SignalDelivery();
            }
            else
            {
                int next = msg.Route[idx + 1];
                Console.WriteLine("[DATA] " + Label + " получил, пересылает → Узел" + next);
                transport.Send(next, msg);
            }
        }
    }
}
