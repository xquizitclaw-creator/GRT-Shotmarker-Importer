using GrtPluginKit.Ipc;

namespace ShotMarker.Plugin.Ui;

/// <summary>What the window asks of GRT. An interface so the view model can be tested
/// without a GRT on the other end of a socket.</summary>
internal interface IGrtHost
{
    Task<(long handle, string caption, string file)> GetTabOnTopAsync();
    Task LoadFileAsync(string path);

    /// <summary>Whether GRT shows a dark colour preset; null when its preset does not say.</summary>
    Task<bool?> IsDarkAsync();

    /// <summary>Raised (on any thread) when the user picks another colour preset in GRT.</summary>
    event Action? LookChanged;
}

internal sealed class GrtClientHost(GrtClient client) : IGrtHost
{
    public Task<(long handle, string caption, string file)> GetTabOnTopAsync() => client.GetTabOnTopAsync();
    public Task LoadFileAsync(string path) => client.LoadFileAsync(path);
    public async Task<bool?> IsDarkAsync() => (await client.GetColorPresetAsync()).IsDark;
    public event Action? LookChanged
    {
        add => client.ColorPresetChanged += value;
        remove => client.ColorPresetChanged -= value;
    }
}
