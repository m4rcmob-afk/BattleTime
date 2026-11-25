using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // Deterministic audio-clock storyboard, also sampled by the offline exporter.
    // One atlas sample per actor: no crossfading duplicate faces or weapons.
    public sealed class ThroneCinematic : MonoBehaviour
    {
        private RectTransform world;
        private CanvasGroup group;
        private BossIdleGraphic[] actors;
        private CinematicMotionFrames[] motionFrames;
        public bool PlayerVisible => actors != null && actors[0].gameObject.activeSelf && actors[0].color.a > .01f && group.alpha > .01f;
        public bool AssetsReady { get; private set; }

        public void Initialize()
        {
            group = gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.alpha=0;
            world = Rect("Cinematic World", transform, Vector2.zero, new Vector2(1920,1080));
            var background = Image("Ruined Throne", world);
            background.texture = Resources.Load<Texture2D>("Battle/RuinedThrone_v1");
            background.rectTransform.sizeDelta = new Vector2(2400,1350);
            // The same background texture as battle. Scale the set and its actors
            // together, so camera moves cannot slide characters over the scenery.
            actors = new BossIdleGraphic[4];
            motionFrames = new CinematicMotionFrames[4];
            string[] names = { "Alessandro", "Jheremy", "Marco", "Steven" };
            AssetsReady = background.texture != null;
            for (int i = 0; i < 4; i++)
            {
                var rect = Rect(names[i] + " Action", world, Vector2.zero, Vector2.one);
                actors[i] = rect.gameObject.AddComponent<BossIdleGraphic>();
                actors[i].texture = Resources.Load<Texture2D>("Cinematic/" + names[i] + "_Action_v1");
                actors[i].Character = Mathf.Max(0, i - 1); actors[i].ManualMotion = true;
                // Action sheets already contain body movement. Adding the battle
                // breathing deformation on top makes faces and armour wobble.
                actors[i].DeformationStrength = 0;
                actors[i].raycastTarget = false;
                motionFrames[i]=rect.gameObject.AddComponent<CinematicMotionFrames>();
                motionFrames[i].Initialize(actors[i],names[i]);
                AssetsReady &= actors[i].texture != null;
            }
        }

        public void HideVisuals() { if(group!=null)group.alpha=0; }

        public void Evaluate(float t)
        {
            t = Mathf.Clamp(t, 0, 13);
            group.alpha = t < 12 ? Ease(t / .35f) : 0;
            // Background is 1.25 times battle framing. Throne seat is at y~215.
            Vector2[] rest = { new Vector2(-530,-170), new Vector2(780,235), new Vector2(0,300), new Vector2(135,285) };
            float[] sizes = { 620, 390, 215, 215 };
            float formation = Ease((t - 9.9f) / 1.8f);
            for (int i = 0; i < 4; i++)
            {
                float frame;
                if(i==0) frame=t<.7f ? Mathf.Lerp(0,2,t/.7f) : t<2.45f ? Mathf.Lerp(2,11,(t-.7f)/1.75f) : Mathf.Lerp(11,15,Ease((t-2.45f)/.65f));
                else if(t<6.7f) frame=Mathf.Lerp(0,3,Ease((t-(i==1?3.4f:i==2?4.7f:5.7f))/.66f));
                else if(t<8.65f) frame=Mathf.Lerp(3,8,Ease((t-6.7f)/1.95f));
                else if(t<10.05f) frame=Mathf.Lerp(8,12,(t-8.65f)/1.4f);
                else frame=Mathf.Lerp(12,15,Ease((t-10.05f)/.9f));
                motionFrames[i].Sample(frame);
                actors[i].SetMotionTime(t * .6f);
                Vector2 position = rest[i]; float size = sizes[i];
                if (i == 0)
                {
                    position.x -= (1 - Ease(t/.7f)) * 120;
                    // Reverse shot is at the opposite end of the hall: the
                    // protagonist must not linger as a giant foot at its edge.
                    actors[i].gameObject.SetActive(t < 3.3f);
                    actors[i].color = new Color(1,1,1,1 - Ease((t-11.1f)/.6f));
                }
                else
                {
                    position = Vector2.Lerp(position, new Vector2((i-2)*587.5f,337.5f),formation);
                    if(i == 1) position.y -= Mathf.Sin(formation * Mathf.PI) * 200;
                    size = Mathf.Lerp(size,575,formation);
                    actors[i].color = Color.white;
                }
                actors[i].rectTransform.anchoredPosition = position;
                actors[i].rectTransform.sizeDelta = new Vector2(size,size);
            }
            actors[1].transform.SetAsLastSibling();
            actors[0].transform.SetAsLastSibling();
            // Separate close-ups provide room geography before everyone steps
            // forward. The camera eases between focuses instead of teleporting.
            Vector2 focus; float zoom;
            if (t < 3.3f) { focus = new Vector2(-530,-170); zoom = Mathf.Lerp(1.45f,1.55f,Ease(t/3.3f)); }
            else if (t < 4.7f) { float p=Ease((t-3.3f)/.55f); focus=Vector2.Lerp(new Vector2(-530,-170),new Vector2(780,235),p); zoom=Mathf.Lerp(1.55f,1.7f,p); }
            else if (t < 5.7f) { float p=Ease((t-4.7f)/.5f); focus=Vector2.Lerp(new Vector2(780,235),new Vector2(0,300),p); zoom=Mathf.Lerp(1.7f,2.6f,p); }
            else if (t < 6.7f) { float p=Ease((t-5.7f)/.45f); focus=Vector2.Lerp(new Vector2(0,300),new Vector2(135,285),p); zoom=Mathf.Lerp(2.6f,2.35f,p); }
            else { float p=Ease((t-6.7f)/2.1f); focus=Vector2.Lerp(new Vector2(135,285),new Vector2(180,220),p); zoom=Mathf.Lerp(2.35f,1,p); }
            float final=Ease((t-9.9f)/1.8f);
            focus=Vector2.Lerp(focus,Vector2.zero,final); zoom=Mathf.Lerp(zoom,.8f,final);
            focus.x=Mathf.Clamp(focus.x,-1200+960/zoom,1200-960/zoom);
            focus.y=Mathf.Clamp(focus.y,-675+540/zoom,675-540/zoom);
            world.localScale=Vector3.one*zoom; world.anchoredPosition=-focus*zoom;
        }

        public static Rect Frame(int index)
        {
            index = Mathf.Clamp(index,0,15);
            const float inset=.0007f;
            return new Rect(index%4*.25f+inset,1-(index/4+1)*.25f+inset,.25f-2*inset,.25f-2*inset);
        }
        private static float Ease(float p)
        { p=Mathf.Clamp01(p); return p*p*p*(p*(p*6-15)+10); }
        private static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform)); go.transform.SetParent(parent,false);
            var r=go.GetComponent<RectTransform>(); r.anchorMin=r.anchorMax=new Vector2(.5f,.5f); r.anchoredPosition=pos;r.sizeDelta=size;return r;
        }
        private static RawImage Image(string name,Transform parent)
        { var image=Rect(name,parent,Vector2.zero,Vector2.zero).gameObject.AddComponent<RawImage>();image.raycastTarget=false;return image; }
    }
}
