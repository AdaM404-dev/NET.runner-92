using NUnit.Framework;

namespace NetRunner.Core.Tests
{
    /// <summary>
    /// EditMode tests of reading launch options.
    /// </summary>
    public sealed class LaunchArgumentsTests
    {
        [Test]
        public void TheWordAfterTheOptionIsItsValue()
        {
            string[] arguments = { "NET.runner-92.exe", "-net92-benchmark", "-net92-quality", "Low" };

            Assert.That(LaunchArguments.ValueAfter(arguments, "-net92-quality"), Is.EqualTo("Low"));
        }

        [Test]
        public void AMissingOptionHasNoValue()
        {
            string[] arguments = { "NET.runner-92.exe", "-net92-benchmark" };

            Assert.That(LaunchArguments.ValueAfter(arguments, "-net92-quality"), Is.Null);
        }

        [Test]
        public void AnOptionAtTheEndHasNoValue()
        {
            string[] arguments = { "NET.runner-92.exe", "-net92-quality" };

            Assert.That(LaunchArguments.ValueAfter(arguments, "-net92-quality"), Is.Null);
        }

        [Test]
        public void NoArgumentsHaveNoValue()
        {
            Assert.That(LaunchArguments.ValueAfter(null, "-net92-quality"), Is.Null);
        }

        [Test]
        public void AGivenOptionIsFoundAnywhere()
        {
            string[] arguments = { "NET.runner-92.exe", "-net92-quality", "Low", "-net92-benchmark" };

            Assert.That(LaunchArguments.Has(arguments, "-net92-benchmark"), Is.True);
            Assert.That(LaunchArguments.Has(arguments, "-net92-quality"), Is.True);
        }

        [Test]
        public void AnOptionIsMatchedExactly()
        {
            string[] arguments = { "NET.runner-92.exe", "-net92-benchmarks", "-NET92-BENCHMARK" };

            Assert.That(LaunchArguments.Has(arguments, "-net92-benchmark"), Is.False);
        }

        [Test]
        public void NoArgumentsHaveNoOption()
        {
            Assert.That(LaunchArguments.Has(null, "-net92-benchmark"), Is.False);
        }

        [Test]
        public void APositiveWholeNumberAfterTheOptionIsItsCount()
        {
            string[] arguments = { "NET.runner-92.exe", "-net92-benchmark", "-net92-frame-limit", "30" };

            Assert.That(LaunchArguments.PositiveCountAfter(arguments, "-net92-frame-limit"), Is.EqualTo(30));
        }

        [Test]
        public void AMissingOptionHasNoCount()
        {
            string[] arguments = { "NET.runner-92.exe", "-net92-benchmark" };

            Assert.That(LaunchArguments.PositiveCountAfter(arguments, "-net92-frame-limit"), Is.Null);
            Assert.That(LaunchArguments.PositiveCountAfter(null, "-net92-frame-limit"), Is.Null);
        }

        [Test]
        public void ZeroNegativeFractionalOrNonNumericValuesAreNoCount()
        {
            foreach (string value in new[] { "0", "-30", "30.5", "thirty", "" })
            {
                string[] arguments = { "NET.runner-92.exe", "-net92-frame-limit", value };

                Assert.That(LaunchArguments.PositiveCountAfter(arguments, "-net92-frame-limit"), Is.Null, value);
            }
        }
    }
}
