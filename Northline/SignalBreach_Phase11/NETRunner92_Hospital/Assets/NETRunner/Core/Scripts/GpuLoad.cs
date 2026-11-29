using System;

namespace NetRunner.Core
{
    /// <summary>
    /// How busy the graphics card was while the benchmark measured (#36 round
    /// 4): the share of the measured time it spent drawing frames, from 0 to
    /// 100%. This is the figure Task Manager's GPU column shows for one
    /// program; a card that cannot keep up with the frame limit is at 100%.
    /// See GpuLoadTests.
    /// </summary>
    public static class GpuLoad
    {
        private const double MillisecondsPerSecond = 1000.0;
        private const double FullLoad = 100.0;

        /// <summary>
        /// <paramref name="gpuMilliseconds"/> of drawing within
        /// <paramref name="wallSeconds"/> of measuring, as a percentage. Frames
        /// in flight can overlap the edges of the measurement, so the result
        /// is capped at 100%. Times that are not positive numbers give 0.
        /// </summary>
        public static double BusyPercent(double gpuMilliseconds, double wallSeconds)
        {
            if (!(gpuMilliseconds > 0) || !(wallSeconds > 0) || double.IsInfinity(wallSeconds))
            {
                return 0;
            }

            return Math.Min(FullLoad, FullLoad * gpuMilliseconds / (wallSeconds * MillisecondsPerSecond));
        }
    }
}
