using OpenDictionary.Processors;

namespace OpenDictionary.Classes;

public class WordFreq
{
    public string Word { get; set; }
    public uint Freq { get; set; }
    public Dictionary<string, uint> Bigrams { get; set; } = new Dictionary<string, uint>();
    public string Shortcut { get; set; } = String.Empty;
    public WordFlags Flags { get; set; } = new WordFlags();

    public WordFreq(string word, uint freq)
    {
        Word = word;
        Freq = freq;
    }

    public WordFreq(string word, uint freq, string bigram)
    {
        Word = word;
        Freq = freq;
        Bigrams = new Dictionary<string, uint> { { bigram, 1 } };
    }

    public WordFreq(string word, uint freq, Dictionary<string, uint> bigrams)
    {
        Word = word;
        Freq = freq;
        Bigrams = bigrams;
    }

    public override string ToString()
    {
        var builder = new System.Text.StringBuilder();
        builder.Append($"{Word} {Freq}");

        if (Bigrams.Count > 0)
        {
            builder.Append(" && ");
            Bigrams.ToList().ForEach((kvp) =>
                {
                    builder.Append($"{kvp.Key}={kvp.Value}; ");
                });
        }
        else if (CountFlags(Flags) > 0)
        {
            builder.Append(" && n");
        }

        if (CountFlags(Flags) > 0)
        {
            builder.Append(" && ");
            if (Flags.HasFlag(WordFlags.CorrectSpell))
                builder.Append("CorrectSpell: ");
            if (Flags.HasFlag(WordFlags.Offensive))
                builder.Append("OffensiveF: ");
            if (Flags.HasFlag(WordFlags.PossiblyOffensive))
                builder.Append("PossiblyOffensive: ");
            if (Flags.HasFlag(WordFlags.Abbreviation))
                builder.Append("Abbreviation: ");
            if (Flags.HasFlag(WordFlags.NotAWord))
                builder.Append("NotAWord: ");

            if (Shortcut != String.Empty)
            {
                builder.Append($" && {Shortcut}");
            }
        }

        return builder.ToString();
    }

    public string ToDictFormat(bool useFlags, int maxBigramCount)
    {
        string flags = ",flags=";
        if (useFlags)
        {
            ///// Order is important!!
            //
            Flags &= ~WordFlags.CorrectSpell;
            if (Flags.HasFlag(WordFlags.Abbreviation))
            {
                flags += "abbreviation";
                Flags &= ~WordFlags.Abbreviation;
                if (CountFlags(Flags) > 0)
                    flags += ",";
            }

            if (Flags.HasFlag(WordFlags.Offensive))
            {
                flags += "offensive,possibly_offensive=true";
                Flags &= ~WordFlags.Offensive;
                Flags &= ~WordFlags.PossiblyOffensive;
            }
            else if (Flags.HasFlag(WordFlags.PossiblyOffensive))
            {
                flags += "possibly_offensive=true";
                Flags &= ~WordFlags.PossiblyOffensive;
            }

            if (Shortcut != String.Empty)
            {
                if (Flags.HasFlag(WordFlags.NotAWord))
                {
                    flags = ",not_a_word=true";
                    Bigrams = new Dictionary<string, uint>();
                }
                else
                {
                    if (flags.Length > 7)
                        flags += ",";
                    flags += $"whitelist={Shortcut}";
                }
            }
        }

        int weight = Weight();
        string o = $" word={Word},f={weight}{flags}";

        if (Bigrams.Count > 0 && maxBigramCount > 0)
        {
            Bigrams = (from entry in Bigrams orderby entry.Value descending select entry).ToDictionary();

            int i = 254;
            //int i = maxBigramCount;
            foreach (KeyValuePair<string, uint> kvp in Bigrams)
            {
                o += $"\n  bigram={kvp.Key},f={i}";
                if (i == 254 - maxBigramCount)  // if (i == 1)
                    break;
                i--;
            }
        }
        if (Shortcut != String.Empty)
        {
            o += $"\n  shortcut={Shortcut},f=whitelist";
        }

        return o;
    }

    public int Weight()
    {
        // ulong divider = FinalEdit.FrequencyScale / 235;
        // return (int)(Freq / divider) + 15;

        return (int)(FinalEdit.WordsCount / FinalEdit.Divider) + 16;
    }

    private static int CountFlags<T>(T flags) where T : Enum
    {
        int count = 0;
        foreach (var value in Enum.GetValues(typeof(T)))
        {
            if (flags.HasFlag((T)value))
            {
                count++;
            }
        }
        return count;
    }
}

[Flags]
public enum WordFlags
{
    //None = 0,
    CorrectSpell = 1,
    Offensive = 2,
    PossiblyOffensive = 4,
    Abbreviation = 8,
    NotAWord = 16
}
