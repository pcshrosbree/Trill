// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Linq;
using System.Reflection;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // The batch ingress over IObservable<StreamMessage<Empty, T>> is test only: it never flushes after a punctuation,
    // has no completion policy and checks nothing, so a query after it can lose output silently, and a batch handed
    // over twice corrupts the shared pool. [Obsolete] with its own diagnostic id fences it: the engine treats warnings
    // as errors, so an engine caller does not build, and only the test projects suppress the id. This test keeps the
    // fence on both overloads.
    [TestClass]
    public class TestOnlyBatchIngressTests
    {
        [TestMethod, TestCategory("Gated")]
        public void BothBatchIngressOverloadsCarryTheTestOnlyFence()
        {
            var overloads = typeof(Streamable)
                .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
                .Where(m => m.Name == "CreateStreamable" || m.Name == "RegisterInput")
                .Where(m => m.GetParameters().Any(p => IsBatchObservable(p.ParameterType)))
                .ToList();

            Assert.AreEqual(2, overloads.Count, "expected CreateStreamable and RegisterInput over StreamMessage<Empty, T>");
            foreach (var method in overloads)
            {
                var fence = method.GetCustomAttribute<ObsoleteAttribute>();
                Assert.IsNotNull(fence, method.Name + " has no [Obsolete] fence");
                Assert.AreEqual("TRILL0001", fence.DiagnosticId, method.Name);
                Assert.IsFalse(fence.IsError, method.Name + ": the test projects suppress a warning, not an error");
            }
        }

        private static bool IsBatchObservable(Type type)
            => type.IsGenericType
               && type.GetGenericTypeDefinition() == typeof(IObservable<>)
               && type.GetGenericArguments()[0].IsGenericType
               && type.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(Microsoft.StreamProcessing.StreamMessage<,>);
    }
}
