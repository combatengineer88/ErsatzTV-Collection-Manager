using System.Windows;
using System.Net.Http;
using System.Text.Json;
using System.IO;
using System.Security.Cryptography;
using System.Diagnostics;
namespace Manager;
public static class Updater{
 public static async Task Run(string version,Window owner){
 using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(10)};http.DefaultRequestHeaders.UserAgent.ParseAdd("ErsatzTVCollectionManager/"+version);
 using var doc=JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/combatengineer88/ErsatzTV-Collection-Manager/releases/latest"));
 var tag=doc.RootElement.GetProperty("tag_name").GetString()??"";
 if(!System.Version.TryParse(tag.TrimStart('v'),out var next)||next<=System.Version.Parse(version)){MessageBox.Show("No newer stable release found.");return;}
 var assets=doc.RootElement.GetProperty("assets").EnumerateArray().ToArray();
 string Url(string name)=>assets.Single(x=>x.GetProperty("name").GetString()==name).GetProperty("browser_download_url").GetString()!;
 const string file="ErsatzTVCollectionManager-Setup.exe";
 if(MessageBox.Show("Install "+tag+" from GitHub? The application will close. The installer will open; choose your existing installation location.","Update",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 var hashText=await http.GetStringAsync(Url("SHA256SUMS.txt"));var expected=hashText.Split('\n').Select(x=>x.Trim().Split(' ',StringSplitOptions.RemoveEmptyEntries)).Single(x=>x.Length==2&&x[1]==file)[0];
 var folder=Path.Combine(Path.GetTempPath(),"ErsatzTVCollectionManager",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);var path=Path.Combine(folder,file);
 using(var input=await http.GetStreamAsync(Url(file)))using(var output=File.Create(path))await input.CopyToAsync(output);
 using(var input=File.OpenRead(path)){var actual=Convert.ToHexString(await SHA256.HashDataAsync(input));if(!string.Equals(actual,expected,StringComparison.OrdinalIgnoreCase)){File.Delete(path);throw new InvalidOperationException("Installer checksum mismatch.");}}
 Process.Start(new ProcessStartInfo(path){UseShellExecute=true});owner.Close();
 }
}