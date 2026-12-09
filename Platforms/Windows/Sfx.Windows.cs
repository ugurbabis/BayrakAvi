using Windows.Media.Core;
using Windows.Media.Playback;

namespace BayrakAvi.Services;

public static partial class Sfx
{
    static readonly Dictionary<string, MediaPlayer> players = [];

    static partial void PlatformPlay(string name)
    {
        if (!players.TryGetValue(name, out var player))
        {
            string path = Path.Combine(AppContext.BaseDirectory, "sounds", name + ".wav");
            player = new MediaPlayer { Source = MediaSource.CreateFromUri(new Uri(path)) };
            players[name] = player;
        }
        player.PlaybackSession.Position = TimeSpan.Zero;   // restart if it is still playing
        player.Play();
    }
}
