using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using ShotMarker.Plugin.Ui;
using Xunit;

namespace ShotMarker.Plugin.Tests;

/// <summary>The window is dark when GRT is, and changes with it.</summary>
public class LookTests
{
    private static App App => (App)Application.Current!;

    private static void With(Action<ImportWindow, ImportViewModel> test)
    {
        var vm = new ImportViewModel(null);
        var w = new ImportWindow(vm);
        w.Show();
        Dispatcher.UIThread.RunJobs();
        try { test(w, vm); }
        finally { w.Close(); App.Follow(null); }
    }

    /// <summary>The colour the window paints at a point of the (empty) target area.</summary>
    private static Color TargetArea(Window w)
    {
        Dispatcher.UIThread.RunJobs();
        using var frame = w.CaptureRenderedFrame()!;
        var px = new byte[4];
        unsafe
        {
            fixed (byte* p = px)
                frame.CopyPixels(new PixelRect(900, 200, 1, 1), (IntPtr)p, 4, 4);
        }
        // green is the middle byte in both BGRA and RGBA, and the greys asked about here are near neutral
        return Color.FromRgb(px[1], px[1], px[1]);
    }

    [AvaloniaFact]
    public void FollowsTheHostAndItsChanges() => With((w, _) =>
    {
        var grt = new FakeGrt("", "") { Dark = true };
        App.FollowHost(grt);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(ThemeVariant.Dark, w.ActualThemeVariant);
        Assert.True(TargetArea(w).G < 64);   // was a fixed white

        grt.PickPreset(false);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(ThemeVariant.Light, w.ActualThemeVariant);
        Assert.Equal(255, TargetArea(w).G);
    });

    [AvaloniaFact]
    public void AHostThatDoesNotAnswerLeavesTheLook() => With((w, _) =>
    {
        App.Follow(true);
        App.FollowHost(new FakeGrt("", "") { LookError = new TimeoutException() });
        App.FollowHost(new FakeGrt("", "") { Dark = null });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(ThemeVariant.Dark, w.ActualThemeVariant);
    });

    [Fact]
    public void TheLookIsKnownBeforeTheWindowOpens()
    {
        Assert.True(Program.LookAtStart(new FakeGrt("", "") { Dark = true }));
        Assert.False(Program.LookAtStart(new FakeGrt("", "") { Dark = false }));
        Assert.Null(Program.LookAtStart(new FakeGrt("", "") { LookError = new TimeoutException() }));
        Assert.Null(Program.LookAtStart(null));
    }

    /// <summary>Set SHOTMARKER_PICTURES to a folder to get a picture of both looks.</summary>
    [AvaloniaFact]
    public void Pictures()
    {
        if (Environment.GetEnvironmentVariable("SHOTMARKER_PICTURES") is not { Length: > 0 } dir) return;
        With((w, vm) =>
        {
            foreach (bool opened in new[] { false, true })
            {
                if (opened) vm.OpenExport(Fixtures.Tar);
                foreach (bool dark in new[] { true, false })
                {
                    App.Follow(dark);
                    Dispatcher.UIThread.RunJobs();
                    using var frame = w.CaptureRenderedFrame()!;
                    frame.Save(Path.Combine(dir, (dark ? "dark" : "light") + (opened ? "-open" : "-empty") + ".png"));
                }
            }
        });
    }
}
