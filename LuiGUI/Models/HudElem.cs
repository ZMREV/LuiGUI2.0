#region copyright
// LuiGUI - PSD to Lui made easier
// Copyright (c) 2019 Ardivee
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.
#endregion
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Shapes;

namespace LuiGUI.Models
{
    public class AmmoStyle { public int Max=30,Columns=15; public byte[] Art; }
    public class RoundPair {
        public byte[] Start, Fade;
    }
    public class RoundSettings {
        public bool StyleChosen;
        public Dictionary<int,byte[]> Digits=new Dictionary<int,byte[]>();
        public bool ModernDigits; public bool BO7; public bool Manual;
        public int Preview=1;
        public SortedDictionary<int,RoundPair> Rows=new SortedDictionary<int,RoundPair>();
    }
    public class HudElem
    {
        /// <summary>
        /// The Image we preview from the PSD Layer
        /// </summary>
        [JsonIgnore]
        public Rectangle HudPreviewImage { get; set; }
        /// <summary>
        /// The Image Retrieve from the PSD Layer
        /// </summary>
        [JsonIgnore]
        public System.Drawing.Bitmap Image { get; set; }
        // Project PNGs are immutable. Only materialize a GDI bitmap for legacy image export.
        [JsonIgnore] public byte[] SourcePng { get; set; }
        public byte[] ArtworkBytes(){
            if(SourcePng==null){
                using(var stream=new System.IO.MemoryStream()){
                    Image.Save(stream,System.Drawing.Imaging.ImageFormat.Png);
                    SourcePng=stream.ToArray();
                }
            }
            return SourcePng;
        }
        public void ExportImage(string path,System.Drawing.Imaging.ImageFormat format){
            if(Image!=null){Image.Save(path,format);return;}
            using(var stream=new System.IO.MemoryStream(SourcePng))
            using(var bitmap=new System.Drawing.Bitmap(stream))bitmap.Save(path,format);
        }
        /// <summary>
        /// The name of the Photoshop Layer
        /// </summary>
        public string PSDLayerName { get; set; }

        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool FadeOut { get; set; }
        public double HoldSeconds { get; set; } = 2;
        public double FadeSeconds { get; set; } = 0.5;
        public bool UseTint { get; set; }
        public int Tint { get; set; } = 0xffffff;
        public bool? Placeholder { get; set; }
        public bool EditorOnly { get; set; }
        // Preview states for the Royale quick menu. Never bind a game menu to a static mockup.
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string BackpackState { get; set; }
        public string InventoryPart { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string EditorGroup { get; set; }
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public int PreviewBot { get; set; }
        public bool LiveSquad { get; set; }
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public bool EditorHidden { get; set; }
        public bool SeparateFieldMessage { get; set; }
        public string ElementRole { get; set; }
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public int PortraitSample { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public System.Collections.Generic.Dictionary<string,byte[]> Variants;
        public int SlotPreview;
        public int PerkLimit=14, PerkGap=4, PerkAlign=1;
        public bool PerkVertical, PerkReverse;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool? TextBold { get; set; }
        public bool TextItalic, TextUnderline, TextStrike;
        public int TextAlign, TypefaceId; public bool DamageFlash; public int RoundTransition=220; public bool RarityPulse;
        public RoundSettings Round {get;set;}
        [JsonIgnore] public System.Windows.Media.Brush OriginalBrush {get;set;}
        /// <summary>
        /// The name of the Image Element in Lui
        /// </summary>
        public string ElemName { get; set; }
        /// <summary>
        /// The name of the Image used in the Element
        /// </summary>
        public string ImageName { get; set; }
        /// <summary>
        /// The Left Anchor
        /// </summary>
        public bool LeftAnchor { get; set; }
        /// <summary>
        /// The Right Anchor
        /// </summary>
        public bool RightAnchor { get; set; }
        /// <summary>
        /// The Top Anchor
        /// </summary>
        public bool TopAnchor { get; set; }
        /// <summary>
        /// The Bottom Anchor
        /// </summary>
        public bool BottomAnchor { get; set; }
        /// <summary>
        /// The Opacity of the Image
        /// </summary>
        public Dictionary<string,AmmoStyle> AmmoStyles { get; set; }
        public string MeterKey { get; set; }
        public int MeterMode { get; set; }
        public int Capacity { get; set; } = 30;
        public int PerRow { get; set; } = 30;
        public int Spacing { get; set; } = 1;
        public bool ReverseMeter { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? SweepPercent { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? PreviewFill { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool? ShowCoverArc { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? SweepStart { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? FillStyle { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? DotCount { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? GradientEnd { get; set; }
        public bool Hidden { get; set; }
        public double Rotation { get; set; }
        public double Alpha { get; set; }
        /// <summary>
        /// If it's Text
        /// </summary>
        public bool IsText { get; set; }
        /// <summary>
        /// The Text to display
        /// </summary>
        public string Text { get; set; }
        /// <summary>
        /// The FontName used for the Text
        /// </summary>
        public string FontName { get; set; }
        /// <summary>
        /// The FontFile used for the Text
        /// </summary>
        public string FontFile { get; set; }

    }
}
