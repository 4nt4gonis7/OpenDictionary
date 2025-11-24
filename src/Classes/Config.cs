namespace OpenDictionary.Classes;

public class Config
{
    public List<LanguageSpecific> Languages { get; set; } = new List<LanguageSpecific>();
    public bool CreateBigrams { get; set; }
    public int MaxBigramCount { get; set; }
    public bool AllowDash { get; set; }
    public bool AllowUpperCase { get; set; }
    public int MaximumWords { get; set; } = 0;
}

public class LanguageSpecific
{
    public string LanguageCode { get; set; } = "";
    public string LanguageLetters { get; set; } = "";
    public bool AllowApostrophe { get; set; } = false;
    public string Language { get; set; } = "";
}