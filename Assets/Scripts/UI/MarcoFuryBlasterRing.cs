using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        private const int FuryRingCount=20;
        private const float FuryRingInterval=.155f,FuryRingCycle=4.2f,FuryRingDuration=8.9f;
        private Texture2D furyBlasterAtlas;
        private readonly RawImage[] furyRingHeads=new RawImage[FuryRingCount];
        private readonly RoyalBeamGraphic[] furyRingBeams=new RoyalBeamGraphic[FuryRingCount];
        private readonly bool[] furyRingFired=new bool[FuryRingCount*2];
        public int FuryRingShots {get;private set;}
        public bool FuryRingActive=>MarcoFuryActive&&furyStage==FuryStage.Circle&&Phase==TurnPhase.Enemy;
        private void BuildFuryBlasterAssets()
        {
            furyGuardAtlas=Resources.Load<Texture2D>("Combat/Marco_FuryGuard_v1");
            furyBlasterAtlas=Resources.Load<Texture2D>("Combat/Marco_RoyalBlaster_v1");
            for(int i=0;i<FuryRingCount;i++)
            {
                var head=Node("Royal Ring Blaster "+i,arena.parent,Vector2.zero,new Vector2(84,70)).AddComponent<RawImage>();
                head.raycastTarget=false;head.texture=furyBlasterAtlas;head.rectTransform.SetAsFirstSibling();head.gameObject.SetActive(false);furyRingHeads[i]=head;
                var node=Node("Royal Ring Beam "+i,arena.parent,Vector2.zero,Vector2.one);
                node.transform.SetSiblingIndex(arena.GetSiblingIndex()+1);
                node.AddComponent<CanvasRenderer>();var beam=node.AddComponent<RoyalBeamGraphic>();beam.raycastTarget=false;
                beam.gameObject.SetActive(false);furyRingBeams[i]=beam;
            }
        }
        private void ResetFuryRing()
        {FuryRingShots=0;for(int i=0;i<furyRingFired.Length;i++)furyRingFired[i]=false;HideFuryRing();}
        private void HideFuryRing()
        {
            foreach(var head in furyRingHeads)if(head!=null)head.gameObject.SetActive(false);
            foreach(var beam in furyRingBeams)if(beam!=null)beam.gameObject.SetActive(false);
            for(int i=0;i<cannonHeads.Length;i++)if(cannonHeads[i]!=null)cannonHeads[i].texture=specialAtlas;
        }
        private static int FuryBlasterFrame(float t,float charge,float fire,float close)
        {
            if(t<charge*.4f)return Mathf.Clamp((int)(Mathf.Max(0,t)/(charge*.4f)*4),0,3);
            if(t<charge)return 4+Mathf.Min(3,(int)((t-charge*.4f)/(charge*.6f)*4));
            if(t<charge+fire)return 8+(int)((t-charge)*24)%4;
            return 12+Mathf.Clamp((int)((t-charge-fire)/close*4),0,3);
        }
        private Vector2 AnimateFuryBlaster(RawImage head,Vector2 origin,Vector2 direction,float t,float charge,float fire,float close)
        {
            float fireAge=t-charge;
            float recoil=fireAge<0?0:fireAge<fire?Mathf.Sin(Mathf.Clamp01(fireAge/.09f)*Mathf.PI*.5f)*16:16*(1-Mathf.Clamp01((fireAge-fire)/close));
            Vector2 point=origin-direction*recoil;
            head.texture=furyBlasterAtlas!=null?furyBlasterAtlas:specialAtlas;
            head.uvRect=furyBlasterAtlas!=null?Grid(FuryBlasterFrame(t,charge,fire,close),4,4):Grid(4+Mathf.Clamp((int)(t/.2f),0,3),4,4);
            float alpha=Mathf.Clamp01(t/.15f)*(1-Mathf.Clamp01((t-charge-fire)/close));
            head.color=new Color(1,1,1,alpha);head.rectTransform.anchoredPosition=arena.anchoredPosition+point;
            head.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            return point;
        }
        private void BeginFuryRing()
        {
            EndSpecialAttack();furyStage=FuryStage.Circle;furyStageAt=clock;
            intro.ResetMovementInput();
            intro.SetCombatHud(Health,false,"ANILLO REAL / Sigue el hueco entre descargas / Mantente fuera del centro");
            Debug.Log("BATTLETIME_FURY_RING_BEGIN heads=20 sweeps=2");
        }
        private float RingFireAt(int head,int cycle)
        {
            bool reverse=round%2==0;
            if(cycle==1&&round%3==0)reverse=!reverse;
            int rank=reverse?FuryRingCount-1-head:head;
            return .9f+cycle*FuryRingCycle+rank*FuryRingInterval;
        }
        private void TickFuryRing(float dt)
        {
            float age=clock-furyStageAt;
            if(age>=FuryRingDuration)
            {HideFuryRing();furyStage=FuryStage.Recovery;furyStageAt=clock;return;}
            status.text="MARCO / ANILLO REAL / "+FuryRingShots+" DE 40 DESCARGAS";
            for(int i=0;i<FuryRingCount;i++)
            {
                float angle=i*Mathf.PI*2/FuryRingCount+round*.17f;
                Vector2 baseOrigin=new Vector2(Mathf.Cos(angle)*480,Mathf.Sin(angle)*225);
                Vector2 direction=-baseOrigin.normalized;
                float first=RingFireAt(i,0),second=RingFireAt(i,1);
                int cycle=age>=second-.55f?1:0;float at=cycle==0?first:second;
                float t=age-at+.55f;bool active=t>=0&&t<1.07f;
                var head=furyRingHeads[i];var beam=furyRingBeams[i];head.gameObject.SetActive(true);
                Vector2 origin=baseOrigin*Mathf.Lerp(1.32f,1,Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.5f)));
                if(active)origin=AnimateFuryBlaster(head,origin,direction,t,.55f,.3f,.22f);
                else
                {
                    head.texture=furyBlasterAtlas!=null?furyBlasterAtlas:specialAtlas;
                    head.uvRect=Grid(furyBlasterAtlas!=null?0:4,4,4);
                    float fade=Mathf.Clamp01(age/.25f)*(1-Mathf.Clamp01((age-8.55f)/.35f));
                    head.color=new Color(1,1,1,.38f*fade);head.rectTransform.anchoredPosition=arena.anchoredPosition+origin;
                    head.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
                }
                for(int pass=0;pass<2;pass++)if(!furyRingFired[pass*FuryRingCount+i]&&age>=RingFireAt(i,pass))
                {furyRingFired[pass*FuryRingCount+i]=true;FuryRingShots++;effects.PlayOneShot(shotSound,.5f);}
                beam.gameObject.SetActive(active&&t<1.03f);if(!beam.gameObject.activeSelf)continue;
                float fireAge=t-.55f;
                float envelope=fireAge<0?0:Mathf.Clamp01(fireAge/.055f)*(1-Mathf.Clamp01((fireAge-.3f)/.18f));
                float width=fireAge<0?2:Mathf.Max(1,34*envelope);
                origin+=direction*head.rectTransform.sizeDelta.x*.27f;
                float length=origin.magnitude*2+60;
                beam.rectTransform.anchoredPosition=arena.anchoredPosition+origin+direction*length*.5f;
                beam.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
                beam.rectTransform.sizeDelta=new Vector2(length,width);
                beam.MotionTime=clock;beam.color=fireAge<0?new Color(1,.65f,.25f,.2f):new Color(1,1,1,envelope);beam.SetVerticesDirty();
                if(fireAge>=.055f&&fireAge<.3f&&clock>=invulnerableUntil)
                {
                    Vector2 player=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
                    if(SegmentDistance(player,origin,origin+direction*length)<width*.36f+5)Damage();
                    if(Phase!=TurnPhase.Enemy)return;
                }
            }
            soul.color=clock<invulnerableUntil?new Color(1,1,1,Mathf.Sin(clock*42)>0?.3f:1):Color.white;
        }
    }
}
