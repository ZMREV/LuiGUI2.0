using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LuiGUI {
 // Paint only the viewport. TextBox keeps the original text, caret, selection and undo stack.
 public sealed class LuaInk : FrameworkElement {
  TextBox box;
  TextBlock status;
  static Brush Ink(string hex){
   var b=(SolidColorBrush)new BrushConverter().ConvertFromString("#"+hex);b.Freeze();return b;
  }
  static readonly Brush paper=Ink("303841"),plain=Ink("EEF3FF"),muted=Ink("8899AC"),active=Ink("465460"),
   red=Ink("FF676C"),purple=Ink("D9B4E8"),orange=Ink("FFB44E"),blue=Ink("70B6FF"),cyan=Ink("51D5E1"),
   green=Ink("A3DE93"),comment=Ink("94AE9F"),op=Ink("FF9177");
  static readonly Regex syntax=new Regex(
   @"(?<long>(?:--)?\[(?<eq>=*)\[[\s\S]*?(?:\]\k<eq>\]|\z))|(?<comment>--[^\r\n]*)"+
   @"|(?<str>""(?:\\[\s\S]|[^""\\\r\n])*""?|'(?:\\[\s\S]|[^'\\\r\n])*'?)"+
   @"|(?<num>0[xX][\da-fA-F]+|(?:\d+(?:\.(?!\.)\d*)?|\.\d+)(?:[eE][+-]?\d+)?)"+
   @"|(?<hot>\b(?:local|true|false|nil|and|or|not)\b)|(?<key>\b(?:if|then|else|elseif|end|do|while|function|for|in|break|return|repeat|until|goto)\b)"+
   @"|(?<builtin>\b(?:string|table|math|select|pcall|pairs|ipairs|assert|setmetatable|getmetatable|rawget|rawset|type|tostring|tonumber|unpack|require|print|error|next)\b)"+
   @"|(?<field>[A-Za-z_]\w*(?=\s*(?:\(|=(?!=))))|(?<id>[A-Za-z_]\w*)|(?<op>[-+*/%=<>~#^]+|\.\.+)",RegexOptions.Compiled);
  MatchCollection tokens;
  static Brush Shade(Match m){
   var g=m.Groups;
   if(g["long"].Success)return m.Value.StartsWith("--")?comment:green;
   if(g["comment"].Success)return comment;
   if(g["str"].Success)return green;
   if(g["num"].Success)return orange;
   if(g["hot"].Success)return red;
   if(g["key"].Success)return purple;
   if(g["builtin"].Success)return blue;
   if(g["field"].Success)return cyan;
   return g["op"].Success?op:plain;
  }
  public void Attach(TextBox editor,TextBlock label){
   box=editor;status=label;IsHitTestVisible=false;
   box.Margin=new Thickness(48,0,0,0);box.Background=paper;box.Foreground=plain;
   box.SelectionBrush=Ink("568CC5");box.SelectionOpacity=.55;
   bool pending=false;
   Action refresh=()=>{
    InvalidateVisual();
    if(pending)return;
    pending=true;
    Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(()=>{pending=false;InvalidateVisual();}));
   };
   box.TextChanged+=(s,e)=>{tokens=null;refresh();};
   box.SelectionChanged+=(s,e)=>InvalidateVisual();
   box.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((s,e)=>InvalidateVisual()),true);
   box.IsVisibleChanged+=(s,e)=>refresh();
  }
  protected override void OnRender(DrawingContext dc){
   if(box==null||box.Visibility!=Visibility.Visible||box.LineCount<1)return;
   int first=box.GetFirstVisibleLineIndex(),last=box.GetLastVisibleLineIndex();
   if(first<0||last<first)return;
   var face=new Typeface(box.FontFamily,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);
   double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
   Func<string,Brush,FormattedText> fmt=(v,b)=>new FormattedText(v,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,box.FontSize,b,dpi);
   int current=box.GetLineIndexFromCharacterIndex(box.CaretIndex);
   if(current>=0)status.Text="Line "+(current+1)+"   Column "+(1+box.CaretIndex-box.GetCharacterIndexFromLineIndex(current));
   var text=box.Text;
   if(tokens==null)tokens=syntax.Matches(text);
   int k=0;
   var scroll=box.Template.FindName("PART_ContentHost",box) as ScrollViewer;
   double bottom=ActualHeight-(scroll?.ComputedHorizontalScrollBarVisibility==Visibility.Visible?SystemParameters.HorizontalScrollBarHeight:0);
   double right=ActualWidth-(scroll?.ComputedVerticalScrollBarVisibility==Visibility.Visible?SystemParameters.VerticalScrollBarWidth:0);
   if(right<=48||bottom<=0)return;
   dc.PushClip(new RectangleGeometry(new Rect(0,0,right,bottom)));
   dc.DrawRectangle(paper,null,new Rect(0,0,48,bottom));
   dc.DrawRectangle(active,null,new Rect(46,0,1,bottom));
   for(int i=first;i<=last&&i<box.LineCount;i++){
    int start=box.GetCharacterIndexFromLineIndex(i);
    if(start<0)continue;
    var rect=box.GetRectFromCharacterIndex(start);
    if(rect.IsEmpty)continue;
    if(i==current)dc.DrawRectangle(active,null,new Rect(0,rect.Top,45,rect.Height));
    var number=fmt((i+1).ToString(),i==current?plain:muted);
    dc.DrawText(number,new Point(39-number.Width,rect.Y));
    string line=box.GetLineText(i).TrimEnd('\r','\n');
    if(line.Length==0)continue;
    var run=fmt(line,Brushes.Transparent);
    while(k<tokens.Count&&tokens[k].Index+tokens[k].Length<=start)k++;
    for(int j=k;j<tokens.Count&&tokens[j].Index<start+line.Length;j++){
     var m=tokens[j];int a=Math.Max(0,m.Index-start),b=Math.Min(line.Length,m.Index+m.Length-start);
     if(b<=a)continue;
     var brush=Shade(m);if(brush==plain)continue;
     run.SetForegroundBrush(brush,a,b-a);

    }
    dc.PushClip(new RectangleGeometry(new Rect(48,0,right-48,bottom)));
    dc.DrawText(run,new Point(48+rect.X,rect.Y));dc.Pop();
   }
   dc.Pop();
  }
 }
}