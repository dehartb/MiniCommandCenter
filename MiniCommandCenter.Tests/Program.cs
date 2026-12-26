using MiniCommandCenter.Infrastructure;
using MiniCommandCenter.Core;
var path=Path.Combine(Path.GetTempPath(),"mcc-tests-"+Guid.NewGuid().ToString("N"),"settings.json");
var store=new SettingsStore(path);
void Check(bool ok,string name) {if(!ok)throw new Exception("FAILED: "+name);Console.WriteLine("PASS "+name);}
Check(!store.Load().General.ShowSeconds,"missing file defaults");
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
File.WriteAllText(path,"{broken");Check(!store.Load().Location.UseZipOverride,"invalid JSON defaults");
File.WriteAllText(path,"{\"ShowSeconds\":true,\"UseZipOverride\":true,\"ZipCode\":\"33755\"}");
var migrated=store.Load();Check(migrated.General.ShowSeconds && migrated.Location.UseZipOverride && migrated.Location.ZipCode=="33755","V4 migration");
File.WriteAllText(path,"{\"General\":{\"ShowSeconds\":true},\"Location\":{\"UseZipOverride\":true,\"ZipCode\":\"oops\"}}");
Check(store.Load().General.ShowSeconds && !store.Load().Location.UseZipOverride,"partial and invalid settings");
var settings=AppSettings.Defaults();settings.General.ShowSeconds=true;store.Save(settings);
Check(store.Load().General.ShowSeconds,"roundtrip");
Check(SettingsStore.ValidZip("00501") && !SettingsStore.ValidZip("abcde"),"ZIP validation");
Directory.Delete(Path.GetDirectoryName(path)!,true);
Console.WriteLine("All settings tests passed.");
