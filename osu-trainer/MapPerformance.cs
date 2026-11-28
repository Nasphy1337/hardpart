using System.Collections.Generic;

namespace osu_trainer
{
    public sealed class StrainSample
    {
        public double TimeMs;
        public double Aim;
        public double Speed;
        public double Total => Aim + Speed;
    }

    public sealed class MapPerformance
    {
        public decimal Stars;
        public decimal AimStars;
        public decimal SpeedStars;
        public decimal Pp;
        public List<StrainSample> Strains = new List<StrainSample>();
    }

    public sealed class HardSection
    {
        public int StartMs { get; }
        public int EndMs { get; }
        public int PeakMs { get; }
        public double Peak { get; }

        public HardSection(int startMs, int endMs, int peakMs, double peak)
        {
            StartMs = startMs;
            EndMs = endMs;
            PeakMs = peakMs;
            Peak = peak;
        }
    }
}
