namespace BayrakAvi.Controls;

/// <summary>
/// Plays a looping pixel-art animation from numbered images, e.g. trophy_00.png ... trophy_15.png.
/// All frames are stacked and loaded up front; playing only switches which one is visible.
/// </summary>
public sealed class SpriteView : ContentView
{
    readonly Grid stack = [];
    readonly List<Image> frames = [];
    int shown;
    bool playing;

    public SpriteView() => Content = stack;

    /// <summary>Milliseconds per frame.</summary>
    public int FrameMs { get; set; } = 70;

    /// <summary>Loads the frames <paramref name="prefix"/>_00.png .. _(count-1).png.</summary>
    public void Load(string prefix, int count)
    {
        stack.Clear();
        frames.Clear();
        for (int i = 0; i < count; i++)
        {
            var image = new Image { Source = $"{prefix}_{i:00}.png", Aspect = Aspect.AspectFit, Opacity = i == 0 ? 1 : 0 };
            frames.Add(image);
            stack.Add(image);
        }
        shown = 0;
    }

    /// <summary>Loops the frames until Stop is called.</summary>
    public async void Play()
    {
        if (playing || frames.Count == 0) return;
        playing = true;
        while (playing)
        {
            await Task.Delay(FrameMs);
            if (!playing) break;
            frames[shown].Opacity = 0;
            shown = (shown + 1) % frames.Count;
            frames[shown].Opacity = 1;
        }
    }

    public void Stop() => playing = false;
}
