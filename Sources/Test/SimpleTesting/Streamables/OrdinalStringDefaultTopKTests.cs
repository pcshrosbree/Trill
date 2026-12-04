// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Linq.Expressions;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public abstract partial class OrdinalStringDefaultTestsBase
    {
        // In an Aggregate lambda, Window.TopK takes a comparison too.
        [TestMethod, TestCategory("Gated")]
        public void WindowTopKTakesAComparison()
            => OrdinalCultures.UnderEach(() => AssertLive(
                new[] { "1:B" },
                Events(Ev(1, 10, "a", 1), Ev(1, 10, "B", 2)).Aggregate(w => w.TopK(e => e.S, (x, y) => string.Compare(x, y, StringComparison.CurrentCulture), 1)),
                5,
                OrdinalCultures.Ranks));

        [TestMethod, TestCategory("Gated")]
        public void WindowTopKRefusesANullComparison()
        {
            var refused = Assert.ThrowsException<ArgumentNullException>(
                () => Events(Ev(1, 10, "a", 1)).Aggregate(w => w.TopK(e => e.S, (Expression<Comparison<string>>)null, 1)));
            Assert.AreEqual("comparer", refused.ParamName);
        }
    }
}
