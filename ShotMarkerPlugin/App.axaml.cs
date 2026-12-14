using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using ShotMarker.Plugin.Ui;

namespace ShotMarker.Plugin;

public sealed class App : Application
{
    /// <summary>Set by Program before the app starts; null when not attached to GRT.</summary>
    internal static IGrtHost? Grt { get; set; }

    /// <summary>Whether GRT shows a dark colour preset; null = not known (not attached, or no answer yet), then
    /// the window follows the computer's own light or dark setting.</summary>
    internal static bool? HostIsDark { get; set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        Follow(HostIsDark);
    }

    internal void Follow(bool? dark) =>
        RequestedThemeVariant = dark switch { true => ThemeVariant.Dark, false => ThemeVariant.Light, null => ThemeVariant.Default };

    /// <summary>Takes over GRT's light or dark look now and whenever the user picks another colour preset. A GRT
    /// that does not answer leaves the look as it is.</summary>
    internal void FollowHost(IGrtHost host)
    {
        host.LookChanged += () => Dispatcher.UIThread.Post(() => _ = TakeLookAsync(host));
        _ = TakeLookAsync(host);
    }

    private async Task TakeLookAsync(IGrtHost host)
    {
        try { if (await host.IsDarkAsync() is { } dark) Follow(dark); }
        catch { /* the look stays as it is */ }
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new ImportWindow(new ImportViewModel(Grt));
            if (Grt is { } host) FollowHost(host);
        }
        base.OnFrameworkInitializationCompleted();
    }
}
