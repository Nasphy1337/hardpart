using System;
using System.Collections.Generic;

namespace osu_trainer
{
    static class HardPart
    {
        const double PeakWindowMs = 4000;
        const double EdgeWindowMs = 1500;
        const double EdgeFraction = 0.80;
        const double MaxShare = 0.45;
        const double CandidateFraction = 0.85;
        const double ValleyFraction = 0.50;
        const double MedianMultiple = 2;
        const double NearEqualFraction = 0.90;
        const int LeadInMs = 2000;
        const int LeadOutMs = 1500;
        const int MinimumMs = 8000;
        const int SnapWindowMs = 8000;
        const int MinGapFloorMs = 20000;
        const int ShortMapMs = 120000;

        public static HardSection Find(IList<StrainSample> samples, IList<int> marks = null)
        {
            var all = FindAll(samples, marks);
            HardSection best = null;
            foreach (var section in all)
            {
                if (best == null || section.Peak > best.Peak)
                    best = section;
            }
            return best;
        }

        public static List<HardSection> FindAll(IList<StrainSample> samples, IList<int> marks)
        {
            var sections = new List<HardSection>();
            if (samples == null || samples.Count < 2)
                return sections;

            var coarse = Smooth(samples, PeakWindowMs);
            var fine = Smooth(samples, EdgeWindowMs);
            int count = samples.Count;
            int global = IndexOfMax(coarse);
            double globalPeak = coarse[global];
            if (globalPeak <= 0)
                return sections;

            int mapStart = (int)Math.Round(samples[0].TimeMs);
            int mapEnd = (int)Math.Round(samples[count - 1].TimeMs);
            int duration = Math.Max(1, mapEnd - mapStart);
            int minGap = Math.Max(MinGapFloorMs, (int)(duration * 0.12));

            var peaks = new List<int>();
            for (int i = 1; i < count - 1; i++)
            {
                if (coarse[i] >= coarse[i - 1] && coarse[i] > coarse[i + 1] && coarse[i] >= globalPeak * CandidateFraction)
                    peaks.Add(i);
            }
            if (peaks.Count == 0)
                peaks.Add(global);

            double median = Median(coarse);
            var standout = new List<int>();
            foreach (int peak in peaks)
            {
                if (coarse[peak] >= median * MedianMultiple)
                    standout.Add(peak);
            }
            if (standout.Count == 0)
                standout.Add(global);

            standout.Sort((a, b) => samples[a].TimeMs.CompareTo(samples[b].TimeMs));
            var merged = Merge(coarse, samples, standout, minGap);
            var chosen = Pick(coarse, samples, merged, minGap, duration);

            foreach (int peak in chosen)
            {
                double threshold = fine[peak] * EdgeFraction;
                int from = peak;
                int to = peak;
                while (from > 0 && fine[from - 1] >= threshold)
                    from--;
                while (to < count - 1 && fine[to + 1] >= threshold)
                    to++;

                int start = (int)Math.Round(samples[from].TimeMs) - LeadInMs;
                int end = (int)Math.Round(samples[to].TimeMs) + LeadOutMs;
                if (end - start < MinimumMs)
                {
                    int mid = (start + end) / 2;
                    start = mid - MinimumMs / 2;
                    end = mid + MinimumMs / 2;
                }
                int peakMs = (int)Math.Round(samples[peak].TimeMs);
                start = SnapDown(start, peakMs, marks);
                end = SnapUp(end, peakMs, marks);
                if (start < mapStart)
                    start = mapStart;
                if (end > mapEnd)
                    end = mapEnd;
                int maxLen = MaxLength(duration);
                bool whole = start <= mapStart && end >= mapEnd && duration > MinimumMs;
                if (end - start > maxLen || whole)
                {
                    start = peakMs - maxLen / 2;
                    end = start + maxLen;
                    if (start < mapStart)
                    {
                        start = mapStart;
                        end = start + maxLen;
                    }
                    if (end > mapEnd)
                    {
                        end = mapEnd;
                        start = end - maxLen;
                    }
                    if (start < mapStart)
                        start = mapStart;
                    if (end > mapEnd)
                        end = mapEnd;
                }
                if (end - start < 1000)
                    continue;
                sections.Add(new HardSection(start, end, peakMs, coarse[peak]));
            }
            return sections;
        }

        public static int SnapDown(int edge, int peakMs, IList<int> marks)
        {
            if (marks == null)
                return edge;
            int best = edge;
            int bestDist = SnapWindowMs + 1;
            foreach (int mark in marks)
            {
                if (mark >= peakMs || mark > edge)
                    continue;
                int dist = edge - mark;
                if (dist <= SnapWindowMs && dist < bestDist)
                {
                    best = mark;
                    bestDist = dist;
                }
            }
            return best;
        }

        public static int SnapUp(int edge, int peakMs, IList<int> marks)
        {
            if (marks == null)
                return edge;
            int best = edge;
            int bestDist = SnapWindowMs + 1;
            foreach (int mark in marks)
            {
                if (mark <= peakMs || mark < edge)
                    continue;
                int dist = mark - edge;
                if (dist <= SnapWindowMs && dist < bestDist)
                {
                    best = mark;
                    bestDist = dist;
                }
            }
            return best;
        }

        static List<int> Merge(double[] smooth, IList<StrainSample> samples, List<int> peaks, int minGap)
        {
            var merged = new List<int>();
            foreach (int peak in peaks)
            {
                if (merged.Count == 0)
                {
                    merged.Add(peak);
                    continue;
                }
                int previous = merged[merged.Count - 1];
                int gap = (int)Math.Round(samples[peak].TimeMs - samples[previous].TimeMs);
                if (gap < minGap || !Separated(smooth, previous, peak))
                {
                    if (smooth[peak] > smooth[previous])
                        merged[merged.Count - 1] = peak;
                }
                else
                {
                    merged.Add(peak);
                }
            }
            return merged;
        }

        static List<int> Pick(double[] smooth, IList<StrainSample> samples, List<int> merged, int minGap, int duration)
        {
            var ranked = new List<int>(merged);
            ranked.Sort((a, b) => smooth[b].CompareTo(smooth[a]));
            int cap = Cap(duration);
            var kept = new List<int>();
            foreach (int peak in ranked)
            {
                if (kept.Count >= cap)
                    break;
                if (Apart(samples, kept, peak, minGap))
                    kept.Add(peak);
            }
            if (kept.Count == 0 && ranked.Count > 0)
                kept.Add(ranked[0]);
            if (cap == 1)
            {
                int best = kept[0];
                foreach (int peak in ranked)
                {
                    if (peak == best || smooth[peak] < smooth[best] * NearEqualFraction)
                        continue;
                    if (!Apart(samples, kept, peak, minGap) || !Separated(smooth, best, peak))
                        continue;
                    kept.Add(peak);
                    break;
                }
            }
            kept.Sort((a, b) => samples[a].TimeMs.CompareTo(samples[b].TimeMs));
            return kept;
        }

        static int MaxLength(int durationMs)
        {
            int share = (int)(durationMs * MaxShare);
            if (share >= MinimumMs)
                return Math.Min(share, Math.Max(MinimumMs, durationMs - 1000));
            return Math.Min(MinimumMs, Math.Max(1000, durationMs - 1000));
        }

        static int Cap(int durationMs)
        {
            if (durationMs < ShortMapMs)
                return 1;
            if (durationMs < 240000)
                return 2;
            if (durationMs < 420000)
                return 3;
            return 4;
        }

        static bool Apart(IList<StrainSample> samples, List<int> kept, int peak, int minGap)
        {
            foreach (int other in kept)
            {
                int gap = (int)Math.Abs(Math.Round(samples[peak].TimeMs - samples[other].TimeMs));
                if (gap < minGap)
                    return false;
            }
            return true;
        }

        static bool Separated(double[] smooth, int left, int right)
        {
            int from = Math.Min(left, right);
            int to = Math.Max(left, right);
            double floor = Math.Min(smooth[left], smooth[right]) * ValleyFraction;
            for (int i = from; i <= to; i++)
            {
                if (smooth[i] <= floor)
                    return true;
            }
            return false;
        }

        static int IndexOfMax(double[] values)
        {
            int best = 0;
            for (int i = 1; i < values.Length; i++)
            {
                if (values[i] > values[best])
                    best = i;
            }
            return best;
        }

        static double Median(double[] values)
        {
            var copy = new double[values.Length];
            Array.Copy(values, copy, values.Length);
            Array.Sort(copy);
            int mid = copy.Length / 2;
            if (copy.Length % 2 == 1)
                return copy[mid];
            return (copy[mid - 1] + copy[mid]) / 2;
        }

        static double[] Smooth(IList<StrainSample> samples, double windowMs)
        {
            int count = samples.Count;
            var prefix = new double[count + 1];
            for (int i = 0; i < count; i++)
                prefix[i + 1] = prefix[i] + samples[i].Total;

            var smooth = new double[count];
            int left = 0;
            int right = 0;
            for (int i = 0; i < count; i++)
            {
                double time = samples[i].TimeMs;
                while (time - samples[left].TimeMs > windowMs)
                    left++;
                if (right < i)
                    right = i;
                while (right + 1 < count && samples[right + 1].TimeMs - time <= windowMs)
                    right++;
                smooth[i] = (prefix[right + 1] - prefix[left]) / (right - left + 1);
            }
            return smooth;
        }
    }
}
