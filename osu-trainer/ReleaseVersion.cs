using System;
using System.Text.RegularExpressions;

namespace osu_trainer
{
    static class ReleaseVersion
    {
        public static bool IsNewer(string remote, string local)
        {
            int[] left = Parts(remote);
            int[] right = Parts(local);
            if (left == null || right == null)
                return false;
            for (int i = 0; i < 3; i++)
            {
                if (left[i] != right[i])
                    return left[i] > right[i];
            }
            return false;
        }

        public static int[] Parts(string text)
        {
            if (string.IsNullOrEmpty(text))
                return null;
            Match match = Regex.Match(text, @"(\d+)\.(\d+)(?:\.(\d+))?");
            if (!match.Success)
                return null;
            int patch = match.Groups[3].Success ? int.Parse(match.Groups[3].Value) : 0;
            return new[]
            {
                int.Parse(match.Groups[1].Value),
                int.Parse(match.Groups[2].Value),
                patch
            };
        }
    }
}
