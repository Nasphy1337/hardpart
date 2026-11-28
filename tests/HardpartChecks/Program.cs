using System;
using System.Collections.Generic;
using osu_trainer;

static class Program
{
    static int failures;

    static void Main()
    {
        CutWords();
        FlatMapStaysPartial();
        TwoPeaks();
        EqualSectionsOnDenseBackground();
        LeadStaysBeforeTheSpike();
        BreakStopsTheSection();
        ReleaseVersions();
        if (failures > 0)
        {
            Console.Error.WriteLine(failures + " failed");
            Environment.Exit(1);
        }
        Console.WriteLine("ok");
    }

    static void CutWords()
    {
        Check(TrainerMaps.HasCutWord("Insane spike 1.2x (180bpm) AR9.5"), "spike before rate");
        Check(TrainerMaps.HasCutWord("Insane onward"), "onward");
        Check(TrainerMaps.HasCutWord("Insane cut 0.8x (140bpm)"), "cut before rate");
        Check(!TrainerMaps.HasCutWord("Insane 1.2x (180bpm) AR9.5"), "rate only");
        Check(!TrainerMaps.HasCutWord("spikes"), "not the whole word");
        Check(!TrainerMaps.HasCutWord(""), "empty");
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
