using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    public sealed class CinematicMotionFrames : MonoBehaviour
    {
        private RawImage image;
        private Material motionMaterial;
        private Texture2D motion;
        private int columns=4,rows=4;
        public void Initialize(RawImage target, string actor, string folder="Cinematic", string suffix="_Action_v1", int gridColumns=4, int gridRows=4)
        {
            columns=gridColumns;rows=gridRows;
            image=target;
            var data=Resources.Load<TextAsset>(folder+"/"+actor+suffix+"_Motion");
            var shader=Resources.Load<Shader>("UI/CinematicMotion");
            if(data==null || shader==null || !shader.isSupported)
                throw new System.InvalidOperationException("Cinematic motion resources missing: "+actor);
            motion=new Texture2D(128,128*columns*rows,TextureFormat.RGBAHalf,false,true);
            motion.name=actor+" Motion Vectors";motion.wrapMode=TextureWrapMode.Clamp;motion.filterMode=FilterMode.Bilinear;
            motion.LoadRawTextureData(data.bytes);motion.Apply(false,true);
            motionMaterial=new Material(shader){hideFlags=HideFlags.DontSave};
            motionMaterial.SetTexture("_Motion",motion);image.material=motionMaterial;
            motionMaterial.SetFloat("_Pairs",columns*rows);
            image.uvRect=new Rect(0,0,1,1);
        }
        public void Sample(float position)
        {
            position=Mathf.Clamp(position,0,columns*rows-1);
            int a=Mathf.FloorToInt(position), b=Mathf.Min(a+1,columns*rows-1);
            Rect first=Cell(a),next=Cell(b);
            motionMaterial.SetVector("_FrameA",new Vector4(first.x,first.y,first.width,first.height));
            motionMaterial.SetVector("_FrameB",new Vector4(next.x,next.y,next.width,next.height));
            motionMaterial.SetFloat("_Pair",a);
            motionMaterial.SetFloat("_FrameBlend",position-a);
            image.SetMaterialDirty();
        }
        private Rect Cell(int n)=>new Rect(n%columns/(float)columns+.0007f,1-(n/columns+1)/(float)rows+.0007f,1f/columns-.0014f,1f/rows-.0014f);
        public void Use(bool active) { if(image!=null)image.material=active?motionMaterial:null; }
        private void OnDestroy()
        {
            if(image!=null)image.material=null;
            Release(motionMaterial);Release(motion);
        }
        private static void Release(Object item)
        {if(item==null)return;if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);}
    }
}
