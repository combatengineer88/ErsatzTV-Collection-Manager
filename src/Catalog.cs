using Microsoft.Data.Sqlite;
using System.IO;
namespace Manager;
public sealed record MediaRow(int Id,string Type,string Library,string Title,int? Year,string Rating,string Genres,string Studios,string Actors,string Directors,string Tags){
 public IEnumerable<string> Values(string field)=>field switch {
 "Decade"=>Year.HasValue?new[]{(Year.Value/10*10).ToString()}:Array.Empty<string>(),
 "Rating"=>new[]{Rating},
 "Genre"=>Split(Genres),"Studio"=>Split(Studios),"Actor"=>Split(Actors),"Director"=>Split(Directors),"Tag"=>Split(Tags),_=>Array.Empty<string>()};
 static string[] Split(string s)=>s.Split((char)31,StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
}
public sealed record Catalog(string[] Libraries,List<MediaRow> Items){
 public static string Find(){
 var roots=new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"ErsatzTV"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ErsatzTV"),@"I:\ersatztv"};
 var found=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 foreach(var root in roots){if(!Directory.Exists(root))continue;foreach(var p in Directory.EnumerateFiles(root,"ersatztv.sqlite3",new EnumerationOptions{RecurseSubdirectories=true,IgnoreInaccessible=true,MaxRecursionDepth=4,AttributesToSkip=FileAttributes.ReparsePoint}))found.Add(p);}
 if(found.Count>1)throw new InvalidOperationException("Multiple databases found. Browse to the active ErsatzTV database.");
 return found.SingleOrDefault()??"";
 }
 public static Catalog Load(string path){
 using var db=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Path.GetFullPath(path),Mode=SqliteOpenMode.ReadOnly,Pooling=false,DefaultTimeout=5}.ToString());db.Open();
 using var cmd=db.CreateCommand();cmd.CommandText="PRAGMA query_only=ON";cmd.ExecuteNonQuery();
 using var tx=db.BeginTransaction(deferred:true);cmd.Transaction=tx;
 cmd.CommandText="SELECT DISTINCT l.Name FROM Library l JOIN LocalLibrary ll ON ll.Id=l.Id ORDER BY l.Name";
 var names=new List<string>();using(var r=cmd.ExecuteReader())while(r.Read())if(!r.IsDBNull(0))names.Add(r.GetString(0));
 var items=new List<MediaRow>();
 foreach(var type in new[]{"Movie","Show"}){
 string Meta(string table)=>"(SELECT group_concat(DISTINCT_NAME,char(31)) FROM (SELECT DISTINCT Name AS DISTINCT_NAME FROM "+table+" WHERE "+type+"MetadataId=m.Id AND Name IS NOT NULL))";
 string director=type=="Movie"?Meta("Director"):"''";
 cmd.CommandText=$"SELECT DISTINCT i.Id,l.Name,m.Title,m.Year,COALESCE(m.ContentRating,''),COALESCE({Meta("Genre")},''),COALESCE({Meta("Studio")},''),COALESCE({Meta("Actor")},''),COALESCE({director},''),COALESCE({Meta("Tag")},'') FROM {type}Metadata m JOIN MediaItem i ON i.Id=m.{type}Id JOIN LibraryPath p ON p.Id=i.LibraryPathId JOIN Library l ON l.Id=p.LibraryId JOIN LocalLibrary ll ON ll.Id=l.Id WHERE m.Title IS NOT NULL";
 using var r=cmd.ExecuteReader();while(r.Read())items.Add(new MediaRow(r.GetInt32(0),type.ToLowerInvariant(),r.GetString(1),r.GetString(2),r.IsDBNull(3)?null:r.GetInt32(3),r.GetString(4),r.GetString(5),r.GetString(6),r.GetString(7),r.GetString(8),r.GetString(9)));
 }
 return new Catalog(names.ToArray(),items.GroupBy(x=>(x.Type,x.Id)).Select(g=>g.First()).ToList());
 }
}