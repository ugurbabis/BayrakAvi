using System.ComponentModel;

namespace BayrakAvi.Localization;

/// <summary>
/// Current UI language. XAML reads texts with {l:T Key}; code reads Loc.Instance["Key"].
/// Changing the language refreshes every bound text at once. The choice is saved on the device.
/// </summary>
public sealed partial class Loc : INotifyPropertyChanged
{
    // Created on first use, so the Texts table (in Loc.Texts.cs) is always ready before it.
    static Loc? instance;
    public static Loc Instance => instance ??= new();
    public static readonly string[] Languages = ["tr", "en", "ru", "de"];
    const string PreferenceKey = "language";

    Dictionary<string, string> texts = Texts["tr"];

    Loc() => SetLanguage(Preferences.Default.Get(PreferenceKey, "tr"));

    public string Language { get; private set; } = "tr";

    public string this[string key] => texts.TryGetValue(key, out var text) ? text : key;

    public string Format(string key, params object[] args) => string.Format(this[key], args);

    public event PropertyChangedEventHandler? PropertyChanged;

    public void SetLanguage(string language)
    {
        Language = Texts.ContainsKey(language) ? language : "tr";
        texts = Texts[Language];
        Preferences.Default.Set(PreferenceKey, Language);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));   // empty name = refresh every binding
    }
}

/// <summary>XAML shortcut: Text="{l:T Start}" binds to Loc.Instance["Start"].</summary>
[ContentProperty(nameof(Key))]
[AcceptEmptyServiceProvider]   // it reads nothing from the XAML parser, so the compiled XAML can skip building one
public sealed class TExtension : IMarkupExtension<BindingBase>
{
    public string Key { get; set; } = "";

    public BindingBase ProvideValue(IServiceProvider serviceProvider) => new Binding($"[{Key}]", source: Loc.Instance);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
