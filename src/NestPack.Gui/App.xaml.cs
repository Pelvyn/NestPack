using Microsoft.UI.Xaml;
using NestPack.Localization;
using NestPack.Services;

namespace NestPack;

public partial class App : Application
{
    public static MainWindow? MainWindowInstance { get; private set; }

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        string[] commandLine = Environment.GetCommandLineArgs();
        if (commandLine.Length > 1)
        {
            // Headless packaging CLI: NestPack.exe pack <folder> -o <out.exe> [...]
            int code = CliRunner.Run(commandLine.Skip(1).ToArray());
            Environment.Exit(code);
            return;
        }

        LanguageSettings.Load();
        Loc.Initialize(LanguageSettings.OverrideCode);

        var window = new MainWindow();
        MainWindowInstance = window;
        window.Activate();
    }
}
