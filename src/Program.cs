using OpenDictionary.Classes;
using Microsoft.Extensions.Configuration;
using OpenDictionary.Processors;
using System.Diagnostics;

namespace OpenDictionary;

class Program
{
    static CancellationTokenSource _cts = new CancellationTokenSource();
    public static Data data;
    static void Main(string[] args)
    {
        string lang = "";
        Config config = new Config();
        char sp = Path.DirectorySeparatorChar;

        // Load data from config.json
        string cfgPath = Path.GetFullPath($"{Data.baseDir}..{sp}");
        if (!File.Exists($"{cfgPath}config.json"))
        {
            ErrorMessage($"Error : Configuration file not found on path: {cfgPath}config.json");
            return;
        }
        try
        {
            IConfiguration cnf = new ConfigurationBuilder()
                    .SetBasePath(cfgPath)
                    .AddJsonFile("config.json", optional: false, reloadOnChange: false)
                    .Build();
            cnf.GetSection("Configuration").Bind(config);
        }
        catch (Exception ex)
        {
            ErrorMessage("Error : An error occurred while loading the configuration");
            Console.WriteLine(ex);
            return;
        }

        // Banner and helpers
        if (args.Length < 2 || args.Contains("-h") || args.Contains("--help") || args.Contains("help"))
        {
            if (args.Contains("languages"))
            {
                DrkBlueMsg(" Language Code   Language");
                foreach (LanguageSpecific ls in config.Languages)
                {
                    string spellCheckerFile = Path.GetFullPath($"{Data.baseDir}..{Data.sp}Dictionaries{Data.sp}{ls.LanguageCode}{Data.sp}");
                    string msg = $"     {ls.LanguageCode}";
                    int addSpaces = 17 - msg.Length;
                    for (int i = 0; i < addSpaces; i++)
                        msg += " ";
                    msg += ls.Language;

                    string missing = "";
                    if (!File.Exists(spellCheckerFile + "index.aff"))
                        missing += " index.aff ";
                    if (!File.Exists(spellCheckerFile + "index.dic"))
                        missing += " index.dic ";
                    if (ls.LanguageLetters.Length == 0)
                        missing += " LanguageLetters ";
                    if (missing.Length > 0)
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write(msg);
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.Write("  Missing: " + missing);
                        Console.ForegroundColor = ConsoleColor.White;
                        Console.WriteLine();
                    }
                    else
                        GreenMessage(msg);
                }
            }
            else if (args.Contains("start"))
                StartHelp();
            else if (args.Contains("frequency"))
                FrequencyHelp();
            else if (args.Contains("merge"))
                MergeHelp();
            else if (args.Contains("spellcheck"))
                SpellHelp();
            else if (args.Contains("create"))
                CreateHelp();
            else
            {
                DrkBlueMsg(@"   ___                       ___ _      _   _                              ");
                DrkBlueMsg(@"  /___\_ __   ___ _ __      /   (_) ___| |_(_) ___  _ __   __ _ _ __ _   _ ");
                DrkBlueMsg(@" //  // '_ \ / _ \ '_ \    / /\ / |/ __| __| |/ _ \| '_ \ / _` | '__| | | |");
                DrkBlueMsg(@"/ \_//| |_) |  __/ | | |  / /_//| | (__| |_| | (_) | | | | (_| | |  | |_| |");
                DrkBlueMsg(@"\___/ | .__/ \___|_| |_| /___,' |_|\___|\__|_|\___/|_| |_|\__,_|_|   \__, |");
                DrkBlueMsg(@"      |_|                                                            |___/ ");
                Console.WriteLine();
                GreenMessage("Version: 1.0.1");
                GreenMessage("Usage: OpenDictionary ACTION LANGUAGE-CODE [options]");
                GreenMessage("Usage: OpenDictionary ACTION help");
                GreenMessage("Example: OpenDictionary start en");
                Console.WriteLine();
                GreenMessage("Action List: ");
                GreenMessage("  languages   > List all languages");
                GreenMessage("  start       > Create dictionary from raw text data placed in Input/LanguageCode");
                Console.WriteLine();
                GreenMessage("  frequency   > Create frequency file from raw text data placed in Input/LanguageCode");
                GreenMessage("  merge       > Merge 2 frequency files");
                GreenMessage("  spellcheck  > Check frequency file for spelling");
                GreenMessage("  create      > Create dictionary from spell-checked frequency file");
            }
            return;
        }

        if (!IsJavaInPath())
        {
            ErrorMessage("Error : Java is not installed. Please download it from https://www.java.com/en/download/");
            return;
        }

        // Find language code in config
        bool langFound = false;
        foreach (LanguageSpecific ls in config.Languages)
        {
            if (ls.LanguageCode == args[1])
            {
                langFound = true;
                lang = ls.LanguageCode;
                if (ls.LanguageLetters.Length == 0)
                {
                    ErrorMessage("Error : Letters of specified language are missing in the configuration file");
                    return;
                }
            }
        }
        if (!langFound)
        {
            ErrorMessage("Error : Specified language was not found in the configuration file");
            return;
        }

        data = new Data(lang, config);

        // Find spell checker dictionaries
        if (!File.Exists(data.affFile) || !File.Exists(data.dicFile))
        {
            ErrorMessage("Error : Dictionary files missing on path:");
            AlertMessage(data.affFile);
            AlertMessage(data.dicFile);
            return;
        }

        //Console.WriteLine("Press Q to stop and save progress");     // TODO
        /* Task.Factory.StartNew(() =>
        {
            while (Console.ReadKey().Key != ConsoleKey.Q)
            {}
            OnCancel();
        }); */
        var token = _cts.Token;

        // Action Switch
        switch (args[0])
        {
            case "start":
                AskVersion();
                data.AutoRun = true;
                Combine.PreCheck();
                Stopwatch stopwatch = new Stopwatch();

                if (!RawText2Freq.ProcessDir(token))
                    return;
                if (!Combine.CombineFragments(token))
                    return;
                if (!SpellChecker.CheckSpell())
                    return;
                if (!FinalEdit.Start())
                    return;

                stopwatch.Stop();
                //Console.WriteLine();
                GreenMessage($"Finished in {stopwatch.Elapsed.Hours} hours and {stopwatch.Elapsed.Minutes} minutes.");

                break;

            case "frequency":
                data.AutoRun = true;
                Combine.PreCheck();
                if (args.Length == 2)
                {
                    if (!RawText2Freq.ProcessDir(token))
                        return;
                    if (!Combine.CombineFragments(token))
                        return;
                }
                else if (args.Length == 4 && args.Contains("-f"))
                {
                    if (!RawText2Freq.ProcessFile(args[3], true, token))
                        return;
                    if (!Combine.CombineFragments(token))
                        return;
                }
                else
                {
                    ErrorMessage("Error : Wrong arguments");
                    return;
                }
                ProgressMessage($"Frequency file created at:\n{data.combineOutput}");

                break;

            case "merge":
                if (args.Length != 4)
                {
                    ErrorMessage("Error : Wrong arguments");
                    return;
                }
                if (!File.Exists(args[2]) || !File.Exists(args[3]))
                {
                    ErrorMessage("Error : Specified files not found");
                    return;
                }
                //Combine.PreCheck();
                string s = Combine.CombineFiles([args[2], args[3]], token);
                if (s != null)
                    ProgressMessage($"File created at:\n{s}");

                break;

            case "spellcheck":
                if (args.Length != 3)
                {
                    ErrorMessage("Error : Wrong arguments");
                    return;
                }
                if (!File.Exists(args[2]))
                {
                    ErrorMessage("Error : Specified file not found");
                    return;
                }
                if (!SpellChecker.CheckSpell(args[2]))
                    return;
                ProgressMessage($"Spell-checker file created at:\n{data.spellOutput}");

                break;

            case "create":
                if (args.Length != 3)
                {
                    ErrorMessage("Error : Wrong arguments");
                    return;
                }
                if (!File.Exists(args[2]))
                {
                    ErrorMessage("Error : Specified file not found");
                    return;
                }
                AskVersion();
                if (!FinalEdit.Start(args[2]))
                    return;

                break;

            default:
                ErrorMessage("Error : Wrong action");
                break;
        }
    }

    public static bool IsJavaInPath()
    {
        try
        {
            using (Process process = Process.Start("java", "-version"))
            {
                process.WaitForExit();
            }
            Console.Clear();
            return true;
        }
        catch
        {
            return false;
        }
    }

    static void AskVersion()
    {
        ProgressMessage("What should be the dictionary version?   [d for default]");
        int vr;
        int.TryParse(Console.ReadLine(), out vr);
        if (vr != 0)
            data.Version = vr;
    }

    static void OnCancel()
    {
        _cts.Cancel();
        _cts.Dispose();
        _cts = new CancellationTokenSource();
    }

    public static void ErrorMessage(string msg)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(msg);
        Console.ForegroundColor = ConsoleColor.White;
    }
    public static void AlertMessage(string msg)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(msg);
        Console.ForegroundColor = ConsoleColor.White;
    }
    public static void ProgressMessage(string msg)
    {
        Console.ForegroundColor = ConsoleColor.Blue;
        Console.WriteLine(msg);
        Console.ForegroundColor = ConsoleColor.White;
    }
    public static void GreenMessage(string msg)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(msg);
        Console.ForegroundColor = ConsoleColor.White;
    }
    public static void DrkBlueMsg(string msg)
    {
        Console.ForegroundColor = ConsoleColor.DarkBlue;
        Console.WriteLine(msg);
        Console.ForegroundColor = ConsoleColor.White;
    }

    // Helpers
    static void StartHelp()
    {
        GreenMessage("Description: Takes raw text data placed in Input/LanguageCode directory and creates a compiled dictionary");
        GreenMessage("Usage:");
        GreenMessage("OpenDictionary start LanguageCode");
        GreenMessage("Example:");
        GreenMessage("OpenDictionary start en-US");
    }
    static void FrequencyHelp()
    {
        GreenMessage("Description: Takes raw text data placed in Input/LanguageCode directory and process them to frequency file");
        GreenMessage(" -f FILE     Specify file to process");
        GreenMessage("Usage:");
        GreenMessage("OpenDictionary frequency LanguageCode [-f FILE]");
        GreenMessage("Example:");
        GreenMessage("OpenDictionary frequency en");
    }
    static void MergeHelp()
    {
        GreenMessage("Description: Merges 2 frequency or spell-checked frequency files of same language");
        GreenMessage("Usage:");
        GreenMessage("OpenDictionary merge LanguageCode FILE1 FILE2 ");
    }
    static void SpellHelp()
    {
        GreenMessage("Description: Check spelling in specified frequency file");
        GreenMessage("Usage:");
        GreenMessage("OpenDictionary spellcheck LanguageCode FILE");
    }
    static void CreateHelp()
    {
        GreenMessage("Description: Creates wordlist and dictionary from spell-checked frequency file");
        GreenMessage("Usage:");
        GreenMessage("OpenDictionary create LanguageCode FILE");
    }
}