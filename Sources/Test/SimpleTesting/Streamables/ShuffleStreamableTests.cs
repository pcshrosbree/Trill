// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System.Linq;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.StreamProcessing.Internal;
using Microsoft.StreamProcessing.Sharding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    [TestClass]
    public class ShuffleStreamableTestsRow : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public ShuffleStreamableTestsRow() : base(new ConfigModifier()
            .ForceRowBasedExecution(true)
            .DontFallBackToRowBasedExecution(true)
            .MapArity(1)
            .ReduceArity(1))
        { }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable1Row()
        {
            using (var modifier = new ConfigModifier().DefaultScheduler(StreamScheduler.OwnedThreads(2)).Modify())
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

                // clip each game event to end at the time of game completion
                var clippedGameInput =
                    gameInput.Where(e => e.EventType < 2).ClipEventDuration(gameInput.Where(e => e.EventType == 2), e => e.GameId, e => e.GameId);

                var result =
                    clippedGameInput
                    .GroupApply(
                        e => new { e.GameId, e.UserId },
                        str => StreamableInternal.ComputeSignalChangeStream(str.Sum(e => e.NumKills)),
                        (g, c) => new { g.Key.GameId, g.Key.UserId, FromKills = c.Item1, ToKills = c.Item2 }) // count #kills per {game,user} combination
                    ;

                var finalResultSequence = result
                    .ToStreamEventObservable()
                    .ToEnumerable()
                    .ToList();
                var finalResult = finalResultSequence.First();

                Assert.IsTrue(finalResultSequence.Count() == 1 &&
                    finalResult.IsPunctuation && finalResult.SyncTime == StreamEvent.InfinitySyncTime);
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable2Row()
        {
            var input = Enumerable.Range(0, 10000000)
                .ToStatStreamable();
            var result = input.GroupApply(e => e % 1000, str => str.Count(), (g, c) => new StructTuple<long, ulong> { Item1 = g.Key, Item2 = c });
            var finalResultSequence = result
                .ToStreamEventObservable().Where(e => e.IsData)
                .ToEnumerable();
            var ct = finalResultSequence.Count();
            Assert.IsTrue(ct == 249000);
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable3Row()
        {
            using (var modifier = new ConfigModifier()
                .DefaultScheduler(StreamScheduler.OwnedThreads(2))
                .Modify())
            {
                var input = Enumerable.Range(0, 100)
                    .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), });
                var stream = input.ToStatStreamable();
                var result = stream
                    .GroupApply(e => e.field2, str => str.Count(), (g, c) => new StructTuple<string, int> { Item1 = g.Key, Item2 = (int)c, })
                    .ToAtemporalObservable()
                    .ToEnumerable()
                    .OrderBy(e => e.Item1)
                    .ToArray();
                var expected = input
                    .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                    .ToArray();
                if (!expected.SequenceEqual(result))
                {
                    string message = $"Did not receive expected results! Expected:{System.Environment.NewLine}";
                    foreach (var expectedEvent in expected)
                    {
                        message += $"{expectedEvent}{System.Environment.NewLine}";
                    }

                    message += $"{System.Environment.NewLine}Actual:{System.Environment.NewLine}";
                    foreach (var actualEvent in result)
                    {
                        message += $"{actualEvent}{System.Environment.NewLine}";
                    }

                    Assert.IsTrue(false, message);
                }
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable4Row()
        {
            var input = Enumerable.Range(0, 100)
                .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), });

            var stream = input.ToStatStreamable();
            var result = stream
                .Shard(2)
                .ReKey(e => e.field2)
                .ReDistribute()
                .Query(str => str.Count())
                .SelectKey((g, c) => new StructTuple<string, int> { Item1 = g, Item2 = (int)c, })
                .Unshuffle()
                .Unshard()
                .ToAtemporalObservable()
                .ToEnumerable()
                .OrderBy(e => e.Item1)
                .ToArray();
            var ct = result.Length;
            var expected = input
                .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                .ToArray();

            Assert.IsTrue(expected.SequenceEqual(result));

            // TODO: this test has an intermittent memory leak only in the lab. Temporarily disable until this can be debugged.
            MemoryManager.Free(true);
        }
    }

    [TestClass]
    public class ShuffleStreamableTestsRowSmallBatch : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public ShuffleStreamableTestsRowSmallBatch() : base(new ConfigModifier()
            .ForceRowBasedExecution(true)
            .DontFallBackToRowBasedExecution(true)
            .DataBatchSize(100)
            .MapArity(1)
            .ReduceArity(1))
        { }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable1RowSmallBatch()
        {
            using (var modifier = new ConfigModifier().DefaultScheduler(StreamScheduler.OwnedThreads(2)).Modify())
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

                // clip each game event to end at the time of game completion
                var clippedGameInput =
                    gameInput.Where(e => e.EventType < 2).ClipEventDuration(gameInput.Where(e => e.EventType == 2), e => e.GameId, e => e.GameId);

                var result =
                    clippedGameInput
                    .GroupApply(
                        e => new { e.GameId, e.UserId },
                        str => StreamableInternal.ComputeSignalChangeStream(str.Sum(e => e.NumKills)),
                        (g, c) => new { g.Key.GameId, g.Key.UserId, FromKills = c.Item1, ToKills = c.Item2 }) // count #kills per {game,user} combination
                    ;

                var finalResultSequence = result
                    .ToStreamEventObservable()
                    .ToEnumerable()
                    .ToList();
                var finalResult = finalResultSequence.First();

                Assert.IsTrue(finalResultSequence.Count() == 1 &&
                    finalResult.IsPunctuation && finalResult.SyncTime == StreamEvent.InfinitySyncTime);
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable2RowSmallBatch()
        {
            var input = Enumerable.Range(0, 10000000)
                .ToStatStreamable();
            var result = input.GroupApply(e => e % 1000, str => str.Count(), (g, c) => new StructTuple<long, ulong> { Item1 = g.Key, Item2 = c });
            var finalResultSequence = result
                .ToStreamEventObservable().Where(e => e.IsData)
                .ToEnumerable();
            var ct = finalResultSequence.Count();
            Assert.IsTrue(ct == 249000);
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable3RowSmallBatch()
        {
            using (var modifier = new ConfigModifier()
                .DefaultScheduler(StreamScheduler.OwnedThreads(2))
                .Modify())
            {
                var input = Enumerable.Range(0, 100)
                    .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), });
                var stream = input.ToStatStreamable();
                var result = stream
                    .GroupApply(e => e.field2, str => str.Count(), (g, c) => new StructTuple<string, int> { Item1 = g.Key, Item2 = (int)c, })
                    .ToAtemporalObservable()
                    .ToEnumerable()
                    .OrderBy(e => e.Item1)
                    .ToArray();
                var expected = input
                    .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                    .ToArray();
                if (!expected.SequenceEqual(result))
                {
                    string message = $"Did not receive expected results! Expected:{System.Environment.NewLine}";
                    foreach (var expectedEvent in expected)
                    {
                        message += $"{expectedEvent}{System.Environment.NewLine}";
                    }

                    message += $"{System.Environment.NewLine}Actual:{System.Environment.NewLine}";
                    foreach (var actualEvent in result)
                    {
                        message += $"{actualEvent}{System.Environment.NewLine}";
                    }

                    Assert.IsTrue(false, message);
                }
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable4RowSmallBatch()
        {
            var input = Enumerable.Range(0, 100)
                .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), });

            var stream = input.ToStatStreamable();
            var result = stream
                .Shard(2)
                .ReKey(e => e.field2)
                .ReDistribute()
                .Query(str => str.Count())
                .SelectKey((g, c) => new StructTuple<string, int> { Item1 = g, Item2 = (int)c, })
                .Unshuffle()
                .Unshard()
                .ToAtemporalObservable()
                .ToEnumerable()
                .OrderBy(e => e.Item1)
                .ToArray();
            var ct = result.Length;
            var expected = input
                .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                .ToArray();

            Assert.IsTrue(expected.SequenceEqual(result));

            // TODO: this test has an intermittent memory leak only in the lab. Temporarily disable until this can be debugged.
            MemoryManager.Free(true);
        }
    }

    [TestClass]
    public class ShuffleStreamableTestsColumnar : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public ShuffleStreamableTestsColumnar() : base(new ConfigModifier()
            .ForceRowBasedExecution(false)
            .DontFallBackToRowBasedExecution(true)
            .MapArity(1)
            .ReduceArity(1))
        { }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable1Columnar()
        {
            using (var modifier = new ConfigModifier().DefaultScheduler(StreamScheduler.OwnedThreads(2)).Modify())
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

                // clip each game event to end at the time of game completion
                var clippedGameInput =
                    gameInput.Where(e => e.EventType < 2).ClipEventDuration(gameInput.Where(e => e.EventType == 2), e => e.GameId, e => e.GameId);

                var result =
                    clippedGameInput
                    .GroupApply(
                        e => new { e.GameId, e.UserId },
                        str => StreamableInternal.ComputeSignalChangeStream(str.Sum(e => e.NumKills)),
                        (g, c) => new { g.Key.GameId, g.Key.UserId, FromKills = c.Item1, ToKills = c.Item2 }) // count #kills per {game,user} combination
                    ;

                var finalResultSequence = result
                    .ToStreamEventObservable()
                    .ToEnumerable()
                    .ToList();
                var finalResult = finalResultSequence.First();

                Assert.IsTrue(finalResultSequence.Count() == 1 &&
                    finalResult.IsPunctuation && finalResult.SyncTime == StreamEvent.InfinitySyncTime);
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable2Columnar()
        {
            var input = Enumerable.Range(0, 10000000)
                .ToStatStreamable();
            var result = input.GroupApply(e => e % 1000, str => str.Count(), (g, c) => new StructTuple<long, ulong> { Item1 = g.Key, Item2 = c });
            var finalResultSequence = result
                .ToStreamEventObservable().Where(e => e.IsData)
                .ToEnumerable();
            var ct = finalResultSequence.Count();
            Assert.IsTrue(ct == 249000);
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable3Columnar()
        {
            using (var modifier = new ConfigModifier()
                .DefaultScheduler(StreamScheduler.OwnedThreads(2))
                .Modify())
            {
                var input = Enumerable.Range(0, 100)
                    .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), });
                var stream = input.ToStatStreamable();
                var result = stream
                    .GroupApply(e => e.field2, str => str.Count(), (g, c) => new StructTuple<string, int> { Item1 = g.Key, Item2 = (int)c, })
                    .ToAtemporalObservable()
                    .ToEnumerable()
                    .OrderBy(e => e.Item1)
                    .ToArray();
                var expected = input
                    .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                    .ToArray();
                if (!expected.SequenceEqual(result))
                {
                    string message = $"Did not receive expected results! Expected:{System.Environment.NewLine}";
                    foreach (var expectedEvent in expected)
                    {
                        message += $"{expectedEvent}{System.Environment.NewLine}";
                    }

                    message += $"{System.Environment.NewLine}Actual:{System.Environment.NewLine}";
                    foreach (var actualEvent in result)
                    {
                        message += $"{actualEvent}{System.Environment.NewLine}";
                    }

                    Assert.IsTrue(false, message);
                }
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable4Columnar()
        {
            var input = Enumerable.Range(0, 100)
                .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), });

            var stream = input.ToStatStreamable();
            var result = stream
                .Shard(2)
                .ReKey(e => e.field2)
                .ReDistribute()
                .Query(str => str.Count())
                .SelectKey((g, c) => new StructTuple<string, int> { Item1 = g, Item2 = (int)c, })
                .Unshuffle()
                .Unshard()
                .ToAtemporalObservable()
                .ToEnumerable()
                .OrderBy(e => e.Item1)
                .ToArray();
            var ct = result.Length;
            var expected = input
                .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                .ToArray();

            Assert.IsTrue(expected.SequenceEqual(result));

            // TODO: this test has an intermittent memory leak only in the lab. Temporarily disable until this can be debugged.
            MemoryManager.Free(true);
        }
    }

    [TestClass]
    public class ShuffleStreamableTestsColumnarSmallBatch : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public ShuffleStreamableTestsColumnarSmallBatch() : base(new ConfigModifier()
            .ForceRowBasedExecution(false)
            .DontFallBackToRowBasedExecution(true)
            .DataBatchSize(100)
            .MapArity(1)
            .ReduceArity(1))
        { }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable1ColumnarSmallBatch()
        {
            using (var modifier = new ConfigModifier().DefaultScheduler(StreamScheduler.OwnedThreads(2)).Modify())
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

                // clip each game event to end at the time of game completion
                var clippedGameInput =
                    gameInput.Where(e => e.EventType < 2).ClipEventDuration(gameInput.Where(e => e.EventType == 2), e => e.GameId, e => e.GameId);

                var result =
                    clippedGameInput
                    .GroupApply(
                        e => new { e.GameId, e.UserId },
                        str => StreamableInternal.ComputeSignalChangeStream(str.Sum(e => e.NumKills)),
                        (g, c) => new { g.Key.GameId, g.Key.UserId, FromKills = c.Item1, ToKills = c.Item2 }) // count #kills per {game,user} combination
                    ;

                var finalResultSequence = result
                    .ToStreamEventObservable()
                    .ToEnumerable()
                    .ToList();
                var finalResult = finalResultSequence.First();

                Assert.IsTrue(finalResultSequence.Count() == 1 &&
                    finalResult.IsPunctuation && finalResult.SyncTime == StreamEvent.InfinitySyncTime);
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable2ColumnarSmallBatch()
        {
            var input = Enumerable.Range(0, 10000000)
                .ToStatStreamable();
            var result = input.GroupApply(e => e % 1000, str => str.Count(), (g, c) => new StructTuple<long, ulong> { Item1 = g.Key, Item2 = c });
            var finalResultSequence = result
                .ToStreamEventObservable().Where(e => e.IsData)
                .ToEnumerable();
            var ct = finalResultSequence.Count();
            Assert.IsTrue(ct == 249000);
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable3ColumnarSmallBatch()
        {
            using (var modifier = new ConfigModifier()
                .DefaultScheduler(StreamScheduler.OwnedThreads(2))
                .Modify())
            {
                var input = Enumerable.Range(0, 100)
                    .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), });
                var stream = input.ToStatStreamable();
                var result = stream
                    .GroupApply(e => e.field2, str => str.Count(), (g, c) => new StructTuple<string, int> { Item1 = g.Key, Item2 = (int)c, })
                    .ToAtemporalObservable()
                    .ToEnumerable()
                    .OrderBy(e => e.Item1)
                    .ToArray();
                var expected = input
                    .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                    .ToArray();
                if (!expected.SequenceEqual(result))
                {
                    string message = $"Did not receive expected results! Expected:{System.Environment.NewLine}";
                    foreach (var expectedEvent in expected)
                    {
                        message += $"{expectedEvent}{System.Environment.NewLine}";
                    }

                    message += $"{System.Environment.NewLine}Actual:{System.Environment.NewLine}";
                    foreach (var actualEvent in result)
                    {
                        message += $"{actualEvent}{System.Environment.NewLine}";
                    }

                    Assert.IsTrue(false, message);
                }
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ShuffleStreamable4ColumnarSmallBatch()
        {
            var input = Enumerable.Range(0, 100)
                .Select(i => new MyData { field1 = i, field2 = (i % 10).ToString(), });

            var stream = input.ToStatStreamable();
            var result = stream
                .Shard(2)
                .ReKey(e => e.field2)
                .ReDistribute()
                .Query(str => str.Count())
                .SelectKey((g, c) => new StructTuple<string, int> { Item1 = g, Item2 = (int)c, })
                .Unshuffle()
                .Unshard()
                .ToAtemporalObservable()
                .ToEnumerable()
                .OrderBy(e => e.Item1)
                .ToArray();
            var ct = result.Length;
            var expected = input
                .GroupBy(e => e.field2, (k, v) => new StructTuple<string, int> { Item1 = k, Item2 = v.Count(), })
                .ToArray();

            Assert.IsTrue(expected.SequenceEqual(result));

            // TODO: this test has an intermittent memory leak only in the lab. Temporarily disable until this can be debugged.
            MemoryManager.Free(true);
        }
    }

    // A Shuffle key selector that uses a class payload whole must see null for a row whose payload is null, as in row
    // mode. As GroupNullClassPayloadTests, with two reduce branches, so the key is computed in the shuffle.
    public abstract class ShuffleNullClassPayloadTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal ShuffleNullClassPayloadTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict).MapArity(1).ReduceArity(1)) { }

        [TestMethod, TestCategory("Gated")]
        public void KeySeesTheNullRow()
            => Assert.AreEqual(
                "1+:11, 2+:1, end 1-2:11, 3+:11, end 2-3:1, end 3-4:11",
                TwoBranches(NullPayloadRows.Points(NullPayloadRows.Classes(true)), p => p == null ? 0 : 1));

        // Controls: the same class without the null row, and a struct payload whose second row has default values.
        [TestMethod, TestCategory("Gated")]
        public void KeyWithoutNulls()
            => Assert.AreEqual(
                "1+:11, end 1-2:11, 3+:11, end 3-4:11",
                TwoBranches(NullPayloadRows.Points(NullPayloadRows.Classes(false)), p => p == null ? 0 : 1));

        [TestMethod, TestCategory("Gated")]
        public void StructKeySeesTheDefaultRow()
            => Assert.AreEqual(
                "1+:11, 2+:1, end 1-2:11, 3+:11, end 2-3:1, end 3-4:11",
                TwoBranches(NullPayloadRows.Points(NullPayloadRows.Structs()), p => p.Equals(new WholePayloadStruct()) ? 0 : 1));

        private static string TwoBranches<T>(IStreamable<Empty, T> input, System.Linq.Expressions.Expression<System.Func<T, int>> key)
        {
            using (new ConfigModifier().DefaultScheduler(StreamScheduler.OwnedThreads(2)).Modify())
            {
                return NullPayloadRows.Show(input.GroupApply(key, g => g.Count(), (k, c) => (k.Key * 10) + (int)c));
            }
        }
    }

    [TestClass]
    public class ShuffleNullClassPayloadTestsRow : ShuffleNullClassPayloadTestsBase
    {
        public ShuffleNullClassPayloadTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class ShuffleNullClassPayloadTestsColumnar : ShuffleNullClassPayloadTestsBase
    {
        public ShuffleNullClassPayloadTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class ShuffleNullClassPayloadTestsColumnarStrict : ShuffleNullClassPayloadTestsBase
    {
        public ShuffleNullClassPayloadTestsColumnarStrict() : base(true, true) { }
    }

    // After a Shuffle, a null class payload must reach the reduce as null, as in row mode. Each query groups B = 3 at
    // time 1, a null payload at 2 and B = 5 at 3, as points, under one key, with two reduce branches (a Shuffle) unless
    // a test says one branch (a Group), and tests the payload for null in the reduce.
    public abstract class ShuffleOutputNullClassPayloadTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal ShuffleOutputNullClassPayloadTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict).MapArity(1).ReduceArity(1)) { }

        [TestMethod, TestCategory("Gated")]
        public void SelectSeesTheNullRow()
            => Assert.AreEqual("1-2:3, 2-3:-1, 3-4:5", Run(true, () => SelectQuery(NullPayloadRows.Classes(true))));

        [TestMethod, TestCategory("Gated")]
        public void WhereDropsTheNullRow()
            => Assert.AreEqual("1-2:3, 3-4:5", Run(true, () => WhereQuery(NullPayloadRows.Classes(true))));

        // Controls: no null row; one reduce branch; a struct payload whose second row has default values.
        [TestMethod, TestCategory("Gated")]
        public void SelectWithoutNulls()
            => Assert.AreEqual("1-2:3, 3-4:5", Run(true, () => SelectQuery(NullPayloadRows.Classes(false))));

        [TestMethod, TestCategory("Gated")]
        public void WhereWithoutNulls()
            => Assert.AreEqual("1-2:3, 3-4:5", Run(true, () => WhereQuery(NullPayloadRows.Classes(false))));

        [TestMethod, TestCategory("Gated")]
        public void SelectSeesTheNullRowInOneBranch()
            => Assert.AreEqual("1-2:3, 2-3:-1, 3-4:5", Run(false, () => SelectQuery(NullPayloadRows.Classes(true))));

        [TestMethod, TestCategory("Gated")]
        public void WhereDropsTheNullRowInOneBranch()
            => Assert.AreEqual("1-2:3, 3-4:5", Run(false, () => WhereQuery(NullPayloadRows.Classes(true))));

        [TestMethod, TestCategory("Gated")]
        public void StructSelectSeesTheDefaultRow()
            => Assert.AreEqual(
                "1-2:3, 2-3:-1, 3-4:5",
                Run(true, () => NullPayloadRows.Points(NullPayloadRows.Structs()).GroupApply(p => 0, g => g.Select(p => p.Equals(new WholePayloadStruct()) ? -1 : p.B), (k, v) => v)));

        // ReDistribute over two shards uses the same-key Shuffle.
        [TestMethod, TestCategory("Gated")]
        public void ReDistributeSelectSeesTheNullRow()
            => Assert.AreEqual("1-2:3, 2-3:-1, 3-4:5", NullPayloadRows.Show(ReDistributeQuery(NullPayloadRows.Classes(true))));

        [TestMethod, TestCategory("Gated")]
        public void ReDistributeSelectWithoutNulls()
            => Assert.AreEqual("1-2:3, 3-4:5", NullPayloadRows.Show(ReDistributeQuery(NullPayloadRows.Classes(false))));

        private static IStreamable<Empty, int> ReDistributeQuery(StreamEvent<WholePayloadClass>[] events)
            => NullPayloadRows.Points(events).Shard(2).ReKey(p => 0).ReDistribute()
                .Query(s => s.Select(p => p == null ? -1 : p.B)).Unshuffle().Unshard();

        private static IStreamable<Empty, int> SelectQuery(StreamEvent<WholePayloadClass>[] events)
            => NullPayloadRows.Points(events).GroupApply(p => 0, g => g.Select(p => p == null ? -1 : p.B), (k, v) => v);

        private static IStreamable<Empty, int> WhereQuery(StreamEvent<WholePayloadClass>[] events)
            => NullPayloadRows.Points(events).GroupApply(p => 0, g => g.Where(p => p != null), (k, p) => p.B);

        private static string Run(bool twoBranches, System.Func<IStreamable<Empty, int>> query)
        {
            if (!twoBranches)
            {
                return NullPayloadRows.Show(query());
            }

            using (new ConfigModifier().DefaultScheduler(StreamScheduler.OwnedThreads(2)).Modify())
            {
                return NullPayloadRows.Show(query());
            }
        }
    }

    [TestClass]
    public class ShuffleOutputNullClassPayloadTestsRow : ShuffleOutputNullClassPayloadTestsBase
    {
        public ShuffleOutputNullClassPayloadTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class ShuffleOutputNullClassPayloadTestsColumnar : ShuffleOutputNullClassPayloadTestsBase
    {
        public ShuffleOutputNullClassPayloadTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class ShuffleOutputNullClassPayloadTestsColumnarStrict : ShuffleOutputNullClassPayloadTestsBase
    {
        public ShuffleOutputNullClassPayloadTestsColumnarStrict() : base(true, true) { }
    }
}
