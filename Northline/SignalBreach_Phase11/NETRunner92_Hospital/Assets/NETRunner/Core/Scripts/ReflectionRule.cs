namespace NetRunner.Core
{
    /// <summary>
    /// Whether the player camera draws screen-space reflections on each quality
    /// level (#36 round 5, Samuel's decision of 2026-11-29): only on High, so
    /// Ultra too. On Medium they cost about a fifth of the GPU's power at the
    /// 60 FPS limit on Samuel's laptop (12.8 W against 10.4 W) and changed
    /// nothing visible in the five benchmark views: the floors are too rough to
    /// reflect. Low's pipeline has none. There is no menu switch, because it
    /// would change nothing a player can see.
    /// </summary>
    public static class ReflectionRule
    {
        /// <summary>
        /// Whether screen-space reflections are drawn on quality
        /// <paramref name="level"/> (0 Low, 1 Medium, 2 High): only on High.
        /// </summary>
        public static bool IsOnFor(int level)
        {
            return level >= QualityPreset.HighestLevel;
        }
    }
}
