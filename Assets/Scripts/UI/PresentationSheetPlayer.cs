using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    [RequireComponent(typeof(RawImage))]
    public sealed class PresentationSheetPlayer:MonoBehaviour
    {
        private RawImage image;private AtlasFrameBlender blend;
        private void Awake(){if(image!=null&&blend!=null)return;image=GetComponent<RawImage>();image.raycastTarget=false;blend=new AtlasFrameBlender(image);}
        public void Render(Texture2D sheet,float seconds,float duration,bool loop=false)
        {
            if(image==null||blend==null)Awake();
            image.texture=sheet;if(sheet==null){image.enabled=false;return;}image.enabled=true;
            float frame=loop?Mathf.Repeat(seconds/Mathf.Max(.01f,duration),1)*32:Mathf.Clamp01(seconds/Mathf.Max(.01f,duration))*31;
            int a=Mathf.Clamp((int)frame,0,31),b=loop?(a+1)%32:Mathf.Min(31,a+1);
            blend.SetFrames(Cell(a),Cell(b),frame-a);
        }
        public static Rect Cell(int frame)=>new Rect(frame%8/8f+.0003f,1-(frame/8+1)/4f+.0003f,1/8f-.0006f,1/4f-.0006f);
        private void OnDestroy(){blend?.Dispose();}
    }
}
