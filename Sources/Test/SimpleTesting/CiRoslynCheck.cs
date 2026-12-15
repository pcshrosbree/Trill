using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // The CI check that the newest-Roslyn job (.github/workflows/ci.yml) really runs the tests on the Roslyn it found,
    // and that it is not older than the one the library was compiled against. It reads the Roslyn the test host
    // loaded, and the version the library's own metadata references.
    [TestClass]
    public class CiRoslynCheck
    {
        private const string RoslynAssembly = "Microsoft.CodeAnalysis.CSharp";

        [TestMethod, TestCategory("CiRoslynCheck")]
        public void TestsRunOnTheRequestedRoslyn()
        {
            var expected = Environment.GetEnvironmentVariable("TRILL_CI_EXPECTED_ROSLYN");
            if (string.IsNullOrEmpty(expected))
            {
                Assert.Inconclusive("TRILL_CI_EXPECTED_ROSLYN is not set; this check runs in CI only.");
            }

            var builtAgainst = typeof(StreamMessage).Assembly.GetReferencedAssemblies().Single(a => a.Name == RoslynAssembly).Version;
            var loaded = Assembly.Load(new AssemblyName(RoslynAssembly));
            var informational = loaded.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "none";
            var report = "library built against " + RoslynAssembly + " " + builtAgainst
                + "; test host loaded " + loaded.GetName().Version + " (" + informational + ") from " + loaded.Location;

            var isExpected = informational == expected
                || informational.StartsWith(expected + "-", StringComparison.Ordinal)
                || informational.StartsWith(expected + "+", StringComparison.Ordinal);
            Assert.IsTrue(isExpected, "expected Roslyn " + expected + "; " + report);
            Assert.IsTrue(loaded.GetName().Version >= builtAgainst, "the loaded Roslyn is older than the library's; " + report);

            // Written only once the check has passed, so the CI step fails if this test did not run.
            var reportPath = Environment.GetEnvironmentVariable("TRILL_CI_ROSLYN_REPORT");
            if (!string.IsNullOrEmpty(reportPath))
            {
                File.WriteAllText(reportPath, report + Environment.NewLine);
            }
        }
    }
}
