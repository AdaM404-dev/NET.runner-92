using System;
using System.Collections.Generic;
using System.Linq;

namespace NetRunner.Core
{
    /// <summary>
    /// What the route benchmark writes about hitches (#96): single long
    /// frames that averages and percentiles hide. It counts the frames over
    /// the 30 FPS target and measures how much the managed heap rose, which
    /// is what the garbage collector later has to clear. Plain arithmetic
    /// (see FrameHitchesTests).
    /// </summary>
    public static class FrameHitches
    {
        /// <summary>One frame at the 30 FPS target of Low on integrated graphics: 1000 / 30 ≈ 33.3 ms.</summary>
        public const double ThirtyFpsFrameMs = 1000d / 30d;

        private const double BytesPerKilobyte = 1024d;

        /// <summary>How many of the frame times <paramref name="milliseconds"/> are longer than <paramref name="limit"/>.</summary>
        public static int Over(IEnumerable<double> milliseconds, double limit)
        {
            return milliseconds.Count(value => value > limit);
        }

        /// <summary>
        /// How much the heap rose from one frame's sample to the next. A fall
        /// is a collection freeing memory and counts as no rise, so over many
        /// frames the rises add up to roughly what the game allocated.
        /// </summary>
        public static long Rise(long previousBytes, long currentBytes)
        {
            return Math.Max(0L, currentBytes - previousBytes);
        }

        /// <summary>
        /// The average rise per frame in kilobytes (1024 bytes) of
        /// <paramref name="risesInBytes"/>, one per frame; 0 for no frames.
        /// </summary>
        public static double KilobytesPerFrame(IEnumerable<long> risesInBytes)
        {
            long[] rises = risesInBytes.ToArray();
            return rises.Length == 0 ? 0d : rises.Sum() / BytesPerKilobyte / rises.Length;
        }
    }
}
