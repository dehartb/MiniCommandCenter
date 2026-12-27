using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using MiniCommandCenter.Core;
namespace MiniCommandCenter.Modules;
public sealed class NetworkProvider:IDataProvider<NetworkInfo>
{
 public string Id=>"Network";public TimeSpan Interval=>TimeSpan.FromSeconds(2);
 private string? prevId;private long prevRx,prevTx,prevTick;
 public Task<NetworkInfo> FetchAsync(CancellationToken ct)
 {
  ct.ThrowIfCancellationRequested();
  var all=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up&&n.NetworkInterfaceType is not(NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)).ToArray();
  var n=all.FirstOrDefault(x=>x.GetIPProperties().GatewayAddresses.Any(a=>a.Address.AddressFamily==AddressFamily.InterNetwork))??all.FirstOrDefault();
  if(n is null){prevId=null;return Task.FromResult(new NetworkInfo("None","Offline","-","-",0,0,0,"N/A"));}
  var p=n.GetIPProperties();string ip=p.UnicastAddresses.FirstOrDefault(x=>x.Address.AddressFamily==AddressFamily.InterNetwork)?.Address.ToString()??"N/A";
  string gw=p.GatewayAddresses.FirstOrDefault(x=>x.Address.AddressFamily==AddressFamily.InterNetwork)?.Address.ToString()??"N/A";
  double down=0,up=0;
  try{var stat=n.GetIPv4Statistics();long now=Stopwatch.GetTimestamp();if(n.Id==prevId&&prevTick>0&&now>prevTick&&stat.BytesReceived>=prevRx&&stat.BytesSent>=prevTx){double sec=(now-prevTick)/(double)Stopwatch.Frequency;down=(stat.BytesReceived-prevRx)*8.0/sec/1e6;up=(stat.BytesSent-prevTx)*8.0/sec/1e6;}prevId=n.Id;prevTick=now;prevRx=stat.BytesReceived;prevTx=stat.BytesSent;}catch(NetworkInformationException){prevId=null;}
  bool wifi=n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211;
  return Task.FromResult(new NetworkInfo(n.Name,wifi?"Wi-Fi":"Ethernet/other",ip,gw,n.Speed/1e6,Math.Max(0,down),Math.Max(0,up),wifi?WifiSignal():"N/A"));
 }
 private static string WifiSignal()
 {
  try{using var p=Process.Start(new ProcessStartInfo("netsh","wlan show interfaces"){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true});if(p is null)return "Unavailable";string text=p.StandardOutput.ReadToEnd();if(!p.WaitForExit(2000)){p.Kill();return "Unavailable";}var m=System.Text.RegularExpressions.Regex.Match(text,@"(?im)^\s*Signal\s*:\s*(\d{1,3})%");return m.Success?m.Groups[1].Value+"%":"Unavailable";}catch{return "Unavailable";}
 }
}
public sealed class LatencyProvider:IDataProvider<LatencyInfo>
{
 private readonly Func<string> target;public string Id=>"Latency";public TimeSpan Interval=>TimeSpan.FromSeconds(15);
 public LatencyProvider(Func<string> target)=>this.target=target;
 public async Task<LatencyInfo> FetchAsync(CancellationToken ct)
 {
  string host=target();using var ping=new Ping();try{var reply=await ping.SendPingAsync(host,TimeSpan.FromSeconds(2),Array.Empty<byte>(),new PingOptions(),ct);return new(host,reply.Status==IPStatus.Success?$"{reply.RoundtripTime} ms":"No response");}
  catch(PingException){return new(host,"Unavailable");}
 }
}
