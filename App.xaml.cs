namespace zbeubarium_app;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    // shell est la racine de l’app
    protected override Window CreateWindow(IActivationState? activationState)
        => new Window(new AppShell());
}
