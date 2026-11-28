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

    static void Check(bool ok, string name)
    {
        if (ok)
            return;
        failures++;
        Console.Error.WriteLine("FAIL " + name);
    }
}
