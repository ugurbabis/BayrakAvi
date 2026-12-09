using BayrakAvi.Models;

namespace BayrakAvi.Services;

/// <summary>
/// Short sound effects: the WAV files in Resources/Raw/sounds (shuffle, open, empty, found, record, badge),
/// made by Tools/make_sounds.py.
/// They play on Windows (Platforms/Windows/Sfx.Windows.cs); other platforms stay silent for now.
/// </summary>
public static partial class Sfx
{
    public static void Play(string name)
    {
        if (GameSettings.SoundOn) PlatformPlay(name);
    }

    static partial void PlatformPlay(string name);
}
