using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LuiGUI {
 public partial class MainWindow {
  ObjectWindow objects;
  void ShowPanelStates(object sender,RoutedEventArgs e){
   foreach(var item in ((MenuItem)sender).Items.OfType<MenuItem>()){
    if(item!=ObjectsMenu&&item.Tag==null)continue;
    bool open=item==ObjectsMenu?objects?.IsVisible==true:
     (FindName((string)item.Tag) as UIElement)?.Visibility==Visibility.Visible;
    item.Icon=new System.Windows.Shapes.Ellipse{Width=8,Height=8,StrokeThickness=1,
     Stroke=open?Brushes.Aquamarine:Brushes.LightSlateGray,Fill=open?Brushes.Aquamarine:Brushes.Transparent};
    item.ToolTip=open?"Open":"Closed";
   }
  }
  void ToggleObjects(object s,RoutedEventArgs e){
   if(objects!=null){objects.Close();return;}
   objects=new ObjectWindow(file=>Attempt(()=>Import(file,new Point(640,360)))){Owner=this};
   objects.Closed+=(sender,args)=>{objects=null;};
   objects.Show();
  }
 }
 class ObjectWindow:Window {
  readonly string library=Path.Combine(Path.GetDirectoryName(typeof(ObjectWindow).Assembly.Location),"Objects");
  string folder;
  readonly TextBox search=new TextBox{MinWidth=126,Margin=new Thickness(4),VerticalContentAlignment=VerticalAlignment.Center};
  readonly ComboBox category=new ComboBox{Width=180,Margin=new Thickness(4),VerticalContentAlignment=VerticalAlignment.Center};
  readonly WrapPanel tiles=new WrapPanel();
  readonly ScrollViewer view=new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  readonly TextBlock status=new TextBlock{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,0,0)};
  readonly TextBlock path=new TextBlock{TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(6),Foreground=Brushes.LightSteelBlue};
  readonly SolidColorBrush tileColor=new SolidColorBrush(Color.FromRgb(54,55,68));
  readonly Action<string> insert;
  readonly Button prev,next;
  string[] files=new string[0];
  int page,scan,revision;
  const int Count=48;
  static Button Cmd(Panel row,string text,Action fn){
   var b=new Button{Content=text,Padding=new Thickness(9,5,9,5),Margin=new Thickness(3)};
   b.Click+=(s,e)=>fn();row.Children.Add(b);return b;
  }
  public ObjectWindow(Action<string> add){
   insert=add;Title="Objects  •  LuiGUI";Width=524;Height=660;MinWidth=400;MinHeight=340;
   WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
   Background=new SolidColorBrush(Color.FromRgb(29,29,38));Foreground=Brushes.White;
   var root=new DockPanel{Margin=new Thickness(8)};Content=root;
   var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
   var bar=new WrapPanel();top.Children.Add(bar);
   Cmd(bar,"Library",()=>OpenFolder(library));
   Cmd(bar,"Open folder…",()=>{
    using(var dlg=new System.Windows.Forms.FolderBrowserDialog{Description="Choose a PNG folder. Subfolders are included.",ShowNewFolderButton=false}){
     if(dlg.ShowDialog()==System.Windows.Forms.DialogResult.OK)OpenFolder(dlg.SelectedPath);
    }
   });
   Cmd(bar,"Refresh",()=>OpenFolder(folder));
   var light=new CheckBox{Content="Light tiles",Foreground=Brushes.White,Margin=new Thickness(8,0,0,0),VerticalAlignment=VerticalAlignment.Center};
   light.Click+=(s,e)=>tileColor.Color=light.IsChecked==true?Colors.WhiteSmoke:Color.FromRgb(54,55,68);
   bar.Children.Add(light);top.Children.Add(path);
   var filter=new DockPanel();top.Children.Add(filter);filter.Children.Add(category);
   filter.Children.Add(new TextBlock{Text="Search",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5)});
   filter.Children.Add(search);search.TextChanged+=(s,e)=>ShowPage(0);category.SelectionChanged+=(s,e)=>ShowPage(0);
   var bottom=new WrapPanel();DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);
   prev=Cmd(bottom,"Previous",()=>ShowPage(page-1));next=Cmd(bottom,"Next",()=>ShowPage(page+1));bottom.Children.Add(status);
   top.Children.Add(new TextBlock{Text="Drag to the canvas or double-click to add a layer.",Margin=new Thickness(6)});
   view.Content=tiles;root.Children.Add(view);
   Loaded+=(s,e)=>OpenFolder(library);Closed+=(s,e)=>{scan++;revision++;};
  }
  internal static bool Portrait(string stem){
   return !stem.Equals("ui_icon_operators_select_bodyswap",StringComparison.OrdinalIgnoreCase)
    && (System.Text.RegularExpressions.Regex.IsMatch(stem,@"^ui_icon_(operator|operators|operatorskin)_select_.+$",System.Text.RegularExpressions.RegexOptions.IgnoreCase)
     || System.Text.RegularExpressions.Regex.IsMatch(stem,@"^mwz_widget_operator_portrait_[0-9]+$",System.Text.RegularExpressions.RegexOptions.IgnoreCase));
  }
  static string Short(string file){
   var stem=Path.GetFileNameWithoutExtension(file);
   if(Portrait(stem))return System.Text.RegularExpressions.Regex.Replace(stem,@"^(ui_icon_(operator|operators|operatorskin)_select_|mwz_widget_operator_)", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Replace('_',' ');
   return System.Text.RegularExpressions.Regex.Replace(Path.GetFileNameWithoutExtension(file),@"^(?:(?:iw9|mwz|widget|sat|saw|jup|ui|icons?|hud|perks|zm|gobblegums?|powerup|ob|leagueplay|rank|scorestreak|fieldupgrade|equipment|rarity)_)+","").Replace('_',' ');
  }
  string Group(string file)=>Path.GetDirectoryName(file).Length<=folder.TrimEnd('\\').Length?"(Root)":Path.GetDirectoryName(file).Substring(folder.TrimEnd('\\').Length+1);
  async void OpenFolder(string dir){
   int id=++scan;revision++;folder=dir;path.Text=dir;path.ToolTip=dir;
   files=new string[0];category.Items.Clear();search.Clear();tiles.Children.Clear();prev.IsEnabled=next.IsEnabled=false;
   status.Text="Scanning…";
   int skipped=0;
   var found=await Task.Run(()=>{
    var paths=new List<string>();var dirs=new Stack<string>();dirs.Push(dir);
    while(dirs.Count>0&&id==scan){
     var current=dirs.Pop();
     try{
      foreach(var f in new DirectoryInfo(current).EnumerateFileSystemInfos()){
       if(id!=scan)break;
       if((f.Attributes&FileAttributes.Directory)!=0){
        if((f.Attributes&FileAttributes.ReparsePoint)==0)dirs.Push(f.FullName);
       }else if(f.Extension.Equals(".png",StringComparison.OrdinalIgnoreCase))paths.Add(f.FullName);
      }
     }catch(Exception ex) when(ex is IOException||ex is UnauthorizedAccessException||ex is System.Security.SecurityException){skipped++;}
    }
    return paths.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray();
   });
   if(id!=scan)return;
   files=found;
   if(skipped>0)path.Text=skipped+" inaccessible  •  "+dir;
   category.Items.Add("All folders");
   foreach(string g in files.Select(Group).Distinct(StringComparer.OrdinalIgnoreCase))category.Items.Add(g);
   category.SelectedIndex=0;
  }
  static BitmapImage Thumb(string file){
   try{
    using(var stream=File.OpenRead(file)){
     var png=new BitmapImage();png.BeginInit();png.CacheOption=BitmapCacheOption.OnLoad;
     png.DecodePixelWidth=112;png.StreamSource=stream;png.EndInit();png.Freeze();return png;
    }
   }catch(Exception){return null;}
  }
  async void ShowPage(int number){
   int id=++revision;tiles.Children.Clear();view.ScrollToTop();
   string group=category.SelectedIndex>0?(string)category.SelectedItem:null;
   var terms=search.Text.Replace('_',' ').Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
   var result=files.Where(f=>(group==null||Group(f)==group)&&terms.All(term=>f.Substring(folder.Length).Replace('_',' ').IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
   int last=Math.Max(0,(result.Length-1)/Count);page=Math.Max(0,Math.Min(last,number));
   prev.IsEnabled=page>0;next.IsEnabled=page<last;
   status.Text=result.Length==0?"No PNGs found":result.Length+" PNGs    •    "+(page+1)+" / "+(last+1);
   foreach(string file in result.Skip(page*Count).Take(Count)){
    var png=await Task.Run(()=>Thumb(file));if(id!=revision)return;
    var stack=new StackPanel{Width=106,Margin=new Thickness(5),ToolTip=Portrait(Path.GetFileNameWithoutExtension(file))?"Operator Portrait  •  Preview PNG, live operator in game"+Environment.NewLine+file:file,Cursor=Cursors.Hand,Tag=file,Background=Brushes.Transparent};
    var box=new Border{Height=78,Padding=new Thickness(5),Background=tileColor,CornerRadius=new CornerRadius(4)};
    if(png!=null)box.Child=new Image{Source=png,Stretch=Stretch.Uniform};
    else box.Child=new TextBlock{Text="Invalid PNG",Foreground=Brushes.IndianRed};
    stack.Children.Add(box);
    stack.Children.Add(new TextBlock{Text=Short(file),Height=36,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,TextTrimming=TextTrimming.CharacterEllipsis,Foreground=Brushes.White,Margin=new Thickness(1,4,1,0)});
    tiles.Children.Add(stack);
    if(png==null)continue;
    Point? start=null;
    stack.MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2){start=null;insert(file);}else start=e.GetPosition(stack);};
    stack.MouseLeftButtonUp+=(s,e)=>start=null;
    stack.MouseMove+=(s,e)=>{
     if(e.LeftButton!=MouseButtonState.Pressed){start=null;return;}
     if(!start.HasValue||(e.GetPosition(stack)-start.Value).Length<5)return;
     start=null;DragDrop.DoDragDrop(stack,new DataObject(DataFormats.FileDrop,new[]{file}),DragDropEffects.Copy);
    };
   }
  }
 }
}