using System.Diagnostics;
using OpenDictionary.Classes;

namespace OpenDictionary.Processors;

public static class FinalEdit
{
    static Data dt;
    static string description;
    static string inputFile;
    public static ulong FrequencyScale { get; private set; }
    public static int Divider { get; private set; }
    public static int WordsCount { get; private set; }

    static FinalEdit()
    {
        dt = Program.data;
        description = $"{dt.LangWord} wordlist built with OpenDictionary";
    }

    public static bool Start(string file = null)
    {
        Program.ProgressMessage("Creating dictionary...");
        if (!dt.AutoRun)
        {
            if (file != null)
            {
                if (File.Exists(file))
                    inputFile = file;
                else
                {
                    Program.ErrorMessage("Error : File not found");
                    Program.AlertMessage(file);
                    return false;
                }
            }

            if (inputFile == null || !File.Exists(inputFile))
            {
                Program.ErrorMessage("Error : File not found");
                return false;
            }
        }

        string languageCode = dt.Lang.Replace("-", "_");
        string pathStart = Path.GetFullPath($"{Data.baseDir}..{Data.sp}Output{Data.sp}main_{languageCode}");
        string wordlistName = pathStart + ".combined";
        if (File.Exists(wordlistName))
            wordlistName = Utils.FileName(pathStart, ".combined", false);   // en_US_wordlist.combined || main_en_US.combined
        string unixTime = DateTimeOffset.Now.ToUnixTimeSeconds().ToString();
        string header = $"dictionary=main:{languageCode.ToLower()},locale={languageCode},description={description},date={unixTime},version={dt.Version}";

        List<WordFreq> list = new List<WordFreq>();
        if (dt.AutoRun)
        {
            dt.Words.ToList().ForEach((kvp) =>
                {
                    list.Add(kvp.Value);
                });
            dt.Words.Clear();
        }
        else
        {
            using (StreamReader sr = File.OpenText(inputFile))
            {
                string line = "";
                while ((line = sr.ReadLine()) != null)
                {
                    if (line.Length < 3)
                        continue;
                    list.Add(Utils.LineToWord(line));
                }
            }
            list = list.OrderByDescending(x => x.Freq).ToList();
        }
        if (dt.MaximumWords > 0 && list.Count > dt.MaximumWords)
                list.RemoveRange(dt.MaximumWords, list.Count - dt.MaximumWords);
        WordsCount = list.Count;
        if (WordsCount == 0)
        {
            Program.ErrorMessage("Error : There are no words to process. Exiting...");
            return false;
        }
        Divider = (int)(WordsCount / 235) + 1;
        ulong highFreq = list[0].Freq;
        ulong lowFreq = list[list.Count - 1].Freq;
        FrequencyScale = highFreq - lowFreq;

        using (StreamWriter sw = File.AppendText(wordlistName))
        {
            sw.WriteLine(header);
            foreach (WordFreq w in list)
            {
                sw.WriteLine(w.ToDictFormat(true, dt.MaxBigramCount));
                WordsCount--;
            }
        }
        Console.WriteLine();

        try
        {
            string dictFile = Path.GetFullPath($"{Data.baseDir}..{Data.sp}Output{Data.sp}main_{languageCode.ToLower()}.dict");
            string dictToolPath = Path.GetFullPath($"{Data.baseDir}..{Data.sp}dicttool_aosp.jar");
            using (Process process = Process.Start("java", $"-jar {dictToolPath} makedict -s {wordlistName} -d {dictFile}"))
            {
                process.WaitForExit();
            }
            Program.GreenMessage("--------------------------------------------------");
            Program.GreenMessage($"Dictionary created at: {dictFile}");
        }
        catch
        {
            Program.AlertMessage("Error : An error occurred while building dictionary");
        }
        Program.GreenMessage($"Wordlist created at: {wordlistName}");
        Console.WriteLine();
        Program.GreenMessage("---All-Done---");
        Program.GreenMessage($"Total words: {list.Count}");
        return true;
    }
}