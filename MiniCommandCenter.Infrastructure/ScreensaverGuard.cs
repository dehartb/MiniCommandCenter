using System.Runtime.InteropServices;
namespace MiniCommandCenter.Infrastructure;
public sealed class ScreensaverGuard:IDisposable
{
 [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]private static extern bool Get(uint action,uint param,out int result,uint flags);
 [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]private static extern bool SetValue(uint action,uint param,IntPtr ptr,uint flags);
 private bool changed;
 public bool Set(bool prevent)
 {
  if(prevent){if(changed)return true;if(!Get(0x10,0,out int was,0))return false;if(was==0)return true;if(!SetValue(0x11,0,IntPtr.Zero,0))return false;changed=true;return true;}
  if(changed&&!SetValue(0x11,1,IntPtr.Zero,0))return false;changed=false;return true;
 }
 public void Dispose()=>Set(false);
}
