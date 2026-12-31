using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace LuiGUI {
 public partial class MainWindow {
  sealed class ThemeOptions {
   public string Name,Author="LuiGUI",Version="1",Description,Slug;
   public byte[] Preview,Thumbnail;
   public ThemeOptions Copy()=>(ThemeOptions)MemberwiseClone();
  }
  static byte[] ReadThemePng(string path){
   if(!string.Equals(Path.GetExtension(path),".png",StringComparison.OrdinalIgnoreCase))
    throw new InvalidDataException("Choose a PNG image.");
   var data=File.ReadAllBytes(path);
   if(data.Length<8||BitConverter.ToUInt64(data,0)!=0x0a1a0a0d474e5089UL)
    throw new InvalidDataException("The file is not a PNG image.");
   Png(data);
   return data;
  }
  StackPanel ThemeImagePicker(Window owner,string caption,string fallback,byte[] original,Action<byte[]> set){
   var panel=new StackPanel{Margin=new Thickness(5)};
   panel.Children.Add(new TextBlock{Text=caption,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,6)});
   var art=new Image{Stretch=Stretch.Uniform,IsHitTestVisible=false};
   var prompt=new TextBlock{Text="Drop PNG or click to browse",HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.LightSteelBlue,IsHitTestVisible=false};
   var grid=new Grid();grid.Children.Add(art);grid.Children.Add(prompt);
   var target=new Border{Height=124,Background=new SolidColorBrush(Color.FromRgb(17,17,24)),BorderBrush=Brushes.SlateGray,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(4),Child=grid,AllowDrop=true,Cursor=System.Windows.Input.Cursors.Hand};
   panel.Children.Add(target);
   var detail=new TextBlock{TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(0,5,0,5),Foreground=Brushes.LightSteelBlue};
   panel.Children.Add(detail);
   var actions=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
   var browse=new Button{Content="Choose PNG...",Margin=new Thickness(0,0,3,0),Padding=new Thickness(4)};
   var reset=new Button{Content="Reset",Margin=new Thickness(3,0,0,0)};
   actions.Children.Add(browse);actions.Children.Add(reset);panel.Children.Add(actions);
   Action<byte[]> show=data=>{
    var bmp=data==null?null:Png(data);
    art.Source=bmp;reset.IsEnabled=bmp!=null;
    prompt.Visibility=bmp==null?Visibility.Visible:Visibility.Collapsed;
    detail.Text=bmp==null?fallback:bmp.PixelWidth+" x "+bmp.PixelHeight+" px";
    set(data);
   };
   Action<string> load=path=>Attempt(()=>show(ReadThemePng(path)));
   Action choose=()=>{
    var dialog=new OpenFileDialog{Title=caption,Filter="PNG images|*.png"};
    if(dialog.ShowDialog(owner)==true)load(dialog.FileName);
   };
   Func<DragEventArgs,string> file=e=>{
    var paths=e.Data.GetData(DataFormats.FileDrop) as string[];
    return paths!=null&&paths.Length==1&&paths[0].EndsWith(".png",StringComparison.OrdinalIgnoreCase)?paths[0]:null;
   };
   target.DragOver+=(s,e)=>{e.Effects=file(e)==null?DragDropEffects.None:DragDropEffects.Copy;e.Handled=true;};
   target.Drop+=(s,e)=>{e.Handled=true;var path=file(e);if(path!=null)load(path);};
   target.MouseLeftButtonUp+=(s,e)=>choose();
   browse.Click+=(s,e)=>choose();reset.Click+=(s,e)=>show(null);
   show(original);return panel;
  }
  Window PackageWindow(ThemeOptions opt){
   var win=new Window{Owner=this,Title="Package HUD theme",Width=570,SizeToContent=SizeToContent.Height,
    MaxHeight=SystemParameters.WorkArea.Height-24,MinWidth=420,WindowStartupLocation=WindowStartupLocation.CenterOwner,
    Background=Background,Foreground=Brushes.White,ShowInTaskbar=false};
   var body=new StackPanel{Margin=new Thickness(16,12,16,16)};
   win.Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
   body.Children.Add(new TextBlock{Text="HUD theme",FontSize=19,FontWeight=FontWeights.SemiBold,Margin=new Thickness(5,0,5,4)});
   Func<Panel,string,string,TextBox> field=(parent,label,value)=>{
    var group=new StackPanel{Margin=new Thickness(5)};
    group.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,0,0,4)});
    var box=new TextBox{Text=value,Padding=new Thickness(6),VerticalContentAlignment=VerticalAlignment.Center};
    group.Children.Add(box);parent.Children.Add(group);return box;
   };
   var name=field(body,"HUD name",opt.Name);
   var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
   body.Children.Add(row);
   var author=field(row,"Author",opt.Author);
   var version=field(row,"Version",opt.Version);
   var desc=field(body,"Description",opt.Description);
   desc.Height=66;desc.AcceptsReturn=true;desc.TextWrapping=TextWrapping.Wrap;
   desc.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;desc.VerticalContentAlignment=VerticalAlignment.Top;
   var images=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,6,0,6)};
   images.Children.Add(ThemeImagePicker(win,"Preview image","Auto from HUD layout",opt.Preview,b=>opt.Preview=b));
   images.Children.Add(ThemeImagePicker(win,"Thumbnail","Auto from preview",opt.Thumbnail,b=>opt.Thumbnail=b));
   body.Children.Add(images);
   var footer=new DockPanel{Margin=new Thickness(5,6,5,0)};
   var cancel=new Button{Content="Cancel",IsCancel=true,Padding=new Thickness(14,7,14,7)};
   var save=new Button{Content="Export HUD",Style=(Style)FindResource("Accent"),Padding=new Thickness(14,7,14,7),Margin=new Thickness(8,0,0,0)};
   DockPanel.SetDock(save,Dock.Right);DockPanel.SetDock(cancel,Dock.Right);
   footer.Children.Add(save);footer.Children.Add(cancel);
   var status=new TextBlock{Text="UI theme  /  Requires bo3_hud",VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.LightSteelBlue,TextWrapping=TextWrapping.Wrap};
   footer.Children.Add(status);body.Children.Add(footer);
   save.Click+=(s,e)=>{
    foreach(var box in new[]{name,author,version}){
     if(!string.IsNullOrWhiteSpace(box.Text))continue;
     status.Text="Enter a name, author and version.";box.Focus();return;
    }
    opt.Name=name.Text.Trim();opt.Author=author.Text.Trim();opt.Version=version.Text.Trim();
    opt.Description=desc.Text.Trim();win.DialogResult=true;
   };
   return win;
  }
  static string LuaLabel(string s)=>"'"+s.Replace("\\","\\\\").Replace("'","\\'").Replace("\r","\\r").Replace("\n","\\n").Replace("\t","\\t").Replace("\0","")+"'";
 }
}
