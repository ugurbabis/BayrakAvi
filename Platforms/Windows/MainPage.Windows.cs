using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using KeyboardAccelerator = Microsoft.UI.Xaml.Input.KeyboardAccelerator;

namespace BayrakAvi;

// The whole game works from the keyboard on Windows:
//   arrow keys / Tab move between buttons and flags, Enter or Space presses, Escape goes back;
//   in a round: 1-9 open a hole, Shift+1-9 guess, J removes an empty hole, H asks odd or even.
public partial class MainPage
{
    partial void AttachKeyboard()
    {
        if (Handler?.PlatformView is not UIElement view || view.KeyboardAccelerators.Count > 0) return;

        // Arrow keys move the focus to the nearest button in that direction (WinUI "XY focus").
        view.XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled;

        view.KeyboardAcceleratorPlacementMode = KeyboardAcceleratorPlacementMode.Hidden;
        for (int n = 1; n <= 9; n++)
        {
            int hole = n;
            AddShortcut(view, VirtualKey.Number0 + n, () => TryOpenHole(hole));
            AddShortcut(view, VirtualKey.NumberPad0 + n, () => TryOpenHole(hole));
            AddShortcut(view, VirtualKey.Number0 + n, () => TryGuess(hole), VirtualKeyModifiers.Shift);
        }
        AddShortcut(view, VirtualKey.J, TryRemoveJoker);
        AddShortcut(view, VirtualKey.H, TryHintJoker);
        AddShortcut(view, VirtualKey.Escape, GoBack);
    }

    static void AddShortcut(UIElement view, VirtualKey key, Func<bool> action, VirtualKeyModifiers modifiers = VirtualKeyModifiers.None)
    {
        var accelerator = new KeyboardAccelerator { Key = key, Modifiers = modifiers };
        accelerator.Invoked += (_, args) => args.Handled = action();   // not handled = the key goes on, e.g. into the name box
        view.KeyboardAccelerators.Add(accelerator);
    }
}
