namespace BayrakAvi;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Dark; // native controls (Entry, dialogs) match the dark design
    }

    // On desktop the window opens at phone size.
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new MainPage()) { Title = Localization.Loc.Instance["AppName"], Width = 440, Height = 900 };
}
