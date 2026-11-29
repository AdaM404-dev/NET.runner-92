using NUnit.Framework;

namespace NetRunner.Core.Tests
{
    /// <summary>
    /// EditMode tests of the smearing check's steady turn: the yaw moves from
    /// one heading to another at a fixed speed and stops at the second.
    /// </summary>
    public sealed class TurnSweepTests
    {
        [Test]
        public void TheTurnStartsAtTheFirstHeading()
        {
            Assert.That(TurnSweep.Yaw(30.0, 90.0, 120.0, 0.0), Is.EqualTo(30.0));
        }

        [Test]
        public void AQuarterSecondAtOneHundredTwentyDegreesPerSecondTurnsThirtyDegrees()
        {
            Assert.That(TurnSweep.Yaw(30.0, 90.0, 120.0, 0.25), Is.EqualTo(60.0).Within(1e-9));
        }

        [Test]
        public void TheTurnStopsAtTheSecondHeading()
        {
            Assert.That(TurnSweep.Yaw(30.0, 90.0, 120.0, 0.5), Is.EqualTo(90.0));
            Assert.That(TurnSweep.Yaw(30.0, 90.0, 120.0, 10.0), Is.EqualTo(90.0));
        }

        [Test]
        public void TheTurnGoesTheOtherWayWhenTheSecondHeadingIsSmaller()
        {
            Assert.That(TurnSweep.Yaw(90.0, 30.0, 120.0, 0.25), Is.EqualTo(60.0).Within(1e-9));
            Assert.That(TurnSweep.Yaw(90.0, 30.0, 120.0, 1.0), Is.EqualTo(30.0));
        }

        [Test]
        public void WithoutTimeOrSpeedTheViewStaysAtTheFirstHeading()
        {
            Assert.That(TurnSweep.Yaw(30.0, 90.0, 0.0, 1.0), Is.EqualTo(30.0));
            Assert.That(TurnSweep.Yaw(30.0, 90.0, -120.0, 1.0), Is.EqualTo(30.0));
            Assert.That(TurnSweep.Yaw(30.0, 90.0, 120.0, -1.0), Is.EqualTo(30.0));
        }
    }
}
