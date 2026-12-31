using System.Linq;
using LuiGUI.Models;
namespace LuiGUI {
 public partial class MainWindow {
  string RoundArchive()=>EnabledLayers.Any(l=>IsRound((HudElem)l.Tag)&&((HudElem)l.Tag).Round?.BO7==true)?"RoundBO7.zip":"Shared.zip";
 }
}