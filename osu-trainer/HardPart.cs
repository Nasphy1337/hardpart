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
        const double ValleyFraction = 0.85;
        const double LocalRise = 1.15;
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

        public static List<HardSection> FindAll(IList<StrainSample> samples, IList<int> marks, IList<int> breaks = null)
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

            var standout = new List<int>();
            foreach (int peak in peaks)
            {
                double baseline = Shoulder(coarse, peak);
                if (baseline <= 0 || coarse[peak] >= baseline * LocalRise)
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

                int contourStart = (int)Math.Round(samples[from].TimeMs);
                int contourEnd = (int)Math.Round(samples[to].TimeMs);
                int start = contourStart - LeadInMs;
                int end = contourEnd + LeadOutMs;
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
                    int boxStart = contourStart < mapStart ? mapStart : contourStart;
                    int boxEnd = contourEnd > mapEnd ? mapEnd : contourEnd;
                    if (boxEnd - boxStart >= maxLen)
                    {
                        start = peakMs - maxLen / 2;
                        end = start + maxLen;
                        if (end > boxEnd)
                        {
                            end = boxEnd;
                            start = end - maxLen;
                        }
                        if (start < boxStart)
                        {
                            start = boxStart;
                            end = start + maxLen;
                        }
                        if (start < boxStart)
                            start = boxStart;
                        if (end > boxEnd)
                            end = boxEnd;
                    }
                    else
                    {
                        start = boxStart;
                        end = boxEnd;
                        int spare = maxLen - (end - start);
                        int leadIn = LeadInMs < spare ? LeadInMs : spare;
                        start -= leadIn;
                        spare -= leadIn;
                        int leadOut = LeadOutMs < spare ? LeadOutMs : spare;
                        end += leadOut;
                        if (start < mapStart)
                            start = mapStart;
                        if (end > mapEnd)
                            end = mapEnd;
                    }
                    if (start > peakMs)
                        start = peakMs;
                    if (end < peakMs)
                        end = peakMs;
                }
                CutBreaks(ref start, ref end, peakMs, breaks);
                int earliest = AfterBreak(peakMs, mapStart, breaks);
                int lead = FirstHardTime(samples, peak) - LeadInMs;
                if (lead < earliest)
                    lead = earliest;
                if (start > lead)
                {
                    if (end - lead <= maxLen)
                        start = lead;
                    else
                        start = end - maxLen;
                    if (start < earliest)
                        start = earliest;
                }
                if (start < mapStart)
                    start = mapStart;
                if (start > peakMs)
                    start = peakMs;
                if (end <= peakMs)
                    end = Math.Min(mapEnd, peakMs + LeadOutMs);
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

        static double Shoulder(double[] smooth, int peak)
        {
            double left = smooth[peak];
            for (int i = peak - 1; i >= 0; i--)
            {
                if (smooth[i] > smooth[peak])
                    break;
                if (smooth[i] < left)
                    left = smooth[i];
            }
            double right = smooth[peak];
            for (int i = peak + 1; i < smooth.Length; i++)
            {
                if (smooth[i] > smooth[peak])
                    break;
                if (smooth[i] < right)
                    right = smooth[i];
            }
            return Math.Max(left, right);
        }

        static void CutBreaks(ref int start, ref int end, int peakMs, IList<int> breaks)
        {
            if (breaks == null)
                return;
            for (int i = 0; i + 1 < breaks.Count; i += 2)
            {
                int open = Math.Min(breaks[i], breaks[i + 1]);
                int close = Math.Max(breaks[i], breaks[i + 1]);
                if (peakMs >= open && peakMs <= close)
                    continue;
                if (close <= start || open >= end)
                    continue;
                if (close <= peakMs)
                    start = Math.Max(start, close);
                else if (open >= peakMs)
                    end = Math.Min(end, open);
            }
        }

        static int FirstHardTime(IList<StrainSample> samples, int peak)
        {
            double high = samples[peak].Total;
            double low = high;
            int seen = 0;
            for (int i = peak; i >= 0 && seen < 40; i--, seen++)
            {
                if (samples[i].Total < low)
                    low = samples[i].Total;
            }
            double cut = low + (high - low) * 0.5;
            if (cut >= high)
                return (int)Math.Round(samples[peak].TimeMs);
            int hard = peak;
            for (int i = peak; i >= 0; i--)
            {
                if (samples[i].Total < cut)
                    break;
                hard = i;
            }
            return (int)Math.Round(samples[hard].TimeMs);
        }

        static int AfterBreak(int peakMs, int mapStart, IList<int> breaks)
        {
            int limit = mapStart;
            if (breaks == null)
                return limit;
            for (int i = 0; i + 1 < breaks.Count; i += 2)
            {
                int close = Math.Max(breaks[i], breaks[i + 1]);
                if (close <= peakMs && close > limit)
                    limit = close;
            }
            return limit;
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
