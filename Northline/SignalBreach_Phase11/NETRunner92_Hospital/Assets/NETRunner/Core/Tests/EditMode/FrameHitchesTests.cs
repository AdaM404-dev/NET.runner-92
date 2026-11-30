using NUnit.Framework;

namespace NetRunner.Core.Tests
{
    /// <summary>
    /// EditMode tests of the hitch figures in the route benchmark (#96).
    /// Expected values come from the issue: the target frame on Low is the
    /// 30 FPS one, 1000 / 30 ms; a frame counts when it is longer than that;
    /// the heap's rises between frames add up, its falls (collections) do
    /// not; kilobytes are 1024 bytes.
    /// </summary>
    public sealed class FrameHitchesTests
    {
        [Test]
        public void TheThirtyFpsFrameLastsAThirtiethOfASecond()
        {
            Assert.That(FrameHitches.ThirtyFpsFrameMs, Is.EqualTo(33.333).Within(.001));
        }

        [Test]
        public void OnlyFramesLongerThanTheLimitCount()
        {
            double[] frames = { 16.7, 33.3, 33.4, 50.0, 120.0 };

            Assert.That(FrameHitches.Over(frames, FrameHitches.ThirtyFpsFrameMs), Is.EqualTo(3));
        }

        [Test]
        public void NoFramesHaveNoHitches()
        {
            Assert.That(FrameHitches.Over(new double[0], FrameHitches.ThirtyFpsFrameMs), Is.EqualTo(0));
        }

        [Test]
        public void AGrowingHeapRisesByTheDifference()
        {
            Assert.That(FrameHitches.Rise(1000, 1600), Is.EqualTo(600));
        }

        [Test]
        public void ACollectionThatFreesMemoryIsNoRise()
        {
            Assert.That(FrameHitches.Rise(5000, 1200), Is.EqualTo(0));
        }

        [Test]
        public void TheRisesAreAveragedPerFrameInKilobytes()
        {
            long[] rises = { 2048, 0, 1024, 1024 };

            Assert.That(FrameHitches.KilobytesPerFrame(rises), Is.EqualTo(1.0).Within(1e-9));
        }

        [Test]
        public void NoFramesAllocateNothing()
        {
            Assert.That(FrameHitches.KilobytesPerFrame(new long[0]), Is.EqualTo(0));
        }
    }
}
