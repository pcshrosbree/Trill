// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.StreamProcessing.Internal;
using Microsoft.StreamProcessing.Sharding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public struct StructWithProperty
    {
        public int P { get; set; }
    }

    public struct GameData
    {
        public int EventType; // 0: start game, 1: kill event, 2: end game
        public int GameId;
        public int UserId;
        public ulong NumKills;
    }

    public struct ThresholdData
    {
        public ulong Threshold;
        public int Medal;
    }

    internal static class StreamableInternal
    {
        /// <summary>
        /// Convert a stream (with a Empty key) to a simple enumerable of the payloads.
        /// </summary>
        /// <typeparam name="TPayload"></typeparam>
        /// <param name="source"></param>
        /// <returns></returns>
        public static IEnumerable<TPayload> ToPayloadEnumerable<TPayload>(this IStreamable<Empty, TPayload> source)
        {
            return source.ToAtemporalObservable().ToEnumerable();
        }

        public static IStreamable<TKey, StructTuple<TPayload, TPayload>> ComputeSignalChangeStream<TKey, TPayload>(this IStreamable<TKey, TPayload> input)
        {
            return
                input.Multicast(xs => xs.ShiftEventLifetime(vs => vs + 1).Join(xs.AlterEventDuration(1), (l, r) => new StructTuple<TPayload, TPayload> { Item1 = l, Item2 = r }));
        }
    }

    [TestClass]
    public class GroupStreamableTestsRow : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public GroupStreamableTestsRow() : base(new ConfigModifier()
            .ForceRowBasedExecution(true)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Group0Row()
        {
            using (var modifier = new ConfigModifier().MapArity(1).ReduceArity(1).Modify())
            {
                // Simple pass through
                var input = Enumerable.Range(0, 20);
                var cached = input
                    .ToObservable();
                var cachedStr = cached
                    .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
                var streamResult = cachedStr
                    .GroupApply(i => i % 2, g => g)
                    .ToPayloadEnumerable()
                    ;

                var a = streamResult.ToArray();

                Assert.IsTrue(input.SequenceEqual(a));
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void Group1Row()
        {
            // Simple grouping: create two groups, one of evens and one of odds
            var input = Enumerable.Range(0, 20);
            var cached = input
                .ToObservable();
            var cachedStr = cached
                .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
            var streamResult = cachedStr
                .GroupApply(i => i % 2, g => g.Count())
                .ToPayloadEnumerable()
                ;

            var a = streamResult.ToArray();
            Assert.IsTrue(a.Length == 2 && a[0] == 10 && a[1] == 10);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group2Row()
        {
            var gameInput = new[]
            {
                StreamEvent.CreateStart(9900, new GameData { EventType = 0, GameId = 10, UserId = 100 }), // start game
                StreamEvent.CreateStart(10000, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10020, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10025, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 30 }),
                StreamEvent.CreateStart(10030, new GameData { EventType = 1, GameId = 10, UserId = 100 }), // end game
                StreamEvent.CreateStart(10040, new GameData { EventType = 2, GameId = 10 })
            }.ToObservable().ToStreamable();

            var thresholdInput = new[]
            {
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 2, Medal = 43 }),
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 10, Medal = 53 }),
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 20, Medal = 63 }),
                StreamEvent.CreateEnd(10010, 9000, new ThresholdData { Threshold = 2, Medal = 43 }),
                StreamEvent.CreateStart(10010, new ThresholdData { Threshold = 3, Medal = 43 }) // at time 10010, we change threshold for medal 43, from 2 to 3
            }.ToObservable().ToStreamable();

            // clip each game event to end at the time of game completion
            var clippedGameInput =
                gameInput.Where(e => e.EventType < 2).ClipEventDuration(gameInput.Where(e => e.EventType == 2), e => e.GameId, e => e.GameId);

            var result =
                clippedGameInput
                .GroupApply(e => new { e.GameId, e.UserId }, str => StreamableInternal.ComputeSignalChangeStream(str.Sum(e => e.NumKills)), (g, c) => new { g.Key.GameId, g.Key.UserId, FromKills = c.Item1, ToKills = c.Item2 }) // count #kills per {game,user} combination
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .ToEnumerable();
            var finalResult = finalResultSequence.First();

            Assert.IsTrue(finalResultSequence.Count() == 1 &&
                finalResult.IsPunctuation && finalResult.SyncTime == StreamEvent.InfinitySyncTime);

            // Result interpretation:
            // 1. we award user 100 with medal 43 at timestamp 10030 (3rd kill)
            // 2. the event ends at 10040 because the game ends at that timestamp (due to clip)
        }

        [TestMethod, TestCategory("Gated")]
        public void Group3Row()
        {
            // Simple grouping: create two groups, one of evens and one of odds
            var input = Enumerable.Range(0, 20);
            var cached = input
                .ToObservable();
            var cachedStr = cached
                .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
            var streamResult = cachedStr
                .GroupApply(i => i % 2, g => g.Count(), (g, p) => new StructWithProperty() { P = (int)p, })
                .ToPayloadEnumerable()
                ;

            var a = streamResult.ToArray();
            Assert.IsTrue(a.Length == 2 && a[0].P == 10 && a[1].P == 10);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group4Row()
        {
            var gameInputEnumerable = new[]
            {
                StreamEvent.CreateStart(9900, new GameData { EventType = 0, GameId = 10, UserId = 100 }), // start game
                StreamEvent.CreateStart(10000, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10020, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10025, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 30 }),
                StreamEvent.CreateStart(10030, new GameData { EventType = 1, GameId = 10, UserId = 100 }), // end game
                StreamEvent.CreateStart(10040, new GameData { EventType = 2, GameId = 10 })
            };
            var gameInput = gameInputEnumerable.ToObservable().ToStreamable();

            var result =
                gameInput
                .Shard(1)
                .Shuffle(e => e.EventType)
                .Unshuffle()
                .Unshard()
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .ToEnumerable()
                ;

            Assert.IsTrue(finalResultSequence.SequenceEqual(gameInputEnumerable));
        }

        [TestMethod, TestCategory("Gated")]
        public void Group5Row()
        {
            var input = Enumerable.Range(0, 20);
            var result = input
                .ToStreamable()
                .Aggregate(a => a.Sum(x => x), a => a.Count(), (s, c) => new { field1 = s + ((int)c) })
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .ToEnumerable()
                .ToArray();
            Assert.IsTrue(result.Length == 1 && result[0].Payload.field1 == 210);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group6Row()
        {
            var inputEnumerable = new[]
            {
                StreamEvent.CreateStart(9900, 100),
                StreamEvent.CreateStart(10000, 200),
                StreamEvent.CreateStart(10020, 300),
                StreamEvent.CreateStart(10025, 400),
                StreamEvent.CreateStart(10030, 500),
                StreamEvent.CreateStart(10040, 600)
            };
            var inputStream = inputEnumerable.ToObservable().ToStreamable();

            var result =
                inputStream
                .Shard(1)
                .Shuffle(e => e)
                .SelectKey((k, p) => new { K = k, P = p })
                .Unshuffle()
                .Unshard()
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .Select(se => StreamEvent.CreateStart(se.StartTime, se.Payload.P))
                .ToEnumerable()
                ;

            Assert.IsTrue(finalResultSequence.SequenceEqual(inputEnumerable));
        }

        [TestMethod, TestCategory("Gated")]
        public void Group7Row()
        {
            var input = Enumerable.Range(0, 100)
                .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), })
                ;
            var stream = input
                .ToStatStreamable();
            var result = stream
                .GroupApply(e => e.field2, str => str.Count(), (g, c) => new StructTuple<string, int> { Item1 = g.Key, Item2 = (int)c, })
                .ToStreamEventObservable().Where(e => e.IsData)
                .Select(e => e.Payload)
                .ToEnumerable()
                .OrderBy(e => e.Item1)
                .ToArray();
            var expected = input
                .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                .ToArray()
                ;
            Assert.IsTrue(expected.SequenceEqual(result));
        }
    }

    [TestClass]
    public class GroupStreamableTestsRowSmallBatch : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public GroupStreamableTestsRowSmallBatch() : base(new ConfigModifier()
            .ForceRowBasedExecution(true)
            .DontFallBackToRowBasedExecution(true)
            .DataBatchSize(100))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Group0RowSmallBatch()
        {
            using (var modifier = new ConfigModifier().MapArity(1).ReduceArity(1).Modify())
            {
                // Simple pass through
                var input = Enumerable.Range(0, 20);
                var cached = input
                    .ToObservable();
                var cachedStr = cached
                    .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
                var streamResult = cachedStr
                    .GroupApply(i => i % 2, g => g)
                    .ToPayloadEnumerable()
                    ;

                var a = streamResult.ToArray();

                Assert.IsTrue(input.SequenceEqual(a));
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void Group1RowSmallBatch()
        {
            // Simple grouping: create two groups, one of evens and one of odds
            var input = Enumerable.Range(0, 20);
            var cached = input
                .ToObservable();
            var cachedStr = cached
                .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
            var streamResult = cachedStr
                .GroupApply(i => i % 2, g => g.Count())
                .ToPayloadEnumerable()
                ;

            var a = streamResult.ToArray();
            Assert.IsTrue(a.Length == 2 && a[0] == 10 && a[1] == 10);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group2RowSmallBatch()
        {
            var gameInput = new[]
            {
                StreamEvent.CreateStart(9900, new GameData { EventType = 0, GameId = 10, UserId = 100 }), // start game
                StreamEvent.CreateStart(10000, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10020, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10025, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 30 }),
                StreamEvent.CreateStart(10030, new GameData { EventType = 1, GameId = 10, UserId = 100 }), // end game
                StreamEvent.CreateStart(10040, new GameData { EventType = 2, GameId = 10 })
            }.ToObservable().ToStreamable();

            var thresholdInput = new[]
            {
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 2, Medal = 43 }),
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 10, Medal = 53 }),
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 20, Medal = 63 }),
                StreamEvent.CreateEnd(10010, 9000, new ThresholdData { Threshold = 2, Medal = 43 }),
                StreamEvent.CreateStart(10010, new ThresholdData { Threshold = 3, Medal = 43 }) // at time 10010, we change threshold for medal 43, from 2 to 3
            }.ToObservable().ToStreamable();

            // clip each game event to end at the time of game completion
            var clippedGameInput =
                gameInput.Where(e => e.EventType < 2).ClipEventDuration(gameInput.Where(e => e.EventType == 2), e => e.GameId, e => e.GameId);

            var result =
                clippedGameInput
                .GroupApply(e => new { e.GameId, e.UserId }, str => StreamableInternal.ComputeSignalChangeStream(str.Sum(e => e.NumKills)), (g, c) => new { g.Key.GameId, g.Key.UserId, FromKills = c.Item1, ToKills = c.Item2 }) // count #kills per {game,user} combination
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .ToEnumerable();
            var finalResult = finalResultSequence.First();

            Assert.IsTrue(finalResultSequence.Count() == 1 &&
                finalResult.IsPunctuation && finalResult.SyncTime == StreamEvent.InfinitySyncTime);

            // Result interpretation:
            // 1. we award user 100 with medal 43 at timestamp 10030 (3rd kill)
            // 2. the event ends at 10040 because the game ends at that timestamp (due to clip)
        }

        [TestMethod, TestCategory("Gated")]
        public void Group3RowSmallBatch()
        {
            // Simple grouping: create two groups, one of evens and one of odds
            var input = Enumerable.Range(0, 20);
            var cached = input
                .ToObservable();
            var cachedStr = cached
                .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
            var streamResult = cachedStr
                .GroupApply(i => i % 2, g => g.Count(), (g, p) => new StructWithProperty() { P = (int)p, })
                .ToPayloadEnumerable()
                ;

            var a = streamResult.ToArray();
            Assert.IsTrue(a.Length == 2 && a[0].P == 10 && a[1].P == 10);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group4RowSmallBatch()
        {
            var gameInputEnumerable = new[]
            {
                StreamEvent.CreateStart(9900, new GameData { EventType = 0, GameId = 10, UserId = 100 }), // start game
                StreamEvent.CreateStart(10000, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10020, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10025, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 30 }),
                StreamEvent.CreateStart(10030, new GameData { EventType = 1, GameId = 10, UserId = 100 }), // end game
                StreamEvent.CreateStart(10040, new GameData { EventType = 2, GameId = 10 })
            };
            var gameInput = gameInputEnumerable.ToObservable().ToStreamable();

            var result =
                gameInput
                .Shard(1)
                .Shuffle(e => e.EventType)
                .Unshuffle()
                .Unshard()
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .ToEnumerable()
                ;

            Assert.IsTrue(finalResultSequence.SequenceEqual(gameInputEnumerable));
        }

        [TestMethod, TestCategory("Gated")]
        public void Group5RowSmallBatch()
        {
            var input = Enumerable.Range(0, 20);
            var result = input
                .ToStreamable()
                .Aggregate(a => a.Sum(x => x), a => a.Count(), (s, c) => new { field1 = s + ((int)c) })
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .ToEnumerable()
                .ToArray();
            Assert.IsTrue(result.Length == 1 && result[0].Payload.field1 == 210);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group6RowSmallBatch()
        {
            var inputEnumerable = new[]
            {
                StreamEvent.CreateStart(9900, 100),
                StreamEvent.CreateStart(10000, 200),
                StreamEvent.CreateStart(10020, 300),
                StreamEvent.CreateStart(10025, 400),
                StreamEvent.CreateStart(10030, 500),
                StreamEvent.CreateStart(10040, 600)
            };
            var inputStream = inputEnumerable.ToObservable().ToStreamable();

            var result =
                inputStream
                .Shard(1)
                .Shuffle(e => e)
                .SelectKey((k, p) => new { K = k, P = p })
                .Unshuffle()
                .Unshard()
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .Select(se => StreamEvent.CreateStart(se.StartTime, se.Payload.P))
                .ToEnumerable()
                ;

            Assert.IsTrue(finalResultSequence.SequenceEqual(inputEnumerable));
        }

        [TestMethod, TestCategory("Gated")]
        public void Group7RowSmallBatch()
        {
            var input = Enumerable.Range(0, 100)
                .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), })
                ;
            var stream = input
                .ToStatStreamable();
            var result = stream
                .GroupApply(e => e.field2, str => str.Count(), (g, c) => new StructTuple<string, int> { Item1 = g.Key, Item2 = (int)c, })
                .ToStreamEventObservable().Where(e => e.IsData)
                .Select(e => e.Payload)
                .ToEnumerable()
                .OrderBy(e => e.Item1)
                .ToArray();
            var expected = input
                .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                .ToArray()
                ;
            Assert.IsTrue(expected.SequenceEqual(result));
        }
    }

    [TestClass]
    public class GroupStreamableTestsColumnar : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public GroupStreamableTestsColumnar() : base(new ConfigModifier()
            .ForceRowBasedExecution(false)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Group0Columnar()
        {
            using (var modifier = new ConfigModifier().MapArity(1).ReduceArity(1).Modify())
            {
                // Simple pass through
                var input = Enumerable.Range(0, 20);
                var cached = input
                    .ToObservable();
                var cachedStr = cached
                    .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
                var streamResult = cachedStr
                    .GroupApply(i => i % 2, g => g)
                    .ToPayloadEnumerable()
                    ;

                var a = streamResult.ToArray();

                Assert.IsTrue(input.SequenceEqual(a));
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void Group1Columnar()
        {
            // Simple grouping: create two groups, one of evens and one of odds
            var input = Enumerable.Range(0, 20);
            var cached = input
                .ToObservable();
            var cachedStr = cached
                .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
            var streamResult = cachedStr
                .GroupApply(i => i % 2, g => g.Count())
                .ToPayloadEnumerable()
                ;

            var a = streamResult.ToArray();
            Assert.IsTrue(a.Length == 2 && a[0] == 10 && a[1] == 10);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group2Columnar()
        {
            var gameInput = new[]
            {
                StreamEvent.CreateStart(9900, new GameData { EventType = 0, GameId = 10, UserId = 100 }), // start game
                StreamEvent.CreateStart(10000, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10020, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10025, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 30 }),
                StreamEvent.CreateStart(10030, new GameData { EventType = 1, GameId = 10, UserId = 100 }), // end game
                StreamEvent.CreateStart(10040, new GameData { EventType = 2, GameId = 10 })
            }.ToObservable().ToStreamable();

            var thresholdInput = new[]
            {
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 2, Medal = 43 }),
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 10, Medal = 53 }),
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 20, Medal = 63 }),
                StreamEvent.CreateEnd(10010, 9000, new ThresholdData { Threshold = 2, Medal = 43 }),
                StreamEvent.CreateStart(10010, new ThresholdData { Threshold = 3, Medal = 43 }) // at time 10010, we change threshold for medal 43, from 2 to 3
            }.ToObservable().ToStreamable();

            // clip each game event to end at the time of game completion
            var clippedGameInput =
                gameInput.Where(e => e.EventType < 2).ClipEventDuration(gameInput.Where(e => e.EventType == 2), e => e.GameId, e => e.GameId);

            var result =
                clippedGameInput
                .GroupApply(e => new { e.GameId, e.UserId }, str => StreamableInternal.ComputeSignalChangeStream(str.Sum(e => e.NumKills)), (g, c) => new { g.Key.GameId, g.Key.UserId, FromKills = c.Item1, ToKills = c.Item2 }) // count #kills per {game,user} combination
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .ToEnumerable();
            var finalResult = finalResultSequence.First();

            Assert.IsTrue(finalResultSequence.Count() == 1 &&
                finalResult.IsPunctuation && finalResult.SyncTime == StreamEvent.InfinitySyncTime);

            // Result interpretation:
            // 1. we award user 100 with medal 43 at timestamp 10030 (3rd kill)
            // 2. the event ends at 10040 because the game ends at that timestamp (due to clip)
        }

        [TestMethod, TestCategory("Gated")]
        public void Group3Columnar()
        {
            // Simple grouping: create two groups, one of evens and one of odds
            var input = Enumerable.Range(0, 20);
            var cached = input
                .ToObservable();
            var cachedStr = cached
                .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
            var streamResult = cachedStr
                .GroupApply(i => i % 2, g => g.Count(), (g, p) => new StructWithProperty() { P = (int)p, })
                .ToPayloadEnumerable()
                ;

            var a = streamResult.ToArray();
            Assert.IsTrue(a.Length == 2 && a[0].P == 10 && a[1].P == 10);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group4Columnar()
        {
            var gameInputEnumerable = new[]
            {
                StreamEvent.CreateStart(9900, new GameData { EventType = 0, GameId = 10, UserId = 100 }), // start game
                StreamEvent.CreateStart(10000, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10020, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10025, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 30 }),
                StreamEvent.CreateStart(10030, new GameData { EventType = 1, GameId = 10, UserId = 100 }), // end game
                StreamEvent.CreateStart(10040, new GameData { EventType = 2, GameId = 10 })
            };
            var gameInput = gameInputEnumerable.ToObservable().ToStreamable();

            var result =
                gameInput
                .Shard(1)
                .Shuffle(e => e.EventType)
                .Unshuffle()
                .Unshard()
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .ToEnumerable()
                ;

            Assert.IsTrue(finalResultSequence.SequenceEqual(gameInputEnumerable));
        }

        [TestMethod, TestCategory("Gated")]
        public void Group5Columnar()
        {
            var input = Enumerable.Range(0, 20);
            var result = input
                .ToStreamable()
                .Aggregate(a => a.Sum(x => x), a => a.Count(), (s, c) => new { field1 = s + ((int)c) })
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .ToEnumerable()
                .ToArray();
            Assert.IsTrue(result.Length == 1 && result[0].Payload.field1 == 210);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group6Columnar()
        {
            var inputEnumerable = new[]
            {
                StreamEvent.CreateStart(9900, 100),
                StreamEvent.CreateStart(10000, 200),
                StreamEvent.CreateStart(10020, 300),
                StreamEvent.CreateStart(10025, 400),
                StreamEvent.CreateStart(10030, 500),
                StreamEvent.CreateStart(10040, 600)
            };
            var inputStream = inputEnumerable.ToObservable().ToStreamable();

            var result =
                inputStream
                .Shard(1)
                .Shuffle(e => e)
                .SelectKey((k, p) => new { K = k, P = p })
                .Unshuffle()
                .Unshard()
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .Select(se => StreamEvent.CreateStart(se.StartTime, se.Payload.P))
                .ToEnumerable()
                ;

            Assert.IsTrue(finalResultSequence.SequenceEqual(inputEnumerable));
        }

        [TestMethod, TestCategory("Gated")]
        public void Group7Columnar()
        {
            var input = Enumerable.Range(0, 100)
                .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), })
                ;
            var stream = input
                .ToStatStreamable();
            var result = stream
                .GroupApply(e => e.field2, str => str.Count(), (g, c) => new StructTuple<string, int> { Item1 = g.Key, Item2 = (int)c, })
                .ToStreamEventObservable().Where(e => e.IsData)
                .Select(e => e.Payload)
                .ToEnumerable()
                .OrderBy(e => e.Item1)
                .ToArray();
            var expected = input
                .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                .ToArray()
                ;
            Assert.IsTrue(expected.SequenceEqual(result));
        }
    }

    [TestClass]
    public class GroupStreamableTestsColumnarSmallBatch : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public GroupStreamableTestsColumnarSmallBatch() : base(new ConfigModifier()
            .ForceRowBasedExecution(false)
            .DontFallBackToRowBasedExecution(true)
            .DataBatchSize(100))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Group0ColumnarSmallBatch()
        {
            using (var modifier = new ConfigModifier().MapArity(1).ReduceArity(1).Modify())
            {
                // Simple pass through
                var input = Enumerable.Range(0, 20);
                var cached = input
                    .ToObservable();
                var cachedStr = cached
                    .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
                var streamResult = cachedStr
                    .GroupApply(i => i % 2, g => g)
                    .ToPayloadEnumerable()
                    ;

                var a = streamResult.ToArray();

                Assert.IsTrue(input.SequenceEqual(a));
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void Group1ColumnarSmallBatch()
        {
            // Simple grouping: create two groups, one of evens and one of odds
            var input = Enumerable.Range(0, 20);
            var cached = input
                .ToObservable();
            var cachedStr = cached
                .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
            var streamResult = cachedStr
                .GroupApply(i => i % 2, g => g.Count())
                .ToPayloadEnumerable()
                ;

            var a = streamResult.ToArray();
            Assert.IsTrue(a.Length == 2 && a[0] == 10 && a[1] == 10);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group2ColumnarSmallBatch()
        {
            var gameInput = new[]
            {
                StreamEvent.CreateStart(9900, new GameData { EventType = 0, GameId = 10, UserId = 100 }), // start game
                StreamEvent.CreateStart(10000, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10020, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10025, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 30 }),
                StreamEvent.CreateStart(10030, new GameData { EventType = 1, GameId = 10, UserId = 100 }), // end game
                StreamEvent.CreateStart(10040, new GameData { EventType = 2, GameId = 10 })
            }.ToObservable().ToStreamable();

            var thresholdInput = new[]
            {
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 2, Medal = 43 }),
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 10, Medal = 53 }),
                StreamEvent.CreateStart(9000, new ThresholdData { Threshold = 20, Medal = 63 }),
                StreamEvent.CreateEnd(10010, 9000, new ThresholdData { Threshold = 2, Medal = 43 }),
                StreamEvent.CreateStart(10010, new ThresholdData { Threshold = 3, Medal = 43 }) // at time 10010, we change threshold for medal 43, from 2 to 3
            }.ToObservable().ToStreamable();

            // clip each game event to end at the time of game completion
            var clippedGameInput =
                gameInput.Where(e => e.EventType < 2).ClipEventDuration(gameInput.Where(e => e.EventType == 2), e => e.GameId, e => e.GameId);

            var result =
                clippedGameInput
                .GroupApply(e => new { e.GameId, e.UserId }, str => StreamableInternal.ComputeSignalChangeStream(str.Sum(e => e.NumKills)), (g, c) => new { g.Key.GameId, g.Key.UserId, FromKills = c.Item1, ToKills = c.Item2 }) // count #kills per {game,user} combination
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .ToEnumerable();
            var finalResult = finalResultSequence.First();

            Assert.IsTrue(finalResultSequence.Count() == 1 &&
                finalResult.IsPunctuation && finalResult.SyncTime == StreamEvent.InfinitySyncTime);

            // Result interpretation:
            // 1. we award user 100 with medal 43 at timestamp 10030 (3rd kill)
            // 2. the event ends at 10040 because the game ends at that timestamp (due to clip)
        }

        [TestMethod, TestCategory("Gated")]
        public void Group3ColumnarSmallBatch()
        {
            // Simple grouping: create two groups, one of evens and one of odds
            var input = Enumerable.Range(0, 20);
            var cached = input
                .ToObservable();
            var cachedStr = cached
                .ToTemporalStreamable(s => 0, s => StreamEvent.InfinitySyncTime);
            var streamResult = cachedStr
                .GroupApply(i => i % 2, g => g.Count(), (g, p) => new StructWithProperty() { P = (int)p, })
                .ToPayloadEnumerable()
                ;

            var a = streamResult.ToArray();
            Assert.IsTrue(a.Length == 2 && a[0].P == 10 && a[1].P == 10);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group4ColumnarSmallBatch()
        {
            var gameInputEnumerable = new[]
            {
                StreamEvent.CreateStart(9900, new GameData { EventType = 0, GameId = 10, UserId = 100 }), // start game
                StreamEvent.CreateStart(10000, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10020, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 1 }),
                StreamEvent.CreateStart(10025, new GameData { EventType = 1, GameId = 10, UserId = 100, NumKills = 30 }),
                StreamEvent.CreateStart(10030, new GameData { EventType = 1, GameId = 10, UserId = 100 }), // end game
                StreamEvent.CreateStart(10040, new GameData { EventType = 2, GameId = 10 })
            };
            var gameInput = gameInputEnumerable.ToObservable().ToStreamable();

            var result =
                gameInput
                .Shard(1)
                .Shuffle(e => e.EventType)
                .Unshuffle()
                .Unshard()
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .ToEnumerable()
                ;

            Assert.IsTrue(finalResultSequence.SequenceEqual(gameInputEnumerable));
        }

        [TestMethod, TestCategory("Gated")]
        public void Group5ColumnarSmallBatch()
        {
            var input = Enumerable.Range(0, 20);
            var result = input
                .ToStreamable()
                .Aggregate(a => a.Sum(x => x), a => a.Count(), (s, c) => new { field1 = s + ((int)c) })
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .ToEnumerable()
                .ToArray();
            Assert.IsTrue(result.Length == 1 && result[0].Payload.field1 == 210);
        }

        [TestMethod, TestCategory("Gated")]
        public void Group6ColumnarSmallBatch()
        {
            var inputEnumerable = new[]
            {
                StreamEvent.CreateStart(9900, 100),
                StreamEvent.CreateStart(10000, 200),
                StreamEvent.CreateStart(10020, 300),
                StreamEvent.CreateStart(10025, 400),
                StreamEvent.CreateStart(10030, 500),
                StreamEvent.CreateStart(10040, 600)
            };
            var inputStream = inputEnumerable.ToObservable().ToStreamable();

            var result =
                inputStream
                .Shard(1)
                .Shuffle(e => e)
                .SelectKey((k, p) => new { K = k, P = p })
                .Unshuffle()
                .Unshard()
                ;

            var finalResultSequence = result
                .ToStreamEventObservable()
                .Where(se => se.IsData)
                .Select(se => StreamEvent.CreateStart(se.StartTime, se.Payload.P))
                .ToEnumerable()
                ;

            Assert.IsTrue(finalResultSequence.SequenceEqual(inputEnumerable));
        }

        [TestMethod, TestCategory("Gated")]
        public void Group7ColumnarSmallBatch()
        {
            var input = Enumerable.Range(0, 100)
                .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), })
                ;
            var stream = input
                .ToStatStreamable();
            var result = stream
                .GroupApply(e => e.field2, str => str.Count(), (g, c) => new StructTuple<string, int> { Item1 = g.Key, Item2 = (int)c, })
                .ToStreamEventObservable().Where(e => e.IsData)
                .Select(e => e.Payload)
                .ToEnumerable()
                .OrderBy(e => e.Item1)
                .ToArray();
            var expected = input
                .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                .ToArray()
                ;
            Assert.IsTrue(expected.SequenceEqual(result));
        }
    }

    // A Group key selector that uses a class payload whole must see null for a row whose payload is null, as in row
    // mode. Each query groups B = 3 at time 1, a null payload at 2 and B = 5 at 3, as points, with one reduce branch,
    // and counts each group: the result is key * 10 + count.
    public abstract class GroupNullClassPayloadTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal GroupNullClassPayloadTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict).MapArity(1).ReduceArity(1)) { }

        [TestMethod, TestCategory("Gated")]
        public void KeySeesTheNullRow()
            => Assert.AreEqual(
                "1+:11, 2+:1, end 1-2:11, 3+:11, end 2-3:1, end 3-4:11",
                NullPayloadRows.Show(NullPayloadRows.Points(NullPayloadRows.Classes(true)).GroupApply(p => p == null ? 0 : 1, g => g.Count(), (k, c) => (k.Key * 10) + (int)c)));

        // Controls: the same class without the null row, and a struct payload whose second row has default values.
        [TestMethod, TestCategory("Gated")]
        public void KeyWithoutNulls()
            => Assert.AreEqual(
                "1+:11, end 1-2:11, 3+:11, end 3-4:11",
                NullPayloadRows.Show(NullPayloadRows.Points(NullPayloadRows.Classes(false)).GroupApply(p => p == null ? 0 : 1, g => g.Count(), (k, c) => (k.Key * 10) + (int)c)));

        [TestMethod, TestCategory("Gated")]
        public void StructKeySeesTheDefaultRow()
            => Assert.AreEqual(
                "1+:11, 2+:1, end 1-2:11, 3+:11, end 2-3:1, end 3-4:11",
                NullPayloadRows.Show(NullPayloadRows.Points(NullPayloadRows.Structs()).GroupApply(p => p.Equals(new WholePayloadStruct()) ? 0 : 1, g => g.Count(), (k, c) => (k.Key * 10) + (int)c)));

        // A group made by ReKey is not nested, and a key that reads a member of a call on the payload takes the other
        // path for a key type that is not anonymous. The key becomes the payload: OrMarker gives B = -1 for null.
        [TestMethod, TestCategory("Gated")]
        public void NonNestedMemberOfCallKeySeesTheNullRow()
            => Assert.AreEqual("1-2:3, 2-3:-1, 3-4:5", NonNested(NullPayloadRows.Classes(true)));

        [TestMethod, TestCategory("Gated")]
        public void NonNestedMemberOfCallKeyWithoutNulls()
            => Assert.AreEqual("1-2:3, 3-4:5", NonNested(NullPayloadRows.Classes(false)));

        private static string NonNested(StreamEvent<WholePayloadClass>[] events)
            => NullPayloadRows.Show(NullPayloadRows.Points(events).Shard(1).ReKey(p => NullPayloadKeys.OrMarker(p).B).SelectKey((k, p) => k).ReKey(k => Empty.Default).Unshard());
    }

    [TestClass]
    public class GroupNullClassPayloadTestsRow : GroupNullClassPayloadTestsBase
    {
        public GroupNullClassPayloadTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class GroupNullClassPayloadTestsColumnar : GroupNullClassPayloadTestsBase
    {
        public GroupNullClassPayloadTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class GroupNullClassPayloadTestsColumnarStrict : GroupNullClassPayloadTestsBase
    {
        public GroupNullClassPayloadTestsColumnarStrict() : base(true, true) { }
    }

    // Called from generated code, so public. Sealed, not static: StyleCop puts static classes first (SA1204).
    public sealed class NullPayloadKeys
    {
        // The payload, or a marker with B = -1 for a null payload.
        public static WholePayloadClass OrMarker(WholePayloadClass p) => p ?? new WholePayloadClass { B = -1 };
    }

    // The inputs and the output form of the tests of a null class payload in Group, Shuffle, GroupAggregate and Detect.
    internal static class NullPayloadRows
    {
        // B = 3 at time 1, a null payload at 2 (left out without nulls) and B = 5 at 3, as points.
        public static StreamEvent<WholePayloadClass>[] Classes(bool withNull)
            => withNull
                ? new[] { StreamEvent.CreatePoint(1, Class(3)), StreamEvent.CreatePoint(2, (WholePayloadClass)null), StreamEvent.CreatePoint(3, Class(5)) }
                : new[] { StreamEvent.CreatePoint(1, Class(3)), StreamEvent.CreatePoint(3, Class(5)) };

        // As Classes(true), with a struct whose second row has default values.
        public static StreamEvent<WholePayloadStruct>[] Structs()
            => new[]
            {
                StreamEvent.CreatePoint(1, new WholePayloadStruct { A = 1, B = 3 }),
                StreamEvent.CreatePoint(2, default(WholePayloadStruct)),
                StreamEvent.CreatePoint(3, new WholePayloadStruct { A = 1, B = 5 }),
            };

        // The events as given. The Union keeps the next operator out of the ingress.
        public static IStreamable<Empty, T> Points<T>(StreamEvent<T>[] events)
            => events.ToObservable().ToStreamable()
                .Union(System.Array.Empty<StreamEvent<T>>().ToObservable().ToStreamable());

        // The events as start edges at their start times that never end, which the stream's properties say.
        public static IStreamable<Empty, T> Starts<T>(StreamEvent<T>[] events)
            => events.Select(e => StreamEvent.CreateStart(e.StartTime, e.Payload)).ToObservable().ToStreamable()
                .Union(System.Array.Empty<StreamEvent<T>>().ToObservable().ToStreamable())
                .SetProperty().IsConstantDuration(true, StreamEvent.InfinitySyncTime);

        // Each data event as S+:v (start edge), end S-E:v (end edge) or S-E:v (interval), by sync time, then text.
        public static string Show(IStreamable<Empty, int> query)
            => string.Join(", ", query.ToStreamEventObservable().ToEnumerable().Where(e => e.IsData)
                .Select(e => new { Sync = e.Kind == StreamEventKind.End ? e.EndTime : e.StartTime, Text = Text(e) })
                .OrderBy(e => e.Sync).ThenBy(e => e.Text, System.StringComparer.Ordinal).Select(e => e.Text));

        private static string Text(StreamEvent<int> e)
        {
            var value = e.Payload.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return e.Kind == StreamEventKind.Start ? e.StartTime + "+:" + value
                : e.Kind == StreamEventKind.End ? "end " + e.StartTime + "-" + e.EndTime + ":" + value
                : e.StartTime + "-" + e.EndTime + ":" + value;
        }

        private static WholePayloadClass Class(int b) => new WholePayloadClass { A = 1, B = b, Name = "n" + b };
    }
}
