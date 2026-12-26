namespace MiniCommandCenter.Infrastructure;
public sealed class AppLog
{
 private readonly string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MiniCommandCenter","app.log");
 public void Write(string category,string message)
 {
  try { Directory.CreateDirectory(Path.GetDirectoryName(file)!); if(File.Exists(file) && new FileInfo(file).Length>1_000_000) File.Move(file,file+".old",true); File.AppendAllText(file,$"{DateTimeOffset.Now:O} [{category}] {message}{Environment.NewLine}"); }
  catch(IOException) { } catch(UnauthorizedAccessException) { }
 }
}
