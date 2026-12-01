using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // Code-drawn pixel geometry stays crisp at any canvas resolution.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AttackTimingGraphic : MaskableGraphic
    {
        public float Pulse { get; set; }
        public float Flash { get; set; }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Quad(vh,-306,-65,612,130,new Color(.75f,.62f,.27f));
            Quad(vh,-302,-61,604,122,new Color(.035f,.025f,.045f));
            for(int i=0;i<29;i++)
            {
                float x=(i-14)*20,edge=Mathf.Abs(i-14)/14f;
                float height=Mathf.Lerp(20,100,Mathf.Pow(edge,.7f));
                Color shade=Color.Lerp(new Color(.25f,.9f,.46f),new Color(.93f,.28f,.19f),edge);
                shade=Color.Lerp(shade,Color.white,Flash*.6f);
                Quad(vh,x-7,-height*.5f,14,height,shade);
                Quad(vh,x-5,-height*.5f+2,3,height-4,new Color(1,1,1,.13f));
                Quad(vh,x-1,-57,2,4,new Color(.65f,.57f,.38f));
                Quad(vh,x-1,53,2,4,new Color(.65f,.57f,.38f));
            }
            // +/-42 matches the actual perfect-hit window: 0.075 * 560.
            Color focus=new Color(.65f,1,.7f,.6f+Pulse*.3f);
            Quad(vh,-42,-46,84,2,focus);Quad(vh,-42,44,84,2,focus);
            Quad(vh,-42,-46,2,92,focus);Quad(vh,40,-46,2,92,focus);
            Quad(vh,-2,-36,4,72,new Color(1,.94f,.62f));
        }
        private static void Quad(VertexHelper vh,float x,float y,float w,float h,Color c)
        {
            int n=vh.currentVertCount;
            vh.AddVert(new Vector3(x,y),c,Vector2.zero);vh.AddVert(new Vector3(x,y+h),c,Vector2.zero);
            vh.AddVert(new Vector3(x+w,y+h),c,Vector2.zero);vh.AddVert(new Vector3(x+w,y),c,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
    }
}
