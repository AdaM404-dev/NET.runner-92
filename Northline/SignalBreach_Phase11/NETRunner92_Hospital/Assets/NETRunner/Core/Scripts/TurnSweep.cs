using System;

namespace NetRunner.Core
{
    /// <summary>
    /// A steady turn of the view for the smearing check (#36, 2026-11-29):
    /// the yaw moves from one heading to another at a fixed speed and stops
    /// there. The check photographs the frame that reaches the end heading
    /// while still turning, then the same heading after standing still, so
    /// the difference shows what the temporal upscaler smears during a turn.
    /// See TurnSweepTests.
    /// </summary>
    public static class TurnSweep
    {
        /// <summary>
        /// The yaw in degrees <paramref name="elapsed"/> seconds after leaving
        /// <paramref name="from"/> towards <paramref name="to"/> at
        /// <paramref name="degreesPerSecond"/>, never past <paramref name="to"/>.
        /// Without time or speed the view stays at <paramref name="from"/>.
        /// </summary>
        public static double Yaw(double from, double to, double degreesPerSecond, double elapsed)
        {
            if (!(elapsed > 0) || !(degreesPerSecond > 0))
            {
                return from;
            }

            double travelled = degreesPerSecond * elapsed;
            double distance = Math.Abs(to - from);
            return travelled >= distance ? to : from + Math.Sign(to - from) * travelled;
        }
    }
}
