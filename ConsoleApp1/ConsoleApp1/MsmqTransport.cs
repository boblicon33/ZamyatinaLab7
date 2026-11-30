using System;
using System.Messaging;
using System.Threading;

namespace ConsoleApp1
{
    internal class MsmqTransport
    {
        private readonly XmlMessageFormatter _formatter =
            new XmlMessageFormatter(new[] { typeof(MessagePayload) });

        private volatile bool _running;
        private readonly ManualResetEventSlim _deliveryDone = new ManualResetEventSlim(false);

        public bool Running
        {
            get { return _running; }
        }

        public void Initialize(int nodeCount)
        {
            for (int i = 0; i < nodeCount; i++)
            {
                string path = QueuePath(i);
                if (MessageQueue.Exists(path))
                {
                    MessageQueue.Delete(path);
                }
                using (MessageQueue.Create(path))
                {
                }
            }
            Console.WriteLine("[ИНИЦИАЛИЗАЦИЯ] Созданы очереди MSMQ: manet_node0 ... manet_node" + (nodeCount - 1));
        }

        public void Cleanup()
        {
            for (int i = 0; i < Config.NodeCount; i++)
            {
                string path = QueuePath(i);
                if (MessageQueue.Exists(path))
                {
                    MessageQueue.Delete(path);
                }
            }
            Console.WriteLine("[ОЧИСТКА] Очереди MSMQ удалены.");
        }

        public string QueuePath(int id)
        {
            return Config.QueuePrefix + id;
        }

        public void Start()
        {
            _running = true;
        }

        public void Stop()
        {
            _running = false;
        }

        public void ResetDelivery()
        {
            _deliveryDone.Reset();
        }

        public void SignalDelivery()
        {
            _deliveryDone.Set();
        }

        public bool WaitDelivery(TimeSpan timeout)
        {
            return _deliveryDone.Wait(timeout);
        }

        public void Send(int toId, MessagePayload payload)
        {
            using (var q = new MessageQueue(QueuePath(toId)))
            {
                q.Formatter = _formatter;
                q.Send(payload);
            }
        }

        public MessagePayload TryReceive(int id, TimeSpan timeout)
        {
            try
            {
                using (var q = new MessageQueue(QueuePath(id)))
                {
                    q.Formatter = _formatter;
                    Message m = q.Receive(timeout);
                    return (MessagePayload)m.Body;
                }
            }
            catch (MessageQueueException ex)
            {
                if (ex.MessageQueueErrorCode == MessageQueueErrorCode.IOTimeout)
                {
                    return null;
                }
                throw;
            }
        }
    }
}
