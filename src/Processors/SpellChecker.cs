using System.Data;
using System.Diagnostics;
using OpenDictionary.Classes;

namespace OpenDictionary.Processors;

public static class SpellChecker
{
    static Data dt;
    static int _maxBigramCount;
    static string dictDir;
    static string inputFile = null;
    static int wordCount = 0;
    static Process proc = Process.GetCurrentProcess();

    static string offensiveFile;
    static string possiblyOffensiveFile;
    static string shortcutsFile;
    static string abbreviationsFile;
    static string otherFile;
    static HashSet<string> offensive;
    static HashSet<string> possiblyOffensive;
    static HashSet<string> abbreviations;
    static HashSet<string> other;
    static Dictionary<string, string> shortcuts;

    static SpellChecker()
    {
        dt = Program.data;
        Program.ProgressMessage("Starting Spell Checker...");
        dictDir = Path.GetFullPath($"{Data.baseDir}..{Data.sp}Dictionaries{Data.sp}{dt.Lang}{Data.sp}");

        offensiveFile = $"{dictDir}Offensive.txt";
        possiblyOffensiveFile = $"{dictDir}PossiblyOffensive.txt";
        shortcutsFile = $"{dictDir}Shortcuts.txt";
        abbreviationsFile = $"{dictDir}Abbreviations.txt";
        otherFile = $"{dictDir}Include.txt";

        if (!Directory.Exists(dt.spellDir))
            Directory.CreateDirectory(dt.spellDir);

        dt.spellOutput = Utils.FileName(dt.spellDir + "SpellChecker", ".txt", true);

        offensive = LoadAndTrim(offensiveFile);
        possiblyOffensive = LoadAndTrim(possiblyOffensiveFile);
        abbreviations = LoadAndTrim(abbreviationsFile);
        other = LoadAndTrim(otherFile);
        shortcuts = LoadShortcuts(shortcutsFile);
        _maxBigramCount = dt.CreateBigrams ? dt.MaxBigramCount * 3 : 0;
    }

    public static bool CheckSpell(string iFile = null)
    {
        if (dt.AutoRun)
            inputFile = dt.combineOutput;
        else if (iFile != null)
            inputFile = iFile;

        if (inputFile == null || !File.Exists(inputFile))
        {
            Program.ErrorMessage("Error : Input file not found");
            return false;
        }

        Stopwatch watch = Stopwatch.StartNew();
        dt.Words = new Dictionary<string, WordFreq>();

        using (StreamReader sr = File.OpenText(inputFile))
        {
            string line = "";
            while ((line = sr.ReadLine()) != null)
            {
                CheckWord(Utils.LineToWord(line));
            }
        }

        // Sort
        dt.Words = dt.Words.OrderByDescending(x => x.Value.Freq).ToDictionary();

        // Bigrams check
        dt.Words.ToList().ForEach((kvp) =>
        {
            kvp.Value.Bigrams = BigramSpellCheck(kvp.Value.Bigrams);
        });

        // Write to disk
        using (StreamWriter sw = File.AppendText(dt.spellOutput))
        {
            foreach (KeyValuePair<string, WordFreq> kvp in dt.Words)
            {
                wordCount++;
                sw.WriteLine(kvp.Value);
                if (dt.MaximumWords > 0 && dt.MaximumWords == wordCount)
                    break;
            }
        }

        if (dt.AutoRun)
        {
            File.Delete(inputFile);
        }

        proc = Process.GetCurrentProcess();
        watch.Stop();
        var elapsedOne = watch.Elapsed;
        Console.WriteLine();
        Program.ProgressMessage($"Finished in {elapsedOne}. Maximum used memory: {proc.PeakWorkingSet64 / (1024 * 1024)}MB");
        Program.ProgressMessage($"Total correct words: {wordCount}");
        Program.ProgressMessage("------------------------------------------------------------------\n");
        return true;
    }

    public static void CheckWord(WordFreq wordFreq)
    {
        bool skipCasing = !dt.AllowUpperCase;
        string word = wordFreq.Word;
        bool include = false;

        if (abbreviations.Contains(word))
        {
            wordFreq.Flags |= WordFlags.Abbreviation;
            include = true;
            skipCasing = true;
        }
        if (other.Contains(word))
        {
            wordFreq.Flags |= WordFlags.CorrectSpell;
            include = true;
            skipCasing = true;
        }
        if (shortcuts.ContainsKey(word))
        {
            wordFreq.Shortcut = shortcuts[word];
            include = true;
            skipCasing = true;
        }

        if (skipCasing)
        {
            if (dt.Wl.Check(word))
            {
                wordFreq.Flags |= WordFlags.CorrectSpell;
                include = true;
            }
        }
        else
        {
            bool isCapitalCorrect = false;
            bool isLowerCorrect = false;
            bool changed = false;
            string minusFirst = word.Substring(1, word.Length - 1);
            string capital = word[0].ToString().ToUpper() + minusFirst.ToLower();

            if (dt.Wl.Check(word.ToLower()))
            {
                wordFreq.Flags |= WordFlags.CorrectSpell;
                include = true;
                isLowerCorrect = true;
            }
            if (dt.Wl.Check(capital))
            {
                wordFreq.Flags |= WordFlags.CorrectSpell;
                include = true;
                isCapitalCorrect = true;
            }

            if (isLowerCorrect && isCapitalCorrect)
            {
                if (char.IsUpper(word[0]))
                {
                    wordFreq.Word = word.ToLower();
                    changed = true;
                }
                if (dt.Lang.StartsWith("en") && wordFreq.Word == "i")
                    wordFreq.Word = "I";
            }
            else if (!isLowerCorrect && isCapitalCorrect && word != capital)
            {
                wordFreq.Word = capital;
                changed = true;
            }
            else if (isLowerCorrect && !isCapitalCorrect && word != word.ToLower())
            {
                wordFreq.Word = word.ToLower();
                changed = true;
            }
            else if (!include && char.IsUpper(word[0]))
            {
                wordFreq.Word = word.ToLower();
                changed = true;
            }

            if (changed)
            {
                if (abbreviations.Contains(word))
                {
                    wordFreq.Flags |= WordFlags.Abbreviation;
                    include = true;
                }
                if (other.Contains(word))
                {
                    wordFreq.Flags |= WordFlags.CorrectSpell;
                    include = true;
                }
                if (shortcuts.ContainsKey(word))
                {
                    wordFreq.Shortcut = shortcuts[word];
                    include = true;
                }
            }
        }

        if (offensive.Contains(word.ToLower()))
        {
            wordFreq.Flags |= WordFlags.Offensive;
            include = true;
        }
        if (possiblyOffensive.Contains(word.ToLower()))
        {
            wordFreq.Flags |= WordFlags.PossiblyOffensive;
            include = true;
        }

        if (include)
        {
            if (shortcuts.ContainsKey(word) && !wordFreq.Flags.HasFlag(WordFlags.CorrectSpell))
                wordFreq.Flags |= WordFlags.NotAWord;
            Combine.AddToDict(wordFreq, _maxBigramCount);
        }
    }

    public static Dictionary<string, uint> BigramSpellCheck(Dictionary<string, uint> bigrams)
    {
        Dictionary<string, uint> smallDict = new Dictionary<string, uint>();
        bigrams = (from entry in bigrams orderby entry.Value descending select entry).ToDictionary();
        int i = 0;
        foreach (KeyValuePair<string, uint> kvp in bigrams)
        {
            if (dt.Words.ContainsKey(kvp.Key))
            {
                if (dt.Words[kvp.Key].Shortcut != String.Empty && !dt.Words[kvp.Key].Flags.HasFlag(WordFlags.CorrectSpell))
                {
                    continue;
                }
                else
                {
                    i++;
                    smallDict.Add(kvp.Key, kvp.Value);
                }
            }

            if (i == dt.MaxBigramCount)
                break;
        }
        return smallDict;
    }

    private static HashSet<string> LoadAndTrim(string path)
    {
        HashSet<string> set = new HashSet<string>();
        if (File.Exists(path))
        {
            using (StreamReader sr = File.OpenText(path))
            {
                string line = "";
                while ((line = sr.ReadLine()) != null)
                {
                    if (line == "" || line == " " || line == "\n")
                        continue;
                    set.Add(line.Trim());
                }
            }
        }
        return set;
    }

    private static Dictionary<string, string> LoadShortcuts(string path)
    {
        if (File.Exists(path))
        {
            Dictionary<string, string> dic = new Dictionary<string, string>();
            using (StreamReader sr = File.OpenText(path))
            {
                string line = "";
                while ((line = sr.ReadLine()) != null)
                {
                    if (line == "" || line == " " || line == "\n")
                        continue;
                    string[] arr = line.Trim().Split('=');
                    if (arr.Length == 2)
                        dic.Add(arr[0], arr[1]);
                }
            }
            return dic;
        }
        return new Dictionary<string, string>();
    }
}