using System;
using System.Diagnostics;
using System.IO;
using NAudio.Wave;
using NAudio.Lame;
using NAudio.Vorbis;

namespace osu_trainer
{
    internal class SongSpeedChanger
    {
        public static void GenerateAudioFile(string inFile, string outFile, decimal effectiveMultiplier, bool changePitch = false, bool preDT = false, bool highQuality = false)
        {
            decimal DTCompensatedMultiplier = effectiveMultiplier / 1.5M;

            string ext = Path.GetExtension(inFile);
            string temp1 = Path.Combine(Guid.NewGuid().ToString() + ext); // audio copy
            string temp2 = Path.Combine(Guid.NewGuid().ToString() + ".wav"); // decoded wav
            string temp3 = Path.Combine(Guid.NewGuid().ToString() + ".wav"); // stretched file

            try
            {
                File.Copy(inFile, temp1);

                if (ext.ToLower() == ".mp3")
                {
                    using (Mp3FileReader mp3 = new Mp3FileReader(temp1))
                    using (WaveStream wav = WaveFormatConversionStream.CreatePcmStream(mp3))
                        WaveFileWriter.CreateWaveFile(temp2, wav);
                }
                else if (ext.ToLower() == ".ogg")
                {
                    using (VorbisWaveReader vorbis = new VorbisWaveReader(temp1))
                        WaveFileWriter.CreateWaveFile(temp2, vorbis.ToWaveProvider16());
                }
                else
                {
                    throw new Exception($"audio file not supported: {ext}");
                }

                string quick = highQuality ? "" : "-quick";
                string naa = highQuality ? "" : "-naa";

                decimal multiplier = preDT ? DTCompensatedMultiplier : effectiveMultiplier;
                string tempo = $"-tempo={(multiplier - 1) * 100}";

                decimal cents = (decimal)(1200.0 * Math.Log((double)effectiveMultiplier) / Math.Log(2));
                decimal semitones = cents / 100.0M;
                string pitch = changePitch ? $"-pitch={semitones}" : "";

                Process soundstretch = new Process();
                soundstretch.StartInfo.FileName = Path.Combine("binaries", "soundstretch.exe");
                soundstretch.StartInfo.Arguments = $"\"{temp2}\" \"{temp3}\" {quick} {naa} {tempo} {pitch}";
                Console.WriteLine(soundstretch.StartInfo.Arguments);
                soundstretch.StartInfo.UseShellExecute = false;
                soundstretch.StartInfo.CreateNoWindow = true;
                soundstretch.Start();
                if (!soundstretch.WaitForExit(120000))
                {
                    try
                    {
                        soundstretch.Kill();
                    }
                    catch (Exception)
                    {
                    }
                    throw new Exception("soundstretch timed out");
                }

                string partial = outFile + ".part";
                using (var wav = new WaveFileReader(temp3))
                using (var mp3 = new LameMP3FileWriter(partial, wav.WaveFormat, highQuality ? LAMEPreset.STANDARD : LAMEPreset.MEDIUM))
                    wav.CopyTo(mp3);
                if (File.Exists(outFile))
                    File.Delete(outFile);
                File.Move(partial, outFile);
            }
            finally
            {
                TryDelete(temp1);
                TryDelete(temp2);
                TryDelete(temp3);
                TryDelete(outFile + ".part");
            }
        }

        static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception)
            {
            }
        }
    }
}