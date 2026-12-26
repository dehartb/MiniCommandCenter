using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using MiniCommandCenter.Core;
namespace MiniCommandCenter.Modules;
public sealed class SystemProvider : IDataProvider<SystemInfo>, IModule
{
 public string Id=>"System"; public string DisplayName=>"Windows system"; public TimeSpan Interval=>TimeSpan.FromSeconds(10);
 private ulong prevIdle,prevKernel,prevUser;
 private bool sampled;
 [StructLayout(LayoutKind.Sequential)] private struct FileTime { public uint Low,High; public ulong Value=>((ulong)High<<32)|Low; }
 [DllImport("kernel32.dll")] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool GetSystemTimes(out FileTime idle,out FileTime kernel,out FileTime user);
 [StructLayout(LayoutKind.Sequential)] private struct MemoryStatus { public uint Length,Load; public ulong TotalPhysical,AvailablePhysical,TotalPageFile,AvailablePageFile,TotalVirtual,AvailableVirtual,AvailableExtendedVirtual; }
 [DllImport("kernel32.dll")] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
 public Task<SystemInfo> FetchAsync(CancellationToken ct)
 {
  ct.ThrowIfCancellationRequested();
  double cpu=0;
  if(GetSystemTimes(out var idle,out var kernel,out var user))
  {
   if(sampled) { ulong total=kernel.Value-prevKernel+user.Value-prevUser; ulong idleDelta=idle.Value-prevIdle;cpu=total==0?0:Math.Clamp(100.0*(total-Math.Min(total,idleDelta))/total,0,100); }
   prevIdle=idle.Value;prevKernel=kernel.Value;prevUser=user.Value;sampled=true;
  }
  var mem=new MemoryStatus { Length=(uint)Marshal.SizeOf<MemoryStatus>() };
  if(!GlobalMemoryStatusEx(ref mem)) throw new InvalidOperationException("Memory metrics unavailable");
  var drive=DriveInfo.GetDrives().FirstOrDefault(d=>d.IsReady && d.Name.Equals(Path.GetPathRoot(Environment.SystemDirectory),StringComparison.OrdinalIgnoreCase));
  string network=NetworkInterface.GetAllNetworkInterfaces().Any(n=>n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType!=NetworkInterfaceType.Loopback && n.NetworkInterfaceType!=NetworkInterfaceType.Tunnel)?"Connected":"Disconnected";
  return Task.FromResult(new SystemInfo(cpu,(mem.TotalPhysical-mem.AvailablePhysical)/1073741824.0,mem.TotalPhysical/1073741824.0,drive is null?0:(drive.TotalSize-drive.AvailableFreeSpace)/1073741824.0,drive is null?0:drive.TotalSize/1073741824.0,network,TimeSpan.FromMilliseconds(Environment.TickCount64)));
 }
}
