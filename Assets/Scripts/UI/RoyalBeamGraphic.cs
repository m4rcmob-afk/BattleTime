using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RoyalBeamGraphic:MaskableGraphic
    {
        public float MotionTime {get;set;}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();Rect r=rectTransform.rect;
            for(int band=0;band<3;band++)
            {
                float scale=band==0?1:band==1?.72f:.43f;
                Color shade=band==0?new Color(1,.2f,.05f,.45f):band==1?new Color(1,.77f,.4f,.9f):Color.white;
                shade*=color;
                for(int i=0;i<=20;i++)
                {
                    float u=i/20f;
                    float flare=Mathf.Lerp(.28f,1,Mathf.SmoothStep(0,1,Mathf.Clamp01(u/.12f)));
                    float ripple=1+.045f*Mathf.Sin(u*47-MotionTime*55);
                    float half=r.height*.5f*scale*flare*ripple;
                    vh.AddVert(new Vector3(r.xMin+r.width*u,r.center.y-half),shade,Vector2.zero);
                    vh.AddVert(new Vector3(r.xMin+r.width*u,r.center.y+half),shade,Vector2.zero);
                }
                int offset=band*42;
                for(int i=0;i<20;i++)
                {int a=offset+i*2;vh.AddTriangle(a,a+1,a+2);vh.AddTriangle(a+2,a+1,a+3);}
            }
        }
    }
}
