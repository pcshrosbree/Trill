// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Runtime.Serialization;
using System.Threading.Tasks;

namespace SimpleTesting
{
    internal class Program
    {
        // Some tests start this assembly again as a child process, with a flag naming what to run; otherwise the
        // assembly runs its tests through the entry point that Microsoft.Testing.Platform generates.
        public static Task<int> Main(string[] args)
        {
            if (args.Length > 0 && args[0] == SchedulerErrorChild.Flag)
            {
                SchedulerErrorChild.RunChild(args);
                return Task.FromResult(0);
            }

            if (args.Length > 0 && args[0] == TupleKeyCycleChild.Flag)
            {
                TupleKeyCycleChild.RunChild(args);
                return Task.FromResult(0);
            }

            if (args.Length > 0 && args[0] == KeyedOutputOracleChild.Flag)
            {
                KeyedOutputOracleChild.RunChild(args);
                return Task.FromResult(0);
            }

            return MicrosoftTestingPlatformApplication.RunAsync(args);
        }
    }

    [DataContract]
    public struct StreamScope_InputEvent0
    {
        [DataMember]
        public DateTime OutputTs;
        [DataMember]
        public int DelayInMilliseconds;
        [DataMember]
        public DateTime Ts;
        [DataMember]
        public string UserId;
        [DataMember]
        public int Duration;
    }

    [DataContract]
    public struct StreamScope_OutputEvent0
    {
        [DataMember]
        public long Cnt;
        [DataMember]
        public int MinDuration;
        [DataMember]
        public int MaxDuration;
        [DataMember]
        public double? AvgDuration;
        [DataMember]
        public DateTime OutputTs;
        [DataMember]
        public int DelayInMilliseconds;
        [DataMember]
        public string UserId;
    }
}