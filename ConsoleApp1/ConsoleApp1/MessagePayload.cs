using System;
using System.Collections.Generic;

namespace ConsoleApp1
{
    [Serializable]
    public class MessagePayload
    {
        public int FromId { get; set; }
        public int ToId { get; set; }
        public List<int> Route { get; set; }
        public string Text { get; set; }
        public int HopCount { get; set; }
        public DateTime SentAt { get; set; }

        public MessagePayload()
        {
        }
    }
}
