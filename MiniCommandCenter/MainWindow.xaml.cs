using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
namespace MiniCommandCenter;
public partial class MainWindow : Window
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private ulong previousIdle, previousKernel, previousUser;
    private bool hasCpuSample;
    private bool fullScreen;
    private WindowState oldState;
    private WindowStyle oldStyle;
    private ResizeMode oldResize;
    public MainWindow()
    {
        InitializeComponent();
        timer.Tick += (_, _) => Refresh();
        timer.Start();
        Refresh();
        Closed += (_, _) => timer.Stop();
    }
    [StructLayout(LayoutKind.Sequential)] private struct FileTime { public uint Low; public uint High; public ulong Value => ((ulong)High << 32) | Low; }
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatus
    {
        public uint Length; public uint MemoryLoad; public ulong TotalPhysical; public ulong AvailablePhysical;
        public ulong TotalPageFile; public ulong AvailablePageFile; public ulong TotalVirtual; public ulong AvailableVirtual; public ulong AvailableExtendedVirtual;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Auto)] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
    private void Refresh()
    {
        ClockText.Text = DateTime.Now.ToString("h:mm:ss tt");
        DateText.Text = DateTime.Now.ToString("dddd, MMMM d, yyyy");
        try
        {
            if (GetSystemTimes(out var idle, out var kernel, out var user))
            {
                if (hasCpuSample)
                {
                    ulong idleDelta = idle.Value - previousIdle;
                    ulong totalDelta = kernel.Value - previousKernel + user.Value - previousUser;
                    double percent = totalDelta == 0 ? 0 : Math.Clamp(100.0 * (totalDelta - Math.Min(idleDelta, totalDelta)) / totalDelta, 0, 100);
                    CpuText.Text = $"{percent:0}%"; CpuBar.Value = percent;
                }
                else CpuText.Text = "Sampling...";
                previousIdle = idle.Value; previousKernel = kernel.Value; previousUser = user.Value; hasCpuSample = true;
            }
            var mem = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
            if (GlobalMemoryStatusEx(ref mem) && mem.TotalPhysical > 0)
            {
                double used = (mem.TotalPhysical - mem.AvailablePhysical) / 1073741824.0;
                double total = mem.TotalPhysical / 1073741824.0;
                RamText.Text = $"{used:0.0}/{total:0.0} GB"; RamBar.Value = mem.MemoryLoad;
            }
            var drive = DriveInfo.GetDrives().FirstOrDefault(d => d.IsReady && d.Name.Equals(Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase));
            DiskText.Text = drive == null ? "SSD: unavailable" : $"System drive: {(drive.TotalSize - drive.AvailableFreeSpace) / 1073741824.0:0.0} / {drive.TotalSize / 1073741824.0:0.0} GB used";
            bool connected = NetworkInterface.GetAllNetworkInterfaces().Any(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel);
            NetworkText.Text = connected ? "Network adapter: connected" : "Network adapter: disconnected";
            UptimeText.Text = $"Uptime: {TimeSpan.FromMilliseconds(Environment.TickCount64):dd\\.hh\\:mm\\:ss}";
        }
        catch (Exception ex) { NetworkText.Text = "Telemetry unavailable: " + ex.Message; }
    }
    private void Launch(string executable, string? arguments = null)
    {
        try { Process.Start(new ProcessStartInfo(executable) { Arguments = arguments ?? "", UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show($"Could not launch {executable}: {ex.Message}", "Launch error", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
    private void Browser_Click(object sender, RoutedEventArgs e) => Launch("https://www.bing.com");
    private void Files_Click(object sender, RoutedEventArgs e) => Launch("explorer.exe");
    private void Calculator_Click(object sender, RoutedEventArgs e) => Launch("calc.exe");
    private void Settings_Click(object sender, RoutedEventArgs e) => Launch("ms-settings:");
    private void Terminal_Click(object sender, RoutedEventArgs e) => Launch("cmd.exe");
    private void Notepad_Click(object sender, RoutedEventArgs e) => Launch("notepad.exe");
    private void Fullscreen_Click(object sender, RoutedEventArgs e)
    {
        if (!fullScreen)
        {
            oldState = WindowState; oldStyle = WindowStyle; oldResize = ResizeMode;
            WindowState = WindowState.Normal; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; WindowState = WindowState.Maximized;
        }
        else { WindowState = WindowState.Normal; WindowStyle = oldStyle; ResizeMode = oldResize; WindowState = oldState; }
        fullScreen = !fullScreen;
        ((System.Windows.Controls.Button)sender).Content = fullScreen ? "EXIT FULLSCREEN" : "FULLSCREEN";
    }
}
