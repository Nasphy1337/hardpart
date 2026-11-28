using System;
using System.Collections.Generic;

namespace osu_trainer
{
    public enum CutKind
    {
        Spike,
        Onward,
        Manual
    }

    static class CutRanges
    {
        public static string Suffix(CutKind kind)
        {
            if (kind == CutKind.Manual)
                return " cut";
            if (kind == CutKind.Onward)
                return " onward";
            return " spike";
        }
    }

    sealed class CutSelection
    {
        public bool Manual { get; private set; }
        public int StartMs { get; private set; }
        public int EndMs { get; private set; }
        public int Selected { get; private set; } = -1;
        public List<HardSection> Sections { get; private set; } = new List<HardSection>();
        public int MapStart { get; private set; }
        public int MapEnd { get; private set; }

        public int ArrowStart => Manual ? StartMs : MapStart;

        public int ArrowEnd => Manual ? EndMs : MapEnd;

        public int HighlightStart
        {
            get
            {
                if (Manual)
                    return StartMs;
                if (Sections.Count == 0)
                    return MapStart;
                return Sections[Selected].StartMs;
            }
        }

        public int HighlightEnd
        {
            get
            {
                if (Manual)
                    return EndMs;
                if (Sections.Count == 0)
                    return MapEnd;
                return Sections[Selected].EndMs;
            }
        }

        public bool HasRange => HighlightEnd > HighlightStart;

        public void Load(IList<StrainSample> samples, IList<HardSection> sections)
        {
            Sections = sections == null ? new List<HardSection>() : new List<HardSection>(sections);
            if (samples != null && samples.Count > 0)
            {
                MapStart = (int)Math.Round(samples[0].TimeMs);
                MapEnd = (int)Math.Round(samples[samples.Count - 1].TimeMs);
            }
            else
            {
                MapStart = 0;
                MapEnd = 0;
            }
            if (Selected < 0 || Selected >= Sections.Count)
                Selected = Strongest();
            if (!Manual)
            {
                StartMs = MapStart;
                EndMs = MapEnd;
            }
        }

        public void ResetMap()
        {
            Manual = false;
            Selected = -1;
            Sections = new List<HardSection>();
            StartMs = 0;
            EndMs = 0;
        }

        public void ClickHump(int index)
        {
            if (index < 0 || index >= Sections.Count)
                return;
            Manual = false;
            Selected = index;
            StartMs = MapStart;
            EndMs = MapEnd;
        }

        public void Drag(int startMs, int endMs)
        {
            bool startMoved = startMs != StartMs;
            if (startMs < MapStart)
                startMs = MapStart;
            if (endMs > MapEnd)
                endMs = MapEnd;
            if (endMs < startMs + 1000)
            {
                if (startMoved)
                    startMs = Math.Max(MapStart, endMs - 1000);
                else
                    endMs = Math.Min(MapEnd, startMs + 1000);
            }
            if (AtEdges(startMs, endMs))
            {
                Manual = false;
                StartMs = MapStart;
                EndMs = MapEnd;
                if (Selected < 0 || Selected >= Sections.Count)
                    Selected = Strongest();
                return;
            }
            Manual = true;
            StartMs = startMs;
            EndMs = endMs;
        }

        public bool AtEdges(int startMs, int endMs)
        {
            int span = Math.Max(1, MapEnd - MapStart);
            int tolerance = Math.Max(400, span / 50);
            return startMs <= MapStart + tolerance && endMs >= MapEnd - tolerance;
        }

        int Strongest()
        {
            int best = 0;
            for (int i = 1; i < Sections.Count; i++)
            {
                if (Sections[i].Peak > Sections[best].Peak)
                    best = i;
            }
            return best;
        }
    }
}
