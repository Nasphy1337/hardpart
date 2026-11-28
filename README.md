# Hardpart

Practice only the hard part of an osu! map. A fork of [osu!trainer](https://github.com/FunOrange/osu-trainer).

**[Download for Windows](https://github.com/Nasphy1337/hardpart/releases/latest)**

![Spike on Galaxy Collapse](docs/spike.gif)

## What it does

- Changes AR, OD, CS, HP, and BPM on the selected map, like the original trainer.
- Calculates pp with [oppai-ng](https://github.com/Francesco149/oppai-ng) on your computer and draws a strain graph. oppai-ng 4.1.0 uses an older formula, so its pp and star values differ from the ones osu! shows now.
- **Spike** keeps only the hard part. **Onward** cuts everything before it and leaves the rest of the map. Dragging a handle on the graph switches the button to **Cut**. The difficulty name includes the time range, so a second cut does not replace the first.
- If [tosu](https://github.com/tosuapp/tosu) is running, gameplay replaces the graph with the current pp, the mods, and a thin progress bar. Without tosu, the graph stays.
- **Remove trainer maps**, under More, moves this fork's difficulties to the Recycle Bin. New ones are tagged `hardpart`. Search `hardpart` in osu! to find them.

<p>
  <img src="docs/main.png" width="270" alt="Spike">
  <img src="docs/cut.png" width="270" alt="Cut">
  <img src="docs/live.png" width="270" alt="Live pp">
</p>

This repository is [Nasphy1337/hardpart](https://github.com/Nasphy1337/hardpart), a fork of FunOrange/osu-trainer v1.8.0, commit `c804554`. It edits the difficulty of an osu! standard beatmap. It does not play the map for you and it does not modify the osu! client. It does not replace the upstream releases.

## Safety

- The program is not code-signed. Windows SmartScreen warns on every new build. That warning means the file has no publisher signature.
- To see which map osu! has open, the trainer reads osu! memory, as the original osu-trainer does. It does not write into that memory and it does not click for you.
- Map pp is calculated by a local oppai binary. Live numbers come only from tosu at `127.0.0.1:24050`. If tosu is not running, nothing goes out on the network for pp.
- Startup asks GitHub for a newer release when `version.txt` says `check for updates: true`. The program folder is replaced only after you press Update, and `userprofiles.txt` is left in place. The published copy says `true`. Set that line to `false` to stop the checks.
- **Remove trainer maps** shows the list first. A file is moved to the Recycle Bin only when it is inside the Songs folder and its `Tags` line contains the whole word `hardpart`. The shared `osutrainer` tag is not enough, so a difficulty named `cut`, `spike`, or `onward` by the original trainer stays. A similar difficulty name is not enough.
- **Delete Unused MP3s** does not delete beatmaps. It moves an mp3 to the Recycle Bin only when the trainer recorded it and no `.osu` in that song folder still names it in `AudioFilename`.

## Run it

Windows 10 or 11, with .NET Framework 4.8.

The build is attached to the release:

https://github.com/Nasphy1337/hardpart/releases/download/v1.8.3-hardpart/hardpart-1.8.3-windows.zip

1. Unzip the whole folder.
2. Run `osu-trainer.exe`. If SmartScreen asks, open **More info** and choose **Run anyway**.
3. If your songs are not next to `osu!.exe`, set the folder with Songs Folder.
4. Open a standard map in osu!, or drag a `.osu` file onto `osu-trainer.exe`. oppai does not rate taiko, catch, or mania.

Default hotkeys, all with Ctrl+Shift: create map `X`, Spike `Q`, Onward `W`, remove trainer maps `R`. Change them in Edit Hotkeys.

## Build

The beatmap parser is vendored in `osu-trainer/submodules/FsBeatmapParser`. It started from [FsBeatmapParser](https://github.com/FunOrange/FsBeatmapParser) commit `58986c6` and adds `KeepBetween`, `SectionMarks`, and `BreakSpans`.

On Windows, with the .NET Framework 4.8 targeting pack:

```bash
dotnet build osu-trainer/osu-trainer.csproj -c Release
```

The program is `osu-trainer/bin/Release/osu-trainer.exe`. Global hotkeys and osu! memory reading work on Windows.

## Licenses

The original interface was made by [Craftplacer](https://github.com/Craftplacer).

- [Font Awesome](https://fontawesome.com/), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- [Comfortaa](https://fonts.google.com/specimen/Comfortaa), [Open Font License](https://scripts.sil.org/cms/scripts/page.php?site_id=nrsi&id=OFL)
- [osu-resources](https://github.com/ppy/osu-resources), [CC BY-NC 4.0](https://creativecommons.org/licenses/by-nc/4.0/legalcode)
- [oppai-ng](https://github.com/Francesco149/oppai-ng), [Unlicense](https://github.com/Francesco149/oppai-ng/blob/master/UNLICENSE)
- [ProcessMemoryDataFinder](https://github.com/Piotrekol/ProcessMemoryDataFinder), [GPL-3.0](https://github.com/Piotrekol/ProcessMemoryDataFinder/blob/master/LICENSE)
- [LAME](https://lame.sourceforge.io/)
- [SoundTouch](https://www.surina.net/soundtouch/) (`soundstretch.exe`), LGPL-2.1 or later

The original osu-trainer repository has no license file. This fork does not add one license for the whole program: the memory reader is GPL-3.0, LAME is LGPL-2.0, SoundTouch is LGPL-2.1, and the osu! images in the same build are CC BY-NC 4.0. Those terms do not combine into a single license. The texts shipped with the build are in `licenses/`.

The downloaded copy leaves `check for updates` set to `true`.
