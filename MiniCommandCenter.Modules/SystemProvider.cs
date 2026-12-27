using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using MiniCommandCenter.Core;
namespace MiniCommandCenter.Modules;
public sealed class SystemProvider:IDataProvider<SystemInfo>
{
 public string Id=>"System";public TimeSpan Interval=>TimeSpan.FromSeconds(10);
 private ulong prevI,prevK,prevU;private bool sampled;
 [StructLayout(LayoutKind.Sequential)]private struct FT{public uint Low,High;public ulong V=>((ulong)High<<32)|Low;}
 [DllImport("kernel32.dll")][return:MarshalAs(UnmanagedType.Bool)]private static extern bool GetSystemTimes(out FT i,out FT k,out FT u);
 [StructLayout(LayoutKind.Sequential)]private struct Mem{public uint Length,Load;public ulong Total,Available,P1,P2,V1,V2,V3;}
 [DllImport("kernel32.dll")][return:MarshalAs(UnmanagedType.Bool)]private static extern bool GlobalMemoryStatusEx(ref Mem m);
 public Task<SystemInfo> FetchAsync(CancellationToken ct)
 {
  ct.ThrowIfCancellationRequested();double cpu=0;
  if(GetSystemTimes(out var i,out var k,out var u)){
   if(sampled){ulong t=k.V-prevK+u.V-prevU;ulong idle=i.V-prevI;cpu=t==0?0:Math.Clamp(100.0*(t-Math.Min(t,idle))/t,0,100);}
   prevI=i.V;prevK=k.V;prevU=u.V;sampled=true;
  }
  var m=new Mem{Length=(uint)Marshal.SizeOf<Mem>()};if(!GlobalMemoryStatusEx(ref m))throw new InvalidOperationException("RAM unavailable");
  var d=DriveInfo.GetDrives().FirstOrDefault(x=>x.IsReady&&x.Name.Equals(Path.GetPathRoot(Environment.SystemDirectory),StringComparison.OrdinalIgnoreCase));
  string net=NetworkInterface.GetAllNetworkInterfaces().Any(x=>x.OperationalStatus==OperationalStatus.Up&&x.NetworkInterfaceType!=NetworkInterfaceType.Loopback&&x.NetworkInterfaceType!=NetworkInterfaceType.Tunnel)?"Connected":"Offline";
  return Task.FromResult(new SystemInfo(cpu,(m.Total-m.Available)/1073741824.0,m.Total/1073741824.0,d is null?0:(d.TotalSize-d.AvailableFreeSpace)/1073741824.0,d is null?0:d.TotalSize/1073741824.0,net,TimeSpan.FromMilliseconds(Environment.TickCount64)));
 }
}
