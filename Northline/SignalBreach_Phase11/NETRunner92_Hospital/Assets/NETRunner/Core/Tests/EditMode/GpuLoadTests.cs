using NUnit.Framework;

namespace NetRunner.Core.Tests
{
    /// <summary>
    /// EditMode tests of the GPU load the benchmark reports (#36 round 4): the
    /// share of the measured time the graphics card spent drawing frames, from
    /// 0 to 100%, as Task Manager's GPU column shows it for one program.
    /// </summary>
    public sealed class GpuLoadTests
    {
        [Test]
        public void ThirtyFramesOfSixteenPointSevenMillisecondsInOneSecondAreHalfTheTime()
        {
            Assert.That(GpuLoad.BusyPercent(30 * 16.7, 1.0), Is.EqualTo(50.1).Within(1e-9));
        }

        [Test]
        public void GpuTimeAsLongAsTheMeasuredTimeIsFullLoad()
        {
            Assert.That(GpuLoad.BusyPercent(4500.0, 4.5), Is.EqualTo(100.0).Within(1e-9));
        }

        [Test]
        public void OverlappingFramesNeverGiveMoreThanFullLoad()
        {
            Assert.That(GpuLoad.BusyPercent(5200.0, 4.5), Is.EqualTo(100.0));
        }

        [Test]
        public void NoGpuTimeIsNoLoad()
        {
            Assert.That(GpuLoad.BusyPercent(0.0, 4.5), Is.EqualTo(0.0));
        }

        [Test]
        public void NoMeasuredTimeIsNoLoad()
        {
            Assert.That(GpuLoad.BusyPercent(100.0, 0.0), Is.EqualTo(0.0));
            Assert.That(GpuLoad.BusyPercent(100.0, -1.0), Is.EqualTo(0.0));
        }

        [Test]
        public void TimesThatAreNotNumbersAreNoLoad()
        {
            Assert.That(GpuLoad.BusyPercent(double.NaN, 4.5), Is.EqualTo(0.0));
            Assert.That(GpuLoad.BusyPercent(-10.0, 4.5), Is.EqualTo(0.0));
            Assert.That(GpuLoad.BusyPercent(100.0, double.NaN), Is.EqualTo(0.0));
            Assert.That(GpuLoad.BusyPercent(100.0, double.PositiveInfinity), Is.EqualTo(0.0));
        }
    }
}
