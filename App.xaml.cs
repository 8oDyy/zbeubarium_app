namespace zbeubarium_app;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    // Le Shell est la racine de l’app
    protected override Window CreateWindow(IActivationState? activationState)
        => new Window(new AppShell());
}
