using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // Small native pixel alphabet keeps the ending titles crisp on WebGL too.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PixelWordGraphic:MaskableGraphic
    {
        private string value="";
        public string text{get=>value;set{if(this.value==value)return;this.value=value;SetVerticesDirty();}}
        private static readonly Dictionary<char,string[]> Font=new Dictionary<char,string[]>{
            {'A',new[]{"01110","11011","11011","11111","11011","11011","11011"}},
            {'C',new[]{"01111","11000","11000","11000","11000","11000","01111"}},
            {'E',new[]{"11111","11000","11000","11110","11000","11000","11111"}},
            {'G',new[]{"01111","11000","11000","11011","11011","11011","01111"}},
            {'I',new[]{"11111","00100","00100","00100","00100","00100","11111"}},
            {'M',new[]{"11011","11111","11111","11011","11011","11011","11011"}},
            {'O',new[]{"01110","11011","11011","11011","11011","11011","01110"}},
            {'R',new[]{"11110","11011","11011","11110","11100","11010","11011"}},
            {'T',new[]{"11111","00100","00100","00100","00100","00100","00100"}},
            {'V',new[]{"11011","11011","11011","11011","11011","01110","00100"}},
            {' ',new[]{"00000","00000","00000","00000","00000","00000","00000"}}
        };
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(value.Length==0)return;
            Rect rect=rectTransform.rect;float units=value.Length*6-1,pixel=Mathf.Min(rect.width/units,rect.height/7);
            float left=rect.center.x-units*pixel*.5f,top=rect.center.y+7*pixel*.5f;
            for(int c=0;c<value.Length;c++)
            {
                if(!Font.TryGetValue(char.ToUpperInvariant(value[c]),out var rows))continue;
                for(int y=0;y<7;y++)for(int x=0;x<5;x++)if(rows[y][x]=='1')
                {
                    float l=left+(c*6+x)*pixel,t=top-y*pixel;int n=vh.currentVertCount;
                    vh.AddVert(new Vector3(l,t),color,Vector2.zero);vh.AddVert(new Vector3(l+pixel,t),color,Vector2.zero);
                    vh.AddVert(new Vector3(l+pixel,t-pixel),color,Vector2.zero);vh.AddVert(new Vector3(l,t-pixel),color,Vector2.zero);
                    vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
                }
            }
        }
    }
}
