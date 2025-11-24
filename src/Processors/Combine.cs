using System.Diagnostics;
using OpenDictionary.Classes;

namespace OpenDictionary.Processors;

public static class Combine
{
    static Data dt;
    static ulong wordCount = 0;
    static int _maxBigramCount = 0;
    static Process proc = Process.GetCurrentProcess();

    static Combine()
    {
        dt = Program.data;
        _maxBigramCount = dt.CreateBigrams ? dt.MaxBigramCount * 3 : 0;
    }

    public static bool CombineFragments(CancellationToken token)
    {
        Stopwatch watch = Stopwatch.StartNew();
        Program.ProgressMessage("Merging words...");

        if (!Directory.Exists(dt.fragmentDir))
        {
            Program.ErrorMessage("Error : No fragment files were found");
            return false;
        }
        string[] files = Directory.GetFiles(dt.fragmentDir);
        if (files.Count() == 0)
        {
            Program.ErrorMessage("Error : No fragment files were found");
            return false;
        }

        CombineFiles(files, token);

        Directory.Delete(dt.fragmentDir, true);
        proc = Process.GetCurrentProcess();
        watch.Stop();
        var elapsed = watch.Elapsed;
        Program.ProgressMessage($"\nMerging finished in {elapsed}");
        Program.ProgressMessage($"Maximum used memory: {proc.PeakWorkingSet64 / (1024 * 1024)}MB");
        Program.ProgressMessage($"Total word count: {wordCount}");
        Program.ProgressMessage("-------------------------------------\n");
        return true;
    }

    public static string CombineFiles(string[] files, CancellationToken token)
    {
        dt.combineOutput = Utils.FileName(dt.frequencyDir + "Frequency_", ".txt", true);
        if (!dt.AutoRun)
        {
            Program.ProgressMessage("Merging words...");
        }

        foreach (char c in dt.LanguageLetters)
        {
            Program.ProgressMessage($"  current letter: {c}");
            dt.Words = new Dictionary<string, WordFreq>();
            foreach (string file in files)
            {
                using (StreamReader sr = File.OpenText(file))
                {
                    string line = "";
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (line.StartsWith(c))
                        {
                            AddToDict(Utils.LineToWord(line), _maxBigramCount);
                        }
                    }
                }
            }
            dt.Words = dt.Words.OrderBy(w => w.Key).ToDictionary();

            using (StreamWriter sw = File.AppendText(dt.combineOutput))
            {
                foreach (KeyValuePair<string, WordFreq> kvp in dt.Words)
                {
                    if (!dt.Checklist.Contains(kvp.Value.Word))
                    {
                        if (kvp.Value.Freq <= dt.CuttingFrequency)
                            continue;

                        if (kvp.Value.Word.Contains('-') && kvp.Value.Word.Contains('\''))
                            if (kvp.Value.Freq <= dt.CuttingFrequency * 10)
                                continue;
                    }
                    wordCount++;
                    sw.WriteLine(kvp.Value);
                }
            }
            dt.Words = new Dictionary<string, WordFreq>();
        }

        if (!dt.AutoRun)
        {
            Program.ProgressMessage("Merging Finished");
            Program.AlertMessage("Do you want to remove old files?  [Y/n]");
            if (Console.ReadKey().Key == ConsoleKey.Y)
            {
                foreach (string file in files)
                {
                    File.Delete(file);
                }
            }
            Console.WriteLine();
        }
        return dt.combineOutput;
    }

    public static void AddToDict(WordFreq word, int maxBigramCount)
    {
        if (word == null)
            return;

        if (dt.Words.ContainsKey(word.Word))
        {
            dt.Words[word.Word].Freq += word.Freq;

            if (dt.CreateBigrams && maxBigramCount != 0)
            {
                Dictionary<string, uint> bigrams = CombineBigrams(word.Bigrams, dt.Words[word.Word].Bigrams);

                if (bigrams.Count > maxBigramCount)
                {
                    Dictionary<string, uint> smallDict = new Dictionary<string, uint>();
                    int i = 0;
                    foreach (KeyValuePair<string, uint> kvp in bigrams)
                    {
                        i++;
                        smallDict.Add(kvp.Key, kvp.Value);
                        if (i >= maxBigramCount)
                            break;
                    }
                    dt.Words[word.Word].Bigrams = smallDict;
                }
                else
                    dt.Words[word.Word].Bigrams = bigrams;
            }
            else
                dt.Words[word.Word].Bigrams = new Dictionary<string, uint>();
        }
        else
        {
            if (word.Bigrams != null && dt.CreateBigrams && maxBigramCount != 0)
            {
                word.Bigrams = (from entry in word.Bigrams orderby entry.Value descending select entry).ToDictionary();
                if (word.Bigrams.Count > maxBigramCount)
                {
                    Dictionary<string, uint> smallDict = new Dictionary<string, uint>();
                    int i = 0;
                    foreach (KeyValuePair<string, uint> kvp in word.Bigrams)
                    {
                        i++;
                        smallDict.Add(kvp.Key, kvp.Value);
                        if (i >= maxBigramCount)
                            break;
                    }
                    word.Bigrams = smallDict;
                }
            }
            else
                word.Bigrams = new Dictionary<string, uint>();

            dt.Words.Add(word.Word, word);
        }
    }

    public static Dictionary<string, uint> CombineBigrams(Dictionary<string, uint> b1, Dictionary<string, uint> b2)
    {
        Dictionary<string, uint> dictionary = new Dictionary<string, uint>();

        if (b2 == null && b1 == null)
            return dictionary;
        else if (b2 == null && b1 != null)
            return (from entry in b1 orderby entry.Value descending select entry).ToDictionary();
        else if (b2 != null && b1 == null)
            return (from entry in b2 orderby entry.Value descending select entry).ToDictionary();

        b1.ToList().ForEach((kvp) =>
            {
                if (b2.ContainsKey(kvp.Key))
                {
                    dictionary.Add(kvp.Key, kvp.Value + b2[kvp.Key]);
                    b2.Remove(kvp.Key);
                }
                else
                {
                    dictionary.Add(kvp.Key, kvp.Value);
                }
            });

        if (b2 != null)
            b2.ToList().ForEach((kvp) =>
            {
                dictionary.Add(kvp.Key, kvp.Value);
            });

        return (from entry in dictionary orderby entry.Value descending select entry).ToDictionary();
    }

    public static void PreCheck()
    {
        if (Directory.Exists(dt.frequencyDir))
        {
            string[] files = Directory.GetFiles(dt.frequencyDir, "*.txt");

            if (files.Length > 0)
            {
                Program.AlertMessage("Files from a previous run were found, do you want to delete them?  [Y/n]");
                if (Console.ReadKey().Key == ConsoleKey.Y)
                {
                    foreach (string file in files)
                    {
                        File.Delete(file);
                    }
                }
                Console.WriteLine();
            }
        }
    }
}