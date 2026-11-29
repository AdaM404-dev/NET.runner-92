using UnityEngine;

namespace NetRunner.Diagnostics
{
    /// <summary>
    /// The five fixed views of the hospital that the view benchmark measures
    /// and the smearing check turns into: where the player stands and which
    /// way the view faces (yaw in degrees).
    /// </summary>
    internal static class BenchmarkViews
    {
        /// <summary>Every view, in the order the benchmark visits them.</summary>
        public static readonly (string Label, Vector3 Position, float Yaw)[] All =
        {
            ("South checkpoint", new Vector3(0f, .05f, -36.4f), 0f),
            ("Reception", new Vector3(-1f, .05f, -13.4f), 337f),
            ("Ward", new Vector3(-24f, 4.24f, 0f), 90f),
            ("Surgery", new Vector3(7f, 8.44f, 0f), 270f),
            ("Research", new Vector3(6f, 12.64f, 0f), 90f)
        };
    }
}
