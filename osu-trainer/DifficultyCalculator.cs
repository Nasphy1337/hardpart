using FsBeatmapProcessor;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace osu_trainer
{
    class DifficultyCalculator
    {
        static string tempBeatmapPath = "temp.osu";
        static Semaphore diffCalcInProgress;

        static DifficultyCalculator() {
            diffCalcInProgress = new Semaphore(1, 1);
        }

        // AR modifications: HR, DT, DTHR, BpmMultiplier
        public static decimal CalculateMultipliedAR(Beatmap map, decimal BpmMultiplier)
        {
            decimal newbpmMs = ApproachRateToMs(map.ApproachRate) / BpmMultiplier;
            decimal newbpmAR = MsToApproachRate(newbpmMs);
            return JunUtils.Clamp(newbpmAR, 0, 11);
        }
        private static decimal ApproachRateToMs(decimal approachRate)
        {
            if (approachRate <= 5)
            {
                return 1800.0M - approachRate * 120.0M;
            }
            else
            {
                decimal remainder = approachRate - 5;
                return 1200.0M - remainder * 150.0M;
            }
        }
        private static decimal MsToApproachRate(decimal ms)
        {
            decimal smallestDiff = 100000.0M; // initial value
            for (int AR = 0; AR <= 110; AR++)
            {
                var newDiff = Math.Abs(ApproachRateToMs(AR/10.0M) - ms);
                if (newDiff < smallestDiff)
                    smallestDiff = newDiff;
                else
                    return (AR - 1) / 10.0M;
            }
            return 300;
        }
        public static decimal CalculateMultipliedOD(Beatmap map, decimal BpmMultiplier)
        {
            decimal newbpmMs = OverallDifficultyToMs(map.OverallDifficulty) / BpmMultiplier;
            decimal newbpmOD = MsToOverallDifficulty(newbpmMs);
            newbpmOD = (decimal)Math.Round(newbpmOD * 10.0M) / 10.0M;
            newbpmOD = JunUtils.Clamp(newbpmOD, 0, 11);
            return newbpmOD;
        }
        private static decimal OverallDifficultyToMs(decimal od) => -6.0M * od + 79.5M;
        private static decimal MsToOverallDifficulty(decimal ms) => (79.5M - ms) / 6.0M;
        public static MapPerformance Calculate(Beatmap map)
        {
            var result = new MapPerformance();
            if (map == null)
                return result;
            string oppai = OppaiExecutable();
            if (!File.Exists(oppai))
            {
                Console.WriteLine("oppai was not found next to the trainer");
                return result;
            }

            diffCalcInProgress.WaitOne();
            try
            {
                map.Save(tempBeatmapPath);
                string quoted = "\"" + tempBeatmapPath + "\"";
                string json = Run(oppai, quoted + " -ojson");
                string plot = Run(oppai, quoted + " -ognuplot");
                OppaiText.ReadJson(json, result);
                result.Strains = OppaiText.ParseGnuplot(plot);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
            finally
            {
                try
                {
                    if (File.Exists(tempBeatmapPath))
                        File.Delete(tempBeatmapPath);
                }
                catch
                {
                }
                diffCalcInProgress.Release();
            }
            return result;
        }

        static string OppaiExecutable()
        {
            bool windows = Environment.OSVersion.Platform == PlatformID.Win32NT;
            string preferred = Path.Combine("binaries", windows ? "oppai.exe" : "oppai");
            if (File.Exists(preferred))
                return preferred;
            string fallback = Path.Combine("binaries", windows ? "oppai" : "oppai.exe");
            return File.Exists(fallback) ? fallback : preferred;
        }

        static string Run(string fileName, string arguments)
        {
            var oppai = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                }
            };
            oppai.Start();
            var stdout = oppai.StandardOutput.ReadToEndAsync();
            var stderr = oppai.StandardError.ReadToEndAsync();
            if (!oppai.WaitForExit(20000))
            {
                try
                {
                    oppai.Kill();
                }
                catch (Exception)
                {
                }
                return "";
            }
            oppai.WaitForExit();
            stderr.Wait(1000);
            return stdout.Result;
        }
    }
}
