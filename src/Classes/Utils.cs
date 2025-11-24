
namespace OpenDictionary.Classes;

public static class Utils
{
    public static bool IsTextFile(string filePath)
    {
        bool result = false;
        using (var reader = new BinaryReader(File.Open(filePath, FileMode.Open)))
        {
            var signatures = _fileSignatures.Values.SelectMany(x => x).ToList();  // flatten all signatures to single list

            var headerBytes = reader.ReadBytes(_fileSignatures.Max(m => m.Value.Max(n => n.Length)));

            result = signatures.Any(signature => headerBytes.Take(signature.Length).SequenceEqual(signature));

            if (result)
                return false;

            signatures = _txtSignatures.Values.SelectMany(x => x).ToList();
            result = signatures.Any(signature => headerBytes.Take(signature.Length).SequenceEqual(signature));
            return result;
        }
    }

    public static WordFreq LineToWord(string line)
    {
        string[] arr = line.Split(" && ");
        string[] wordFreq = arr[0].Split(" ");
        string word = wordFreq[0];
        uint freq = uint.Parse(wordFreq[1]);
        if (arr.Length == 1)
        {
            return new WordFreq(word, freq);
        }

        // Load Bigrams
        Dictionary<string, uint> bigrams = new Dictionary<string, uint>();
        if (arr[1].Contains("; "))
        {
            string[] bigramArr = arr[1].Split("; ");
            foreach (string b in bigramArr)
            {
                if (b == "" || b == null)
                    continue;
                string[] bi = b.Split("=");
                if (bi.Count() > 2 || bi.Count() < 2)
                    continue;

                bigrams.Add(bi[0], uint.Parse(bi[1]));
            }
            if (arr.Length == 2)
            {
                return new WordFreq(word, freq, bigrams);
            }
        }

        // Load Flags
        WordFreq wrd = new WordFreq(word, freq, bigrams);
        if (arr[2].Contains("CorrectSpell"))
            wrd.Flags |= WordFlags.CorrectSpell;
        if (arr[2].Contains("OffensiveF"))
            wrd.Flags |= WordFlags.Offensive;
        if (arr[2].Contains("PossiblyOffensive"))
            wrd.Flags |= WordFlags.PossiblyOffensive;
        if (arr[2].Contains("Abbreviation"))
            wrd.Flags |= WordFlags.Abbreviation;
        if (arr[2].Contains("NotAWord"))
            wrd.Flags |= WordFlags.NotAWord;

        if (arr.Length == 3)
        {
            return wrd;
        }
        else if (arr.Length == 4)
        {
            wrd.Shortcut = arr[3];
            return wrd;
        }

        return null;
    }

    public static string FileName(string dir, string suffix, bool dateTime)
    {
        uint i = 0;
        bool exist;
        string oFile;
        do
        {
            if (dateTime)
            {
                DateTime time = DateTime.Now;
                string pattern = "M.dd.yyyy_hh.mm.ss";
                oFile = dir + time.ToString(pattern) + suffix;
            }
            else
            {
                oFile = dir + i + suffix;
            }

            if (File.Exists(oFile))
            {
                exist = true;
                i++;
            }
            else
            {
                exist = false;
            }
        } while (exist);

        return oFile;
    }

    private static readonly Dictionary<string, List<byte[]>> _fileSignatures = new()
    {

    { ".gif", new List<byte[]> { new byte[] { 0x47, 0x49, 0x46, 0x38 } } },

    { ".png", new List<byte[]> { new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A } } },

    { ".jpeg", new List<byte[]>
        {
            new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 },
            new byte[] { 0xFF, 0xD8, 0xFF, 0xE2 },
            new byte[] { 0xFF, 0xD8, 0xFF, 0xE3 },
            new byte[] { 0xFF, 0xD8, 0xFF, 0xEE },
            new byte[] { 0xFF, 0xD8, 0xFF, 0xDB },
        }
    },

    { ".jpeg2000", new List<byte[]> { new byte[] { 0x00, 0x00, 0x00, 0x0C, 0x6A, 0x50, 0x20, 0x20, 0x0D, 0x0A, 0x87, 0x0A } } },



    { ".jpg", new List<byte[]>
        {
            new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 },
            new byte[] { 0xFF, 0xD8, 0xFF, 0xE1 },
            new byte[] { 0xFF, 0xD8, 0xFF, 0xE8 },
            new byte[] { 0xFF, 0xD8, 0xFF, 0xEE },
            new byte[] { 0xFF, 0xD8, 0xFF, 0xDB },
        }
    },

    { ".zip", new List<byte[]> //also docx, xlsx, pptx, ...
        {
            new byte[] { 0x50, 0x4B, 0x03, 0x04 },
            new byte[] { 0x50, 0x4B, 0x4C, 0x49, 0x54, 0x45 },
            new byte[] { 0x50, 0x4B, 0x53, 0x70, 0x58 },
            new byte[] { 0x50, 0x4B, 0x05, 0x06 },
            new byte[] { 0x50, 0x4B, 0x07, 0x08 },
            new byte[] { 0x57, 0x69, 0x6E, 0x5A, 0x69, 0x70 },
        }
    },

    { ".pdf", new List<byte[]> { new byte[] { 0x25, 0x50, 0x44, 0x46 } } },

    { ".z", new List<byte[]>
        {
            new byte[] { 0x1F, 0x9D },
            new byte[] { 0x1F, 0xA0 }
        }
    },

    { ".tar", new List<byte[]>
        {
            new byte[] { 0x75, 0x73, 0x74, 0x61, 0x72, 0x00, 0x30 , 0x30 },
            new byte[] { 0x75, 0x73, 0x74, 0x61, 0x72, 0x20, 0x20 , 0x00 },
        }
    },

    { ".tar.z", new List<byte[]>
        {
            new byte[] { 0x1F, 0x9D },
            new byte[] { 0x1F, 0xA0 }
        }
    },

    { ".tif", new List<byte[]>
        {
            new byte[] { 0x49, 0x49, 0x2A, 0x00 },
            new byte[] { 0x4D, 0x4D, 0x00, 0x2A }
        }
    },

    { ".tiff", new List<byte[]>
        {
            new byte[] { 0x49, 0x49, 0x2A, 0x00 },
            new byte[] { 0x4D, 0x4D, 0x00, 0x2A }
        }
    },

    { ".rar", new List<byte[]>
        {
            new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07 , 0x00 },
            new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07 , 0x01, 0x00 },
        }
    },

    { ".7z", new List<byte[]>
        {
            new byte[] { 0x37, 0x7A, 0xBC, 0xAF, 0x27 , 0x1C },
        }
    },

    { ".mp3", new List<byte[]>
        {
            new byte[] { 0xFF, 0xFB },
            new byte[] { 0xFF, 0xF3},
            new byte[] { 0xFF, 0xF2},
            new byte[] { 0x49, 0x44, 0x43},
        }
    }
    };

    private static readonly Dictionary<string, List<byte[]>> _txtSignatures = new()
    {
    { ".txt", new List<byte[]>
        {
            new byte[] { 0xEF, 0xBB , 0xBF },
            new byte[] { 0xFF, 0xFE },
            new byte[] { 0xFE, 0xFF },
            new byte[] { 0x00, 0x00, 0xFE, 0xFF },
        }
    }
    };
}