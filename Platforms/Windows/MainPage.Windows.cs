using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using KeyboardAccelerator = Microsoft.UI.Xaml.Input.KeyboardAccelerator;

namespace BayrakAvi;

// Keyboard shortcuts on Windows: 1-9 open a hole, Escape goes back.
public partial class MainPage
{
    partial void AttachKeyboard()
    {
        if (Handler?.PlatformView is not UIElement view || view.KeyboardAccelerators.Count > 0) return;

        view.KeyboardAcceleratorPlacementMode = KeyboardAcceleratorPlacementMode.Hidden;
        for (int n = 1; n <= 9; n++)
        {
            int hole = n;
            AddShortcut(view, VirtualKey.Number0 + n, () => TryOpenHole(hole));
            AddShortcut(view, VirtualKey.NumberPad0 + n, () => TryOpenHole(hole));
        }
        AddShortcut(view, VirtualKey.Escape, GoBack);
    }

    static void AddShortcut(UIElement view, VirtualKey key, Func<bool> action)
    {
        var accelerator = new KeyboardAccelerator { Key = key };
        accelerator.Invoked += (_, args) => args.Handled = action();   // not handled = the key goes on, e.g. into the name box
        view.KeyboardAccelerators.Add(accelerator);
    }
}
