using WeCantSpell.Hunspell;

namespace OpenDictionary.Classes;

public class Data
{
    public bool AutoRun { get; set; } = false;
    public string LangWord { get; init; }
    public string Lang { get; init; }
    public string LanguageLetters { get; set; }
    public bool AllowApostrophe { get; set; }
    public bool AllowDash { get; init; }
    public bool CreateBigrams { get; init; }
    public int MaxBigramCount { get; init; }
    public bool AllowUpperCase { get; init; }
    public WordList Wl { get; init; }
    public int MaximumWords { get; set; }
    public int Version { get; set; } = 55;
    public int CuttingFrequency { get; set; } = 10; // Skip words with low frequency

    public Dictionary<string, WordFreq> Words { get; set; } = new Dictionary<string, WordFreq>();
    public HashSet<string> Checklist { get; set; } = new HashSet<string>();

    // Paths
    public static readonly char sp = Path.DirectorySeparatorChar;
    public static readonly string baseDir = AppDomain.CurrentDomain.BaseDirectory;
    public string affFile = Path.GetFullPath($"{baseDir}..{sp}Dictionaries{sp}");
    public string dicFile = Path.GetFullPath($"{baseDir}..{sp}Dictionaries{sp}");
    // Frequency
    public readonly string rawInputDir = Path.GetFullPath($"{baseDir}..{sp}Input{sp}");
    public readonly string fragmentDir = Path.GetFullPath($"{baseDir}..{sp}Output{sp}Frequency{sp}");
    // Combine
    public readonly string frequencyDir = Path.GetFullPath($"{baseDir}..{sp}Output{sp}Frequency{sp}");
    public string combineOutput;
    // Spell Checker
    public string spellDir = Path.GetFullPath($"{baseDir}..{sp}Output{sp}SpellChecker{sp}");
    public string spellOutput;

    public Data(string lang, Config config)
    {
        Lang = lang;
        AllowDash = config.AllowDash;
        CreateBigrams = config.CreateBigrams;
        MaxBigramCount = config.MaxBigramCount;
        AllowUpperCase = config.AllowUpperCase;
        MaximumWords = config.MaximumWords;
        foreach (LanguageSpecific l in config.Languages)
        {
            if (l.LanguageCode == Lang)
            {
                LangWord = l.Language;
                if (l.AllowApostrophe)
                {
                    AllowApostrophe = true;
                }
                LanguageLetters = l.LanguageLetters;
            }
        }

        affFile += $"{lang}{sp}index.aff";
        dicFile += $"{lang}{sp}index.dic";
        if (File.Exists(affFile) && File.Exists(dicFile))
        {
            Wl = WordList.CreateFromFiles(dicFile, affFile);
        }

        string dictDir = Path.GetFullPath($"{baseDir}..{sp}Dictionaries{sp}{Lang}{sp}");
        string[] wordlistFiles = [$"{dictDir}Shortcuts.txt",
                                $"{dictDir}Abbreviations.txt", $"{dictDir}Include.txt",
                                $"{dictDir}Offensive.txt", $"{dictDir}PossiblyOffensive.txt"];
        Checklist = LoadWordlists(wordlistFiles);

        rawInputDir += Lang + sp;
        fragmentDir += $"{Lang}{sp}tmp{sp}";
        frequencyDir += Lang + sp;
        spellDir += Lang + sp;
    }

    private HashSet<string> LoadWordlists(string[] files)
    {
        HashSet<string> set = new HashSet<string>();
        for (int i = 0; i < files.Length; i++)
        {
            if (File.Exists(files[i]))
            {
                using (StreamReader sr = File.OpenText(files[i]))
                {
                    string line = "";
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (line == "" || line == " " || line == "\n")
                            continue;

                        if (i == 0)
                        {
                            string[] shortcut = line.Trim().Split('=');
                            if (shortcut.Length == 2)
                                set.Add(shortcut[0]);
                        }
                        else
                            set.Add(line.Trim());
                    }
                }
            }
        }
        return set;
    }
}