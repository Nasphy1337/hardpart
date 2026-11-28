using System;
using System.Collections.Generic;
using System.IO;
using osu_trainer;

static class Program
{
    static int failures;

    static void Main()
    {
        OwnTagOnly();
        NewMapPicksTheStrongestPeak();
        ManualRangeFollowsTheRate();
        FlatMapStaysPartial();
        TwoPeaks();
        EqualSectionsOnDenseBackground();
        LeadStaysBeforeTheSpike();
        BreakStopsTheSection();
        LongStreamStaysInsideTheHardPart();
        ReleaseVersions();
        if (failures > 0)
        {
            Console.Error.WriteLine(failures + " failed");
            Environment.Exit(1);
        }
        Console.WriteLine("ok");
    }

    static void OwnTagOnly()
    {
        string root = Path.Combine(Path.GetTempPath(), "hardpart-maps-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            string own = Path.Combine(root, "own.osu");
            string named = Path.Combine(root, "named.osu");
            string foreign = Path.Combine(root, "foreign.osu");
            File.WriteAllText(own, "Version:Insane 1.2x\nTags:osutrainer hardpart\n");
            File.WriteAllText(named, "Version:Insane spike 1.2x (180bpm)\nTags:osutrainer\n");
            File.WriteAllText(foreign, "Version:Final Cut 1.2x\nTags:osutrainer\n");
            Check(TrainerMaps.IsTrainerDifficulty(own, root), "hardpart tag");
            Check(!TrainerMaps.IsTrainerDifficulty(named, root), "spike in the name is not enough");
            Check(!TrainerMaps.IsTrainerDifficulty(foreign, root), "final cut stays");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    static void NewMapPicksTheStrongestPeak()
    {
        var cut = new CutSelection();
        var samples = Line(0, 120000);
        var weak = new HardSection(10000, 20000, 15000, 5);
        var strong = new HardSection(80000, 90000, 85000, 20);
        cut.Load(samples, new List<HardSection> { weak, strong });
        cut.ClickHump(0);
        Check(cut.Selected == 0, "the weaker peak can be selected");
        cut.ResetMap();
        cut.Load(samples, new List<HardSection> { weak, strong });
        Check(cut.Selected == 1, "a new map starts on the strongest peak, got " + cut.Selected);
        Check(cut.HighlightStart == 80000, "the highlight is that peak");
    }

    static void ManualRangeFollowsTheRate()
    {
        var cut = new CutSelection();
        cut.Load(Line(0, 180000), new List<HardSection>());
        cut.Drag(140000, 170000);
        Check(cut.Manual, "the drag is a manual cut");
        cut.Load(Line(0, 120000), new List<HardSection>());
        Check(cut.Manual, "the cut stays manual after the rate change");
        Check(cut.HighlightStart == 93333, "start follows the rate, got " + cut.HighlightStart);
        Check(cut.HighlightEnd == 113333, "end follows the rate, got " + cut.HighlightEnd);
    }

    static List<StrainSample> Line(int start, int end)
    {
        return new List<StrainSample>
        {
            new StrainSample { TimeMs = start, Aim = 1, Speed = 1 },
            new StrainSample { TimeMs = end, Aim = 1, Speed = 1 }
        };
    }

    static void FlatMapStaysPartial()
    {
        var samples = new List<StrainSample>();
        for (int t = 0; t <= 180000; t += 500)
            samples.Add(new StrainSample { TimeMs = t, Aim = 1, Speed = 1 });
        var found = HardPart.FindAll(samples, null);
        Check(found.Count > 0, "flat map still has a section");
        foreach (var section in found)
            Check(section.EndMs - section.StartMs < 180000, "flat map is not the whole song");
    }

    static void TwoPeaks()
    {
        var samples = new List<StrainSample>();
        for (int t = 0; t <= 240000; t += 500)
        {
            double spike = 0;
            if (Math.Abs(t - 30000) < 2000)
                spike = 40;
            if (Math.Abs(t - 150000) < 2000)
                spike = 50;
            samples.Add(new StrainSample { TimeMs = t, Aim = 1 + spike, Speed = 1 });
        }
        var found = HardPart.FindAll(samples, null);
        Check(found.Count >= 1 && found.Count <= 2, "one or two sections, got " + found.Count);
        bool coversBigSpike = false;
        foreach (var section in found)
        {
            Check(section.EndMs - section.StartMs < 240000, "section is not the whole song");
            if (section.StartMs <= 150000 && section.EndMs >= 150000)
                coversBigSpike = true;
        }
        Check(coversBigSpike, "the stronger spike stays inside a section");
    }

    static void EqualSectionsOnDenseBackground()
    {
        var samples = new List<StrainSample>();
        for (int t = 0; t <= 180000; t += 100)
        {
            double aim = 8;
            if (t >= 40000 && t <= 48000)
                aim = 14;
            if (t >= 120000 && t <= 128000)
                aim = 14;
            samples.Add(new StrainSample { TimeMs = t, Aim = aim, Speed = 2 });
        }
        var found = HardPart.FindAll(samples, null);
        Check(Covers(found, 44000), "first equal section");
        Check(Covers(found, 124000), "second equal section");
    }

    static void LeadStaysBeforeTheSpike()
    {
        var samples = new List<StrainSample>();
        for (int t = 0; t <= 90000; t += 200)
        {
            double aim = t >= 40000 && t <= 48000 ? 30 : 1;
            samples.Add(new StrainSample { TimeMs = t, Aim = aim, Speed = 1 });
        }
        var found = HardPart.FindAll(samples, null);
        Check(found.Count == 1, "one jump section");
        if (found.Count == 1)
            Check(found[0].StartMs <= 40000 - 1500, "lead before the jumps, start " + found[0].StartMs);
    }

    static void BreakStopsTheSection()
    {
        var samples = new List<StrainSample>();
        for (int t = 0; t <= 90000; t += 200)
        {
            double aim = t >= 40000 && t <= 50000 ? 30 : 1;
            samples.Add(new StrainSample { TimeMs = t, Aim = aim, Speed = 1 });
        }
        int[] breaks = { 25000, 36000 };
        var found = HardPart.FindAll(samples, null, breaks);
        Check(found.Count == 1, "section after the break");
        if (found.Count == 1)
        {
            Check(found[0].StartMs >= 36000, "does not enter the break, start " + found[0].StartMs);
            Check(found[0].StartMs <= 40000, "still reaches the jumps");
        }
    }

    static void LongStreamStaysInsideTheHardPart()
    {
        var samples = new List<StrainSample>();
        for (int t = 0; t <= 180000; t += 200)
        {
            double aim = 4;
            if (t >= 21000 && t <= 111000)
                aim = 24;
            if (t >= 100000 && t <= 104000)
                aim = 30;
            samples.Add(new StrainSample { TimeMs = t, Aim = aim, Speed = 1 });
        }
        var found = HardPart.FindAll(samples, null);
        bool covered = false;
        foreach (var section in found)
        {
            if (section.StartMs > 102000 || section.EndMs < 102000)
                continue;
            covered = true;
            Check(section.EndMs <= 111000, "easy ending stays out, end " + section.EndMs);
            Check(section.StartMs >= 21000 - 2500, "start stays by the stream, start " + section.StartMs);
            Check(section.EndMs - section.StartMs <= (int)(180000 * 0.45) + 500, "length cap");
        }
        Check(covered, "the late peak stays inside a section");
    }

    static void ReleaseVersions()
    {
        Check(ReleaseVersion.IsNewer("v1.8.1-hardpart", "1.8.0 hardpart"), "newer patch");
        Check(!ReleaseVersion.IsNewer("v1.8.0-hardpart", "1.8.0 hardpart"), "same release");
        Check(!ReleaseVersion.IsNewer("v1.8-hardpart", "1.8.0 hardpart"), "missing patch is zero");
        Check(ReleaseVersion.IsNewer("v2.0.0", "1.8.0 hardpart"), "newer major");
        Check(!ReleaseVersion.IsNewer("notes", "1.8.0 hardpart"), "tag without a number");
    }

    static bool Covers(List<HardSection> sections, int time)
    {
        foreach (var section in sections)
        {
            if (section.StartMs <= time && section.EndMs >= time)
                return true;
        }
        return false;
    }

    static void Check(bool ok, string name)
    {
        if (ok)
            return;
        failures++;
        Console.Error.WriteLine("FAIL " + name);
    }
}
