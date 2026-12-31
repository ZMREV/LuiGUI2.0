using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  static readonly string[] Classes={"pistol","smg","rifle","lmg","shotgun","sniper","rocketlauncher","wonderweapon"};
  void EditProfiles(Window owner,Dictionary<string,AmmoStyle> profiles){
   var dialog=new Window{Owner=owner,Title="Ammo by weapon class",Width=494,SizeToContent=SizeToContent.Height,Background=Background,Foreground=Brushes.White,WindowStartupLocation=WindowStartupLocation.CenterOwner};
   dialog.Resources[typeof(Button)]=FindResource(typeof(Button));
   var panel=new StackPanel{Margin=new Thickness(14)};dialog.Content=panel;
   var note=new TextBlock{Text="Check a class to override the layer. Each row sets capacity, images per row and an optional replacement PNG. The simulator accepts the class names below.",Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};
   panel.Children.Add(note);
   var save=new List<Func<bool>>();
   var changes=new Dictionary<string,AmmoStyle>();
   foreach(var key in Classes){
    AmmoStyle existing;bool enabled=profiles.TryGetValue(key,out existing);existing=existing??new AmmoStyle();
    var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,4,0,4)};
    var check=new CheckBox{Content=key,Width=133,IsChecked=enabled,Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center};
    var max=new TextBox{Width=55,Text=existing.Max.ToString(),ToolTip="Capacity",VerticalContentAlignment=VerticalAlignment.Center};
    var per=new TextBox{Width=55,Text=existing.Columns.ToString(),ToolTip="Images per row",VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(5,0,5,0)};
    byte[] bytes=existing.Art;
    var pick=new Button{Content=bytes==null?"Choose PNG":"Replace PNG",Width=112};
    var clear=new Button{Content="Default",ToolTip="Use this layer’s PNG"};
    pick.Click+=(o,e)=>Attempt(()=>{
     var d=new Microsoft.Win32.OpenFileDialog{Filter="PNG images|*.png"};
     if(d.ShowDialog(dialog)!=true)return;
     var b=File.ReadAllBytes(d.FileName);Png(b);bytes=b;check.IsChecked=true;pick.Content="Replace PNG";
    });
    clear.Click+=(o,e)=>{bytes=null;pick.Content="Choose PNG";};
    foreach(var element in new Control[]{check,max,per,pick,clear})row.Children.Add(element);
    panel.Children.Add(row);
    save.Add(()=>{
     if(check.IsChecked!=true)return true;
     int a,b;
     if(!int.TryParse(max.Text,out a)||!int.TryParse(per.Text,out b)||a<1||a>300||b<1||b>300){note.Text="Use 1–300 for "+key+" capacity and row length.";return false;}
     changes[key]=new AmmoStyle{Max=a,Columns=b,Art=bytes};return true;
    });
   }
   var ok=new Button{Content="Keep class settings",Margin=new Thickness(0,9,0,0)};
   ok.Click+=(o,e)=>{changes.Clear();foreach(var fn in save)if(!fn())return;profiles.Clear();foreach(var p in changes)profiles.Add(p.Key,p.Value);dialog.DialogResult=true;};
   panel.Children.Add(ok);dialog.ShowDialog();
  }
  static string AmmoTable(HudElem h,string id,Dictionary<string,byte[]> files){
   if(h.MeterKey!="ammo"||h.MeterMode!=1||h.AmmoStyles==null||h.AmmoStyles.Count==0)return "nil";
   var s=new StringBuilder("{");
   foreach(string key in Classes){
    AmmoStyle p;if(!h.AmmoStyles.TryGetValue(key,out p))continue;
    if(p.Max<1||p.Max>300||p.Columns<1||p.Columns>300)throw new InvalidDataException("Invalid ammo profile");
    var name=id+"_"+key;
    if(p.Art!=null){Png(p.Art);files.Add(name,p.Art);}
    s.Append(key+"={"+p.Max+","+p.Columns+","+(p.Art==null?"nil":Quote(name))+"},");
   }
   return s.Append("}").ToString();
  }
 }
}