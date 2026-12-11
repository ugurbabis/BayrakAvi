using Microsoft.UI.Xaml;
using Windows.System;

namespace BayrakAvi.Controls;

/// <summary>
/// Makes a tappable view that is not a button (a flag swatch) reachable with Tab and the arrow keys.
/// Enter or Space then does what a tap does. The focused view grows a little, so it is easy to see.
/// </summary>
static class KeyboardFocus
{
    public static void Attach(View view, Action action)
    {
        view.HandlerChanged += (_, _) =>
        {
            if (view.Handler?.PlatformView is not UIElement element) return;
            element.IsTabStop = true;
            element.KeyDown += (_, args) =>
            {
                if (args.Key is not (VirtualKey.Enter or VirtualKey.Space)) return;
                action();
                args.Handled = true;
            };
            element.GotFocus += (_, _) => view.Scale = 1.15;
            element.LostFocus += (_, _) => view.Scale = 1;
        };
    }
}
