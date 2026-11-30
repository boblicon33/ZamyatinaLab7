using System;

namespace ConsoleApp1
{
    internal static class Config
    {
        public const int NodeCount = 7;
        public const int SourceId = 0;
        public const int DestId = 6;

        public const double CommRadius = 40.0;
        public const double AreaSize = 100.0;

        public const int WolfCount = 18;
        public const int MaxIterations = 25;
        public const int StagnationLimit = 5;
        public const double MutationProbability = 0.3;

        public const int TotalSteps = 6;
        public const int TopologyRegenPeriod = 3;

        public const string QueuePrefix = @".\private$\manet_node";
    }
}
