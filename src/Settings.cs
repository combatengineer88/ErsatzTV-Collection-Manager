using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
namespace Manager;
public sealed record Saved(string Server,string Key,string Database);
public static class Settings{
 static string PathName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ErsatzTVCollectionManager","connection.dat");
 public static void Save(string server,string key,string db,bool remember){if(!remember){File.Delete(PathName);return;}Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);File.WriteAllBytes(PathName,ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(new Saved(server,key,db)),null,DataProtectionScope.CurrentUser));}
 public static Saved? Load(){try{return JsonSerializer.Deserialize<Saved>(ProtectedData.Unprotect(File.ReadAllBytes(PathName),null,DataProtectionScope.CurrentUser));}catch{return null;}}
}