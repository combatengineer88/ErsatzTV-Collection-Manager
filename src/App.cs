using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Reflection;
using System.Collections.ObjectModel;
using System.IO;
using Microsoft.Win32;
using System.Diagnostics;

namespace Manager;
public record Collection(int Id,string Name,string Query);
public class Proposal {
 public bool Selected {get;set;}=true;
 public string Name {get;set;}="";
 public string Query {get;set;}="";
 public string Status {get;set;}="Pending";
}
public static class Queries {
 public static string Quote(string value) => "\"" + value.Replace("\\","\\\\").Replace("\"","\\\"") + "\"";
 public static string Build(string type,IEnumerable<string> libraries,string field,string value) {
 var names=libraries.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
 if(names.Length==0) throw new InvalidOperationException("Select at least one library.");
 if(type!="movie" && type!="show") throw new InvalidOperationException("Invalid media type.");
 string q="type:"+type+" AND ("+string.Join(" OR ",names.Select(n=>"library_name:"+Quote(n)))+")";
 if(field=="Decade") { if(!int.TryParse(value,out int year)||year<1900||year>2090||year%10!=0) throw new InvalidOperationException("Enter a decade such as 1980."); return q+$" AND release_date:[{year}0101 TO {year+9}1231]"; }
 if(string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("Enter a category value.");
 string key=field switch {"Genre"=>"genre","Studio"=>"studio","Actor"=>"actor","Director" when type=="movie"=>"director","Tag"=>"tag_full","Franchise / Collection"=>"collection","Rating"=>"content_rating",_=>throw new InvalidOperationException("Unsupported field for this media type.")};
 return q+" AND "+key+":"+Quote(value.Trim());
 }
}
public sealed class MainWindow:Window {
 readonly TextBox server=new(){Text="http://127.0.0.1:8409"}, libraryNames=new(){AcceptsReturn=true,Height=90,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}, values=new(){Text="Action\nComedy\nDrama\nHorror\nScience Fiction\nWestern",AcceptsReturn=true,Height=115,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 readonly PasswordBox key=new();
 readonly ListBox libs=new(){Height=120};
 readonly ComboBox type=new(){ItemsSource=new[]{"movie","show"},SelectedIndex=0}, category=new(){ItemsSource=new[]{"Genre","Decade","Studio","Actor","Director","Tag","Franchise / Collection","Rating"},SelectedIndex=0};
 readonly TextBlock status=new(){Text="Not connected",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(8)};
 readonly ObservableCollection<Proposal> proposals=new();
 readonly DataGrid grid=new(){AutoGenerateColumns=false,CanUserAddRows=false,Margin=new Thickness(8),MinHeight=200};
 readonly DataGrid existing=new(){IsReadOnly=true,AutoGenerateColumns=true,CanUserAddRows=false,Margin=new Thickness(8)};
 readonly StackPanel left=new(){Margin=new Thickness(12)};
 readonly List<Button> buttons=new();
 HttpClient? client;
 static string Version => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)??"unknown";
 public MainWindow(){
 Title="ErsatzTV Collection Manager v"+Version; Width=1250;Height=800;MinWidth=850;MinHeight=600;WindowStartupLocation=WindowStartupLocation.CenterScreen;
 Background=new SolidColorBrush(Color.FromRgb(239,243,248));
 var root=new DockPanel();Content=root;
 var menu=new Menu();var file=new MenuItem{Header="_File"};var exit=new MenuItem{Header="E_xit"};exit.Click+=(_,_)=>Close();file.Items.Add(exit);menu.Items.Add(file);
 var help=new MenuItem{Header="_Help"};var about=new MenuItem{Header="About"};about.Click+=(_,_)=>MessageBox.Show("ErsatzTV Collection Manager "+Version+"\nIndependent companion for ErsatzTV Legacy.");help.Items.Add(about);menu.Items.Add(help);DockPanel.SetDock(menu,Dock.Top);root.Children.Add(menu);
 var header=new TextBlock{Text="ErsatzTV  /  Collection Manager   •   v"+Version,FontSize=26,FontWeight=FontWeights.SemiBold,Foreground=Brushes.White,Background=new SolidColorBrush(Color.FromRgb(28,49,74)),Padding=new Thickness(20)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
 DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);
 var scroll=new ScrollViewer{Content=left,Width=320,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};DockPanel.SetDock(scroll,Dock.Left);root.Children.Add(scroll);
 Add("Server URL",server);Add("API key (if required)",key);Button("Connect / refresh",async()=>{await Connect();});
 Add("Exact ErsatzTV library names (one per line)",libraryNames);Button("Load library checklist",()=>{libs.Items.Clear();proposals.Clear();foreach(var n in Lines(libraryNames.Text))libs.Items.Add(new CheckBox{Content=n,IsChecked=false,Margin=new Thickness(3)});return Task.CompletedTask;});
 Add("Included libraries",libs);Button("Select all libraries",()=>{foreach(CheckBox c in libs.Items)c.IsChecked=true;proposals.Clear();return Task.CompletedTask;});Button("Clear library selection",()=>{foreach(CheckBox c in libs.Items)c.IsChecked=false;proposals.Clear();return Task.CompletedTask;});
 Add("Media type",type);Add("Category",category);category.SelectionChanged+=(_,_)=>{values.Text=category.SelectedItem?.ToString()=="Decade"?"1950\n1960\n1970\n1980\n1990\n2000\n2010\n2020":category.SelectedItem?.ToString()=="Genre"?"Action\nComedy\nDrama\nHorror\nScience Fiction\nWestern":"";};
 Add("Category values (one per line)",values);Button("Generate collection proposals",()=>{Generate();return Task.CompletedTask;});
 var tabs=new TabControl{Margin=new Thickness(8)};root.Children.Add(tabs);
 var panel=new DockPanel();var toolbar=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(toolbar,Dock.Top);panel.Children.Add(toolbar);
 Button("Create selected",Apply,toolbar);Button("Export plan",()=>{Export();return Task.CompletedTask;},toolbar);Button("Open ErsatzTV",()=>{OpenServer();return Task.CompletedTask;},toolbar);
 grid.Columns.Add(new DataGridCheckBoxColumn{Header="Create",Binding=new System.Windows.Data.Binding("Selected")});grid.Columns.Add(new DataGridTextColumn{Header="Name",Binding=new System.Windows.Data.Binding("Name"),Width=200});grid.Columns.Add(new DataGridTextColumn{Header="Search query (review in ErsatzTV)",Binding=new System.Windows.Data.Binding("Query"),IsReadOnly=true,Width=new DataGridLength(1,DataGridLengthUnitType.Star)});grid.Columns.Add(new DataGridTextColumn{Header="Status",Binding=new System.Windows.Data.Binding("Status"),IsReadOnly=true,Width=120});grid.ItemsSource=proposals;panel.Children.Add(grid);
 tabs.Items.Add(new TabItem{Header="Smart Collections",Content=panel});tabs.Items.Add(new TabItem{Header="Existing collections",Content=existing});
 Closed+=(_,_)=>client?.Dispose();
 }
 void Add(string label,Control control){left.Children.Add(new TextBlock{Text=label,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,4)});control.Padding=new Thickness(4);left.Children.Add(control);}
 void Button(string label,Func<Task> action,Panel? host=null){var b=new Button{Content=label,Padding=new Thickness(10,7,10,7),Margin=new Thickness(3),Background=new SolidColorBrush(Color.FromRgb(45,92,140)),Foreground=Brushes.White};buttons.Add(b);(host??left).Children.Add(b);b.Click+=async(_,_)=>{foreach(var x in buttons)x.IsEnabled=false;try{await action();}catch(Exception e){status.Text=e.Message;MessageBox.Show(e.Message,"Operation failed");}finally{foreach(var x in buttons)x.IsEnabled=true;}};}
 static string[] Lines(string text)=>text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
 Uri Address(){if(!Uri.TryCreate(server.Text.Trim().TrimEnd('/')+"/",UriKind.Absolute,out var u)|| (u.Scheme!="http"&&u.Scheme!="https")||!string.IsNullOrEmpty(u.UserInfo)||(!u.IsLoopback&&u.Scheme!="https"))throw new InvalidOperationException("Use HTTP only for loopback, or HTTPS for a remote server.");return u;}
 async Task Connect(){client?.Dispose();client=null;var c=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=Address(),Timeout=TimeSpan.FromSeconds(30)};try{if(!string.IsNullOrWhiteSpace(key.Password))c.DefaultRequestHeaders.Add("X-Etv-Api-Key",key.Password);var version=await c.GetStringAsync("api/version");var list=await Read(c);existing.ItemsSource=list;client=c;status.Text="Connected: "+version+" | "+list.Count+" existing smart collections";}catch{c.Dispose();throw;}}
 static async Task<List<Collection>> Read(HttpClient c)=>await c.GetFromJsonAsync<List<Collection>>("api/collections/smart")??throw new InvalidOperationException("Invalid collection response.");
 void Generate(){var names=libs.Items.OfType<CheckBox>().Where(x=>x.IsChecked==true).Select(x=>x.Content.ToString()!).ToArray();var t=type.SelectedItem!.ToString()!;var field=category.SelectedItem!.ToString()!;var rows=Lines(values.Text).Select(v=>new Proposal{Name=v+(field=="Decade"?"s":"")+(t=="movie"?" Movies":" TV Shows"),Query=Queries.Build(t,names,field,v)}).ToArray();if(rows.Length==0)throw new InvalidOperationException("Enter at least one category.");proposals.Clear();foreach(var p in rows)proposals.Add(p);status.Text=rows.Length+" proposals. Review search results in ErsatzTV before creating.";}
 void CommitEdits(){grid.CommitEdit(DataGridEditingUnit.Cell,true);grid.CommitEdit(DataGridEditingUnit.Row,true);}
 async Task Apply(){CommitEdits();var c=client??throw new InvalidOperationException("Connect first.");if(c.BaseAddress!=Address())throw new InvalidOperationException("Server address changed; reconnect.");var rows=proposals.Where(p=>p.Selected).ToArray();if(rows.Length==0)throw new InvalidOperationException("Select proposals first.");if(rows.Any(p=>string.IsNullOrWhiteSpace(p.Name)))throw new InvalidOperationException("Names cannot be blank.");if(MessageBox.Show("Create "+rows.Length+" selected collections? Existing names will be skipped. Verify library filters in ErsatzTV first.","Confirm",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 var old=await Read(c);var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ErsatzTVCollectionManager","Backups");Directory.CreateDirectory(path);File.WriteAllText(Path.Combine(path,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".json"),JsonSerializer.Serialize(old,new JsonSerializerOptions{WriteIndented=true}));var names=old.Select(x=>x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
 foreach(var p in rows){if(names.Contains(p.Name.Trim())){p.Status="Skipped";continue;}try{using var result=await c.PostAsJsonAsync("api/collections/smart/new",new{name=p.Name.Trim(),query=p.Query});if(!result.IsSuccessStatusCode){p.Status="HTTP "+(int)result.StatusCode;break;}names.Add(p.Name.Trim());p.Status="Created";}catch(Exception){p.Status="Uncertain; refresh";break;}finally{grid.Items.Refresh();}}
 grid.Items.Refresh();existing.ItemsSource=await Read(c);status.Text="Operation finished. Review per-row status; existing collections preserved.";}
 void Export(){CommitEdits();var d=new SaveFileDialog{Filter="JSON files|*.json",FileName="collection-plan.json"};if(d.ShowDialog()==true)File.WriteAllText(d.FileName,JsonSerializer.Serialize(proposals,new JsonSerializerOptions{WriteIndented=true}));}
 void OpenServer()=>Process.Start(new ProcessStartInfo(Address().AbsoluteUri){UseShellExecute=true});
}
public static class App {
 [STAThread] public static void Main(){var app=new Application();app.Run(new MainWindow());}
}
