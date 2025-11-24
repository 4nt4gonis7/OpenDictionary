using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Timers;
using OpenDictionary.Classes;

namespace OpenDictionary.Processors;

public static class RawText2Freq
{
    static Data dt;
    static string allowedChars = "";
    static string fileName = "";
    static ulong lineCount = 0, currentLine = 0;
    static int percentDone = 0, currentFile = 0, fileCount = 0;
    static List<string> messageList = new List<string>();
    static HashSet<string> addlist;
    static System.Timers.Timer aTimer;
    static Process proc = Process.GetCurrentProcess();

    static RawText2Freq()
    {
        dt = Program.data;
        if (dt.AllowDash)
            allowedChars += "-";
        if (dt.AllowApostrophe)
            allowedChars += "'";
        allowedChars += dt.LanguageLetters;

        if (Directory.Exists(dt.fragmentDir))
            Directory.Delete(dt.fragmentDir, true);
        Directory.CreateDirectory(dt.fragmentDir);

        addlist = new HashSet<string>(dt.Checklist);
    }

    public static bool ProcessDir(CancellationToken token)
    {
        Program.ProgressMessage("Starting frequency parsing...");
        if (!Directory.Exists(dt.rawInputDir))
        {
            Program.ErrorMessage($"Error : Input files missing on path: {dt.rawInputDir}");
            Program.AlertMessage("Put all text datasets to directory RawInput/LANGUAGE-CODE");
            return false;
        }

        var watchAll = Stopwatch.StartNew();
        string[] allFiles = Directory.GetFiles(dt.rawInputDir);
        Array.Sort(allFiles);
        List<string> files = new List<string>();
        if (allFiles.Count() == 0)
        {
            Program.ErrorMessage($"Error : Input files missing on path: {dt.rawInputDir}");
            Program.AlertMessage("Put all text datasets to directory RawInput/LANGUAGE-CODE");
            return false;
        }
        foreach (string file in allFiles)
        {
            if (file.ToLower().EndsWith(".txt"))
                files.Add(file);
            else if (Utils.IsTextFile(file))
                files.Add(file);
        }
        fileCount = files.Count();

        if (fileCount != allFiles.Count())
        {
            if (fileCount == 0)
            {
                Program.ErrorMessage("Error : Input files are in an unsupported format. Use .txt files only");
                return false;
            }
            Program.AlertMessage($"Some files on path {dt.rawInputDir} are in an unsupported format and will not be processed");
            Program.AlertMessage($"Do you want to continue with {fileCount} files of {allFiles.Count()}?  [Y/n]");
            if (Console.ReadKey().Key != ConsoleKey.Y)
                return false;
            Console.WriteLine();
        }

        // Background messages with timer
        aTimer = new System.Timers.Timer(5000);
        aTimer.Elapsed += new ElapsedEventHandler(OnTimedEvent); // Attach the Event Handler
        aTimer.AutoReset = true; // Repeat the event
        aTimer.Enabled = true; // Start timer

        foreach (string file in files)
        {
            currentFile++;
            ProcessFile(file, false, token);
        }
        if (addlist.Count > 0)
        {
            foreach (string l in addlist)
            {
                dt.Words.Add(l, new WordFreq(l, 300));
            }
        }
        DumpToDisk();

        proc = Process.GetCurrentProcess();
        watchAll.Stop();
        aTimer.Enabled = false;
        var elapsedAll = watchAll.Elapsed;
        string msg = "";
        foreach (string s in messageList)
        {
            msg += s;
        }
        msg += $"Frequency parsing completed in {elapsedAll}. Maximum used memory: {proc.PeakWorkingSet64 / (1024 * 1024)}MB\n";
        msg += "---------------------------------------------------------------------------\n";
        Console.Clear();
        Program.ProgressMessage(msg);
        return true;
    }

    public static bool ProcessFile(string file, bool singleFile, CancellationToken token)
    {
        var watchOne = Stopwatch.StartNew();
        percentDone = 0;
        currentLine = 0;
        if (singleFile)
        {
            if (!File.Exists(file))
            {
                Program.ErrorMessage("Error : Input file not found");
                return false;
            }
            if (!file.ToLower().EndsWith(".txt") && !Utils.IsTextFile(file))
            {
                Program.ErrorMessage("Error : Input file is in an unsupported format. Use .txt files only.");
                return false;
            }

            // Start background messages
            aTimer = new System.Timers.Timer(5000);
            aTimer.Elapsed += new ElapsedEventHandler(OnTimedEvent); // Attach the Event Handler
            aTimer.AutoReset = true; // Repeat the event
            aTimer.Enabled = true;
        }

        lineCount = (ulong)File.ReadLines(file).Count();
        fileName = Path.GetFileName(file);
        dt.Words = new Dictionary<string, WordFreq>();
        using (StreamReader sr = new StreamReader(file))
        {
            string line = "";
            while ((line = sr.ReadLine()) != null)
            {
                currentLine++;
                if (!dt.AllowUpperCase)
                    line = line.ToLower();
                string[] lineArr = line.Split(' ');
                if (lineArr == null)
                    continue;
                lineArr[0] = lineArr[0].ToLower();
                ProcessLine(lineArr);
                percentDone = (short)(currentLine * 100 / lineCount);
                /* if (token.IsCancellationRequested)
                {
                    Thread.Sleep(1000);
                    Program.ErrorMessage("\nCanceled");
                    SaveProgress();
                    return;
                } */
            }
        }

        if (singleFile)
        {
            if (addlist.Count > 0)
            {
                foreach (string l in addlist)
                {
                    if (!dt.Words.ContainsKey(l))
                        dt.Words.Add(l, new WordFreq(l, 50));
                }
            }
            aTimer.Enabled = false;
            watchOne.Stop();
            proc = Process.GetCurrentProcess();
            string msg = $"\nFinished in {watchOne.Elapsed}\n";
            msg += $"Maximum used memory: {proc.PeakWorkingSet64 / (1024 * 1024)}MB\n";
            msg += "---------------------------------------------------------------------------\n";
            Console.Clear();
            Program.ProgressMessage(msg);
        }
        else
        {
            string str = $" File {currentFile} of {fileCount} > {fileName} > Finished...\n";
            str += "---------------------------------------------------------------------------\n";
            messageList.Add(str);
        }
        DumpToDisk();

        return true;
    }

    private static void OnTimedEvent(Object source, ElapsedEventArgs e)
    {
        string msg = "";
        foreach (string s in messageList)
        {
            msg += s;
        }
        msg += $"Processing file {currentFile} of {fileCount} > {fileName} > {percentDone}% complete";
        Console.Clear();
        Program.ProgressMessage(msg);
    }

    private static void ProcessLine(string[] lineArr)
    {
        for (int i = 0; i < lineArr.Length; i++)
        {
            string bigram = null;
            string word = WordCheck(lineArr[i]);
            if (word == null || word == "")
                continue;
            if (lineArr.Length > i + 1 && dt.CreateBigrams)
                bigram = WordCheck(lineArr[i + 1]);

            if (dt.Words.ContainsKey(word))
            {
                dt.Words[word].Freq++;
                if (bigram != null)
                {
                    if (dt.Words[word].Bigrams.ContainsKey(bigram))
                        dt.Words[word].Bigrams[bigram]++;
                    else
                        dt.Words[word].Bigrams.Add(bigram, 1);
                }
            }
            else
            {
                if (bigram == null)
                    dt.Words.Add(word, new WordFreq(word, 1));
                else
                    dt.Words.Add(word, new WordFreq(word, 1, bigram));
            }
        }
        if (dt.Words.Count >= 100000)
        {
            DumpToDisk();
        }
    }

    private static string WordCheck(string word)
    {
        string s = Regex.Replace(word, @"[^" + allowedChars + "]", " ");
        s = s.Trim();
        if (s == null || s == "" || s.Contains(' '))
        {
            return null;
        }
        if (dt.Checklist.Contains(s))
        {
            addlist.Remove(s);
            return s;
        }
        if (dt.AllowUpperCase)
        {
            if (char.IsUpper(s[0]))
            {
                string minusFirst = s.Substring(1, s.Length - 1);
                s = s[0].ToString().ToUpper() + minusFirst.ToLower();
            }
            else
                s = s.ToLower();
        }

        // Allow only single dash
        if (dt.AllowDash)
        {
            while (s.StartsWith('-'))
                s = s.Substring(1, s.Length - 1);
            while (s.EndsWith('-'))
                s = s.Substring(0, s.Length - 1);
            int dashCount = 0;
            foreach (char c in s)
                if (c == '-') dashCount++;
            if (dashCount > 1)
                return null;
        }

        // Allow only single apostrophe
        if (dt.AllowApostrophe)
        {
            while (s.StartsWith("'"))
                s = s.Substring(1, s.Length - 1);
            while (s.EndsWith("'"))
                s = s.Substring(0, s.Length - 1);
            int apostropheCount = 0;
            foreach (char c in s)
                if (c == '\'') apostropheCount++;
            if (apostropheCount > 1)
                return null;
        }

        return s;
    }

    private static void DumpToDisk()
    {
        dt.Words = dt.Words.OrderBy(w => w.Key[0]).ThenBy(w => w.Key).ToDictionary();

        string oFile = Utils.FileName($"{dt.fragmentDir}frag", fileName, false);
        if (!oFile.EndsWith(".txt"))
            oFile += ".txt";

        using (StreamWriter sw = File.AppendText(oFile))
        {
            if (dt.Words != null)
                dt.Words.ToList().ForEach((kvp) =>
                {
                    sw.WriteLine(kvp.Value);
                });
        }
        dt.Words = new Dictionary<string, WordFreq>();
    }
}