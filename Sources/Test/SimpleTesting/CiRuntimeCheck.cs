using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // The CI check that the tests run on the runtime major version a job is for (.github/workflows/ci.yml).
    // It runs inside the test host, so it reports the runtime the tests themselves run on.
    [TestClass]
    public class CiRuntimeCheck
    {
        [TestMethod, TestCategory("CiRuntimeCheck")]
        public void TestRuntimeHasTheExpectedMajorVersion()
        {
            var expected = Environment.GetEnvironmentVariable("TRILL_CI_EXPECTED_RUNTIME_MAJOR");
            if (string.IsNullOrEmpty(expected))
            {
                Assert.Inconclusive("TRILL_CI_EXPECTED_RUNTIME_MAJOR is not set; this check runs in CI only.");
            }

            var rollForward = Environment.GetEnvironmentVariable("DOTNET_ROLL_FORWARD");
            var report = "test runtime: " + RuntimeInformation.FrameworkDescription
                + " (Environment.Version " + Environment.Version + ") from "
                + Path.GetDirectoryName(typeof(object).Assembly.Location)
                + "; DOTNET_ROLL_FORWARD in the test host: " + (rollForward == null ? "not set" : "'" + rollForward + "'");
            Assert.AreEqual(int.Parse(expected, CultureInfo.InvariantCulture), Environment.Version.Major, report);

            // Written only once the check has passed, so the CI step fails if this test did not run.
            var reportPath = Environment.GetEnvironmentVariable("TRILL_CI_RUNTIME_REPORT");
            if (!string.IsNullOrEmpty(reportPath))
            {
                File.WriteAllText(reportPath, report + Environment.NewLine);
            }
        }
    }
}
