using System.Runtime.InteropServices;
namespace MiniCommandCenter.Infrastructure;
/// <summary>Temporarily disables the current user's screensaver setting and restores its prior state.</summary>
public sealed class ScreensaverGuard : IDisposable
{
    private const uint GetActive = 0x0010;
    private const uint SetActive = 0x0011;
    [DllImport("user32.dll", EntryPoint="SystemParametersInfoW", SetLastError=true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSetting(uint action, uint param, out int value, uint flags);
    [DllImport("user32.dll", EntryPoint="SystemParametersInfoW", SetLastError=true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetSetting(uint action, uint param, IntPtr value, uint flags);
    private bool changed;
    private bool originallyEnabled;
    public bool Active => changed;
    public bool Set(bool prevent)
    {
        if (prevent == changed) return true;
        if (prevent)
        {
            if (!GetSetting(GetActive, 0, out int state, 0)) return false;
            originallyEnabled = state != 0;
            if (!originallyEnabled) return true;
            if (!SetSetting(SetActive, 0, IntPtr.Zero, 0)) return false;
            changed = true;
            return true;
        }
        if (changed && !SetSetting(SetActive, originallyEnabled ? 1u : 0u, IntPtr.Zero, 0)) return false;
        changed = false;
        return true;
    }
    public void Dispose() => Set(false);
}
