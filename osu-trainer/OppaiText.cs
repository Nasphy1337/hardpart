using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace osu_trainer
{
    static class OppaiText
    {
        public static void ReadJson(string json, MapPerformance into)
        {
            if (string.IsNullOrWhiteSpace(json))
                return;
            JObject data;
            try
            {
                data = JObject.Parse(json);
            }
            catch
            {
                return;
            }
            var err = data.Value<string>("errstr");
            if (err != null && err != "no error")
                return;
            into.Stars = ReadDecimal(data, "stars");
            into.AimStars = ReadDecimal(data, "aim_stars");
            into.SpeedStars = ReadDecimal(data, "speed_stars");
            into.Pp = ReadDecimal(data, "pp");
        }

        public static List<StrainSample> ParseGnuplot(string text)
        {
            var speed = new List<double[]>();
            var aim = new List<double[]>();
            var current = speed;
            if (text != null)
            {
                foreach (var raw in text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var line = raw.Trim();
                    if (line == "e")
                    {
                        current = aim;
                        continue;
                    }
                    var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length != 2)
                        continue;
                    if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var time))
                        continue;
                    if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                        continue;
                    current.Add(new[] { time, value });
                }
            }

            int count = Math.Min(speed.Count, aim.Count);
            var samples = new List<StrainSample>(count);
            for (int i = 0; i < count; i++)
            {
                samples.Add(new StrainSample
                {
                    TimeMs = speed[i][0],
                    Speed = speed[i][1],
                    Aim = aim[i][1],
                });
            }
            return samples;
        }

        private static decimal ReadDecimal(JObject data, string name)
        {
            var token = data.GetValue(name);
            if (token == null)
                return 0;
            try
            {
                return token.ToObject<decimal>();
            }
            catch
            {
                return 0;
            }
        }
    }
}
