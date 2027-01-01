namespace NestPack.Localization;

public sealed record LanguageInfo(string Code, string NativeName);

public static class Languages
{
    /// <summary>33 interface languages (including English and both Chinese scripts).</summary>
    public static readonly IReadOnlyList<LanguageInfo> All = new List<LanguageInfo>
    {
        new("en", "English"),
        new("zh-Hans", "简体中文"),
        new("zh-Hant", "繁體中文"),
        new("ja", "日本語"),
        new("ko", "한국어"),
        new("es", "Español"),
        new("fr", "Français"),
        new("de", "Deutsch"),
        new("it", "Italiano"),
        new("pt-BR", "Português (Brasil)"),
        new("pt-PT", "Português (Portugal)"),
        new("ru", "Русский"),
        new("uk", "Українська"),
        new("pl", "Polski"),
        new("nl", "Nederlands"),
        new("sv", "Svenska"),
        new("da", "Dansk"),
        new("nb", "Norsk bokmål"),
        new("fi", "Suomi"),
        new("cs", "Čeština"),
        new("sk", "Slovenčina"),
        new("hu", "Magyar"),
        new("ro", "Română"),
        new("bg", "Български"),
        new("el", "Ελληνικά"),
        new("tr", "Türkçe"),
        new("ar", "العربية"),
        new("he", "עברית"),
        new("hi", "हिन्दी"),
        new("id", "Bahasa Indonesia"),
        new("ms", "Bahasa Melayu"),
        new("th", "ไทย"),
        new("vi", "Tiếng Việt"),
    };

    public static bool IsSupported(string? code) => code is not null && All.Any(l => l.Code == code);
}

public sealed class LanguageOption : System.ComponentModel.INotifyPropertyChanged
{
    private string _name;

    public string Code { get; }

    public string Name
    {
        get => _name;
        set
        {
            if (_name == value) return;
            _name = value;
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Name)));
        }
    }

    public LanguageOption(string code, string name)
    {
        Code = code;
        _name = name;
    }

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
}
