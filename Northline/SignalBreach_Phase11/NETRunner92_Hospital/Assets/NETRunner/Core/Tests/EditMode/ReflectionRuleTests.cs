using NUnit.Framework;

namespace NetRunner.Core.Tests
{
    /// <summary>
    /// EditMode tests of when screen-space reflections are drawn. Expected
    /// values come from Samuel's decision on #36 (2026-11-29): off on Low and
    /// Medium, on only on High, and so on Ultra, which uses the High level.
    /// </summary>
    public sealed class ReflectionRuleTests
    {
        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(2, true)]
        public void OnlyTheHighLevelDrawsScreenSpaceReflections(int level, bool on)
        {
            Assert.That(ReflectionRule.IsOnFor(level), Is.EqualTo(on));
        }

        [Test]
        public void TheUltraPresetKeepsScreenSpaceReflections()
        {
            Assert.That(ReflectionRule.IsOnFor(QualityPreset.LevelFor(QualityPreset.Ultra, 0)), Is.True);
        }

        [Test]
        public void TheMediumPresetDrawsNoScreenSpaceReflections()
        {
            Assert.That(ReflectionRule.IsOnFor(QualityPreset.LevelFor(QualityPreset.Medium, 0)), Is.False);
        }
    }
}
