using System;
using System.Globalization;

namespace NetRunner.Core
{
    /// <summary>
    /// Reads options given when the game is started, such as
    /// <c>NET.runner-92.exe -net92-quality Low</c> (see LaunchArgumentsTests).
    /// </summary>
    public static class LaunchArguments
    {
        /// <summary>Whether <paramref name="option"/> was given. The option is matched exactly.</summary>
        public static bool Has(string[] arguments, string option)
        {
            return arguments != null && Array.IndexOf(arguments, option) >= 0;
        }

        /// <summary>
        /// The word right after <paramref name="option"/>, or null when the
        /// option is missing or is the last word. The option is matched exactly.
        /// </summary>
        public static string ValueAfter(string[] arguments, string option)
        {
            if (arguments == null)
            {
                return null;
            }

            int index = Array.IndexOf(arguments, option);
            if (index < 0 || index + 1 >= arguments.Length)
            {
                return null;
            }

            return arguments[index + 1];
        }

        /// <summary>
        /// The positive whole number right after <paramref name="option"/>, such
        /// as the 30 in <c>-net92-frame-limit 30</c>; null when the option is
        /// missing or its value is not a positive whole number.
        /// </summary>
        public static int? PositiveCountAfter(string[] arguments, string option)
        {
            string value = ValueAfter(arguments, option);
            bool isNumber = int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int count);
            return isNumber && count > 0 ? count : (int?)null;
        }
    }
}
