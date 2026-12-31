using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace LuiGUI {
 public partial class MainWindow {
  // Only the offline window handles physical keys. The game uses GobbleGumLayer.
  static void GumPreview(Window win, Grid scene, Panel tools, ComboBox slots, CheckBox edit, string[] masks, Func<bool> inventoryOpen){
   var toggle=new Button{Content="Y  Open",Height=28,Margin=new Thickness(0,0,8,0)};
   tools.Children.Add(toggle);
   var rows=new StackPanel();
   var panel=new Border{Child=rows,Width=330,HorizontalAlignment=HorizontalAlignment.Right,
    VerticalAlignment=VerticalAlignment.Center,Background=new SolidColorBrush(Color.FromArgb(230,12,18,28)),
    Padding=new Thickness(12),Margin=new Thickness(12),Visibility=Visibility.Collapsed};
   Panel.SetZIndex(panel,1000);
   scene.Children.Add(panel);
   var names=new[]{"Anywhere But Here!","Stock Option","Kill Joy"};
   var descriptions=new[]{"Teleport to a safe location","Fire from reserve ammo","Spawn an Insta-Kill power-up"};
   var cards=new Border[3];
   var icons=new Image[3];
   var labels=new TextBlock[3];
   for(int i=0;i<3;i++){
    var line=new DockPanel();
    icons[i]=new Image{Source=Png(ResourceBytes("sample_gum_"+(i+1)+".png")),Width=36,Height=36,Margin=new Thickness(0,0,10,0)};
    labels[i]=new TextBlock{Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,FontSize=13,TextWrapping=TextWrapping.Wrap};
    line.Children.Add(icons[i]);line.Children.Add(labels[i]);
    cards[i]=new Border{Padding=new Thickness(8),Child=line};
    rows.Children.Add(cards[i]);
   }
   var message=new TextBlock{Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,8,4,6)};
   var progress=new ProgressBar{Height=4,Maximum=1,Foreground=Brushes.DeepSkyBlue};
   rows.Children.Add(message);rows.Children.Add(progress);
   int selected=0;
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(25)};
   var hold=new System.Diagnostics.Stopwatch();
   Func<int> mask=()=>slots.SelectedIndex<0?0:int.Parse(masks[slots.SelectedIndex]);
   Action cancel=()=>{timer.Stop();hold.Reset();progress.Value=0;};
   Action close=()=>{cancel();panel.Visibility=Visibility.Collapsed;toggle.Content="Y  Open";};
   Action paint=()=>{
    for(int i=0;i<3;i++){
     bool filled=(mask()&(1<<i))!=0;
     cards[i].Background=i==selected?new SolidColorBrush(Color.FromRgb(43,77,104)):Brushes.Transparent;
     icons[i].Visibility=filled?Visibility.Visible:Visibility.Hidden;
     labels[i].Text=filled?"["+ (6-i)+"]  Use   "+names[i]+"\n"+descriptions[i]:"Slot "+(i+1)+"   Empty";
    }
    message.Text=mask()==0?"Choose a filled preset under GobbleGums.  Y  Close":"Scroll to select    Hold 7 to convert    Y  Close";
   };
   Action open=()=>{
    if(panel.IsVisible){close();return;}
    if(edit.IsChecked==true||inventoryOpen())return;
    selected=0;
    while(selected<2&&(mask()&(1<<selected))==0&&mask()!=0)selected++;
    paint();panel.Visibility=Visibility.Visible;toggle.Content="Y  Close";Keyboard.Focus(win);
   };
   Action<int,bool> consume=(i,convert)=>{
    cancel();
    if((mask()&(1<<i))==0)return;
    slots.SelectedIndex=Array.IndexOf(masks,(mask()&~(1<<i)).ToString());
    close();toggle.Content=(convert?"Converted ":"Used ")+names[i]+"  (Y)";
   };
   Action<int> move=delta=>{cancel();selected=(selected+delta+3)%3;paint();};
   timer.Tick+=(o,e)=>{
    progress.Value=Math.Min(1,hold.Elapsed.TotalSeconds);
    if(progress.Value>=1)consume(selected,true);
   };
   toggle.Click+=(o,e)=>open();
   slots.SelectionChanged+=(o,e)=>close();
   edit.Click+=(o,e)=>close();
   win.Deactivated+=(o,e)=>close();
   win.Closed+=(o,e)=>close();
   win.PreviewMouseWheel+=(o,e)=>{if(panel.IsVisible){move(e.Delta>0?-1:1);e.Handled=true;}};
   win.PreviewKeyUp+=(o,e)=>{if(e.Key==Key.D7)cancel();};
   win.PreviewKeyDown+=(o,e)=>{
    var combo=Keyboard.FocusedElement as ComboBox;
    if(Keyboard.FocusedElement is TextBox||combo?.IsDropDownOpen==true||Keyboard.Modifiers!=ModifierKeys.None||edit.IsChecked==true||inventoryOpen())return;
    if(e.Key==Key.Y){if(!e.IsRepeat)open();e.Handled=true;return;}
    if(!panel.IsVisible)return;
    e.Handled=true;
    if(e.IsRepeat)return;
    if(e.Key==Key.Escape)close();
    else if(e.Key==Key.Up||e.Key==Key.Down)move(e.Key==Key.Up?-1:1);
    else if(e.Key==Key.D7&&(mask()&(1<<selected))!=0){hold.Restart();timer.Start();}
    else if(e.Key==Key.D6||e.Key==Key.D5||e.Key==Key.D4)consume((int)Key.D6-(int)e.Key,false);
    else if(e.Key==Key.Enter)consume(selected,false);
    else {close();e.Handled=false;}
   };
  }
 }
}
