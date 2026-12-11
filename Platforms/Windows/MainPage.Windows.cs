using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;
using KeyboardAccelerator = Microsoft.UI.Xaml.Input.KeyboardAccelerator;

namespace BayrakAvi;

// The whole game works from the keyboard on Windows:
//   arrow keys / Tab move between buttons and flags, Enter or Space presses, Escape goes back;
//   Up / Down step through every button of the card in order, in a loop: Down on the last one goes back to the first,
//   Up on the first one to the last; Left / Right move within a row;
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
        AddShortcut(view, VirtualKey.Down, () => MoveFocus(forward: true));
        AddShortcut(view, VirtualKey.Up, () => MoveFocus(forward: false));
        AddShortcut(view, VirtualKey.J, TryRemoveJoker);
        AddShortcut(view, VirtualKey.H, TryHintJoker);
        AddShortcut(view, VirtualKey.Escape, GoBack);
    }

    /// <summary>
    /// Up / Down: the previous or next button (top to bottom, left to right) of the card shown, or of the game
    /// area in a round. Past the last one it starts again at the top, before the first one it goes to the bottom.
    /// Every button is in the loop: moving to the nearest button below skipped those on the right (the sound switch).
    /// </summary>
    bool MoveFocus(bool forward)
    {
        View area = CurrentCard() ?? (View)GameArea;
        if (area.Handler?.PlatformView is not UIElement root || root.XamlRoot is null) return false;

        var stops = new List<UIElement>();
        CollectFocusStops(root, stops);
        if (stops.Count == 0) return false;

        var focused = FocusManager.GetFocusedElement(root.XamlRoot) as DependencyObject;
        int current = stops.FindIndex(stop => focused is not null && IsSelfOrAncestor(stop, focused));
        int next = current < 0
            ? (forward ? 0 : stops.Count - 1)
            : (current + (forward ? 1 : -1) + stops.Count) % stops.Count;   // the loop
        _ = FocusManager.TryFocusAsync(stops[next], FocusState.Keyboard);
        return true;
    }

    // The elements Tab can stop at, in the order they are drawn. Hidden parts are skipped.
    static void CollectFocusStops(UIElement element, List<UIElement> stops)
    {
        if (element.Visibility != Microsoft.UI.Xaml.Visibility.Visible) return;
        bool enabled = element is not Microsoft.UI.Xaml.Controls.Control control || control.IsEnabled;
        bool isRow = element is Microsoft.UI.Xaml.Controls.Primitives.SelectorItem;   // a list row: its buttons count
        if (element.IsTabStop && enabled && !isRow)
        {
            stops.Add(element);
            return;   // not the parts inside it (e.g. the text area inside a text box)
        }
        int count = VisualTreeHelper.GetChildrenCount(element);
        for (int i = 0; i < count; i++)
            if (VisualTreeHelper.GetChild(element, i) is UIElement child) CollectFocusStops(child, stops);
    }

    static bool IsSelfOrAncestor(DependencyObject ancestor, DependencyObject element)
    {
        for (DependencyObject? e = element; e is not null; e = VisualTreeHelper.GetParent(e))
            if (e == ancestor) return true;
        return false;
    }

    static void AddShortcut(UIElement view, VirtualKey key, Func<bool> action, VirtualKeyModifiers modifiers = VirtualKeyModifiers.None)
    {
        var accelerator = new KeyboardAccelerator { Key = key, Modifiers = modifiers };
        accelerator.Invoked += (_, args) => args.Handled = action();   // not handled = the key goes on, e.g. into the name box
        view.KeyboardAccelerators.Add(accelerator);
    }
}
