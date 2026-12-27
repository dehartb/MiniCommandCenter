using System.Runtime.InteropServices;
namespace MiniCommandCenter.Infrastructure;
public sealed class DisplayAwake
{
 [DllImport("kernel32.dll")]private static extern uint SetThreadExecutionState(uint flags);
 private bool enabled;
 public void Set(bool value)
 {
  if(value==enabled)return;
  if(SetThreadExecutionState(value?0x80000002u:0x80000000u)!=0)enabled=value;
 }
}
