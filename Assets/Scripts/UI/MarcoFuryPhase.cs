using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        public bool MarcoFuryActive => furyActivated && BossHealth[1]>0 && BossHealth[0]<=0 && BossHealth[2]<=0;
        public bool LastStrikeWasFinal {get;private set;}
        public int FuryWavesReleased {get;private set;}
        public int FuryPatternVariety => furyPatterns.Count;
        public AudioClip LastBossHitClip {get;private set;}
        private readonly HashSet<int> furyPatterns=new HashSet<int>();
        private bool furyActivated;
        private float furyAt,furyTransformUntil,furyNextAt,furyFlameAt=-100;
        private int furyWave,furyFlameSafe;
        private bool furyFlameAxis;
        private bool furyCombatAnnounced,furyCasting;
        private float furyActionAt=-100,furyActionLead;
        private Texture2D furyAtlas,furyEffectsAtlas;
        private AudioClip finalHitSound;
        private GameObject furyAtmosphere;
        private readonly Image[] furyEmbers=new Image[72];
        private readonly RawImage[] furyFlames=new RawImage[6];
        private struct FuryCue {public int pattern,serial;public bool axis;public float at;public Vector2 aim;}
        private readonly List<FuryCue> furyCues=new List<FuryCue>();
        private const int FurySalvosPerTurn=8;
        private static readonly int[] FuryOrder={0,7,2,10,4,12,6,1,8,3,11,5,9,13};
        private static readonly string[] FuryNames={"LANZAS REALES","CETROS DE RETORNO","LLAMAS DEL TRONO","CORONA EN RUINAS","JUICIO CRUZADO","DOBLE SENTENCIA","AGUJAS EN ABANICO","DOBLE HÉLICE","MINAS ESTELARES","CORONA GIRATORIA","TIJERAS DE FUEGO","MARTILLO REAL","BÓVEDA DE BRASAS","CERCO QUEBRADO"};

        private void BuildMarcoFury()
        {
            furyAtlas=Resources.Load<Texture2D>("Combat/Marco_Fury_v1");
            furyEffectsAtlas=Resources.Load<Texture2D>("Combat/Marco_FuryEffects_v1");
            BuildFuryBlasterAssets();
            finalHitSound=Resources.Load<AudioClip>("Audio/FinalHeavyHit");
            if(finalHitSound!=null&&finalHitSound.loadState==AudioDataLoadState.Unloaded)finalHitSound.LoadAudioData();
            furyAtmosphere=Node("Marco Fury Atmosphere",stage.transform,Vector2.zero,new Vector2(1920,1080));
            furyAtmosphere.transform.SetSiblingIndex(1);
            for(int i=0;i<furyEmbers.Length;i++)
            {
                furyEmbers[i]=BattleUI.Image("Royal Ember "+i,furyAtmosphere.transform,Vector2.zero,Vector2.one*(i<54?3+i%4:4),Color.clear);
                furyEmbers[i].raycastTarget=false;
            }
            for(int i=0;i<furyFlames.Length;i++)
            {
                furyFlames[i]=Node("Fury Fire Lane "+i,arena,Vector2.zero,Vector2.one).AddComponent<RawImage>();
                furyFlames[i].texture=furyEffectsAtlas;furyFlames[i].raycastTarget=false;furyFlames[i].gameObject.SetActive(false);
            }
            HideMarcoFuryVisuals();
        }
        private void ResetMarcoFury()
        {
            furyActivated=false;furyAt=furyTransformUntil=0;furyFlameAt=-100;furyWave=0;FuryWavesReleased=0;
            furyPatterns.Clear();LastBossHitClip=null;
            furyActionAt=-100;furyCombatAnnounced=false;
            ResetFurySpecials();
            furyCues.Clear();HideMarcoFuryVisuals();
        }
        private void HideMarcoFuryVisuals()
        {
            if(furyAtmosphere!=null)furyAtmosphere.SetActive(false);
            foreach(var image in furyFlames)if(image!=null)image.gameObject.SetActive(false);
            if(stage!=null)stage.FuryIntensity=0;
            HideFurySpecials();
        }
        private void PrepareMarcoFuryTurn()
        {
            furyCues.Clear();furyWave=0;furyFlameAt=-100;furyNextAt=.6f;
            furyCombatAnnounced=false;furyActionAt=-100;
            ResetFurySpecials();
            foreach(var image in furyFlames)image.gameObject.SetActive(false);
            if(BossHealth[1]<=0||BossHealth[0]>0||BossHealth[2]>0)return;
            if(!furyActivated)
            {
                furyActivated=true;furyAt=clock;furyTransformUntil=clock+2.4f;
                intro.SetCombatHud(Health,false,"Marco alza su arma / La sala arde con su determinación");
                Debug.Log("BATTLETIME_MARCO_FURY_ACTIVATED");
            }
        }
        private void RenderMarcoFury(BossIdleGraphic image)
        {
            if(furyAtlas==null)return;
            float transformAge=clock-furyAt,attackAge=clock-furyActionAt;
            int frame;
            if(clock<furyTransformUntil)frame=Mathf.Min(3,Mathf.FloorToInt(transformAge/2.4f*4));
            else if(Phase==TurnPhase.Enemy&&furyStage!=FuryStage.Salvos)frame=furyStage==FuryStage.Recovery?15:12+Mathf.Min(2,(int)(Mathf.Max(0,clock-furyStageAt)*6));
            else if(Phase==TurnPhase.Enemy&&attackAge>=0&&attackAge<furyActionLead+.4f)
                frame=(furyCasting?12:8)+(attackAge<furyActionLead*.72f?0:attackAge<furyActionLead?1:attackAge<furyActionLead+.16f?2:3);
            else frame=4+(int)(Mathf.Max(0,transformAge-2.4f)*8)%4;
            image.texture=furyAtlas;image.uvRect=Grid(frame,4,4);
            image.rectTransform.anchoredPosition=new Vector2(0,270);
            image.rectTransform.localRotation=Quaternion.identity;
            image.color=Color.white;
        }
        private void UpdateMarcoFuryVisuals()
        {
            bool visible=MarcoFuryActive && Phase!=TurnPhase.Dormant && Phase!=TurnPhase.Defeat && Phase!=TurnPhase.Victory;
            furyAtmosphere.SetActive(visible);
            if(!visible){stage.FuryIntensity=0;return;}
            float age=clock-furyAt,intensity=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/1.8f));
            stage.FuryIntensity=intensity;
            for(int i=0;i<furyEmbers.Length;i++)
            {
                bool weapon=i>=54;
                float t=Mathf.Repeat(age*(weapon?1.1f:.15f)+i*.137f,1);
                float x=weapon?Mathf.Lerp(-105,100,(i-54)/17f)+Mathf.Sin(t*5+i)*12:-920+Mathf.Repeat(i*173.1f,1840)+Mathf.Sin(age*.6f+i)*18;
                float y=weapon?85+t*270:-540+t*1080;
                furyEmbers[i].rectTransform.anchoredPosition=new Vector2(x,y);
                furyEmbers[i].rectTransform.localRotation=Quaternion.Euler(0,0,i*37+age*22);
                float alpha=intensity*Mathf.Sin(t*Mathf.PI)*(weapon?.9f:.4f);
                furyEmbers[i].color=weapon&&i%3==0?new Color(.25f,.95f,1,alpha):new Color(1,.28f+i%4*.13f,.08f,alpha);
            }
        }
        private void TickMarcoFury(float dt)
        {
            if(clock<furyTransformUntil){status.text="MARCO / FURIA DESENFRENADA";return;}
            if(furyStage!=FuryStage.Salvos){TickFurySpecials(dt);return;}
            if(!furyCombatAnnounced){furyCombatAnnounced=true;intro.SetCombatHud(Health,false,"FURIA DE MARCO / Observa los avisos y busca los corredores libres");}
            elapsed+=dt;
            if(furyWave<FurySalvosPerTurn&&elapsed>=furyNextAt)
            {
                int serial=furyWave++,pattern=FuryOrder[(serial+(round-1)*5)%FuryOrder.Length];
                float lead=pattern==11?1.05f:.85f;
                var cue=new FuryCue{pattern=pattern,serial=serial,axis=(serial+round)%2==0,at=clock+lead,aim=previousSoul};
                furyCues.Add(cue);TelegraphFury(cue,lead);
                furyNextAt+=1.35f;
            }
            for(int i=furyCues.Count-1;i>=0;i--)if(clock>=furyCues[i].at)
            {ReleaseFury(furyCues[i]);furyCues.RemoveAt(i);}
            TickFuryFlames();MoveBullets(dt);
            CullEscapedFuryShots();
            if(Phase!=TurnPhase.Enemy)return;
            soul.color=clock<invulnerableUntil?new Color(1,1,1,Mathf.Sin(clock*42)>0?.3f:1):Color.white;
            if(furyWave>=FurySalvosPerTurn&&furyCues.Count==0&&clock-furyFlameAt>=1.65f&&ActiveProjectiles==0)BeginFuryGuard();
        }
        private Vector2 FuryPoint(Vector2 p,bool axis)=>axis?TurnAttackAxis(p):p;
        private void FuryWarn(Vector2 p,Vector2 size,bool axis,float lead,Color tint)
        {Warn(FuryPoint(p,axis),axis?TurnAttackSize(size):size,0,lead,tint);}
        private void TelegraphFury(FuryCue cue,float lead)
        {
            status.text="MARCO / "+FuryNames[cue.pattern];
            furyActionAt=clock;furyActionLead=lead;furyCasting=cue.pattern==2||cue.pattern==3;
            Color tint=new Color(1,.35f,.12f,.4f);
            if(cue.pattern==2)
            {
                int safe=(cue.serial+round)%5;
                for(int lane=0;lane<6;lane++)if(lane!=safe&&lane!=safe+1)
                    FuryWarn(new Vector2((lane-2.5f)*120,0),new Vector2(42,330),cue.axis,lead,tint);
            }
            else if(cue.pattern==3)
            {for(int k=0;k<12;k++)if((k+cue.serial)%12>=4)Warn(new Vector2(Mathf.Cos(k*Mathf.PI/6)*365,Mathf.Sin(k*Mathf.PI/6)*155),Vector2.one*12,45,lead,tint);}
            else if(cue.pattern<6||cue.pattern==10||cue.pattern==13)
            {FuryWarn(new Vector2(-374,0),new Vector2(8,330),cue.axis,lead,tint);FuryWarn(new Vector2(374,0),new Vector2(8,330),cue.axis,lead,tint);}
            if(cue.pattern==4)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Vector2 from=FuryPoint(new Vector2(side*425,side*100),cue.axis),d=cue.aim-from;
                    Warn((from+cue.aim)*.5f,new Vector2(d.magnitude,4),Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,lead,tint);
                }
            }
            if(cue.pattern>=6)TelegraphExpandedFury(cue,lead,tint);
        }
        private Bullet FuryShot(int row,Vector2 p,Vector2 velocity)
        {
            if(ActiveProjectiles>=64)return null;
            var b=Launch(1,row,p,velocity);b.life=3.5f;
            if(furyEffectsAtlas!=null){b.visualFamily=3;b.image.texture=furyEffectsAtlas;b.image.rectTransform.sizeDelta=Vector2.one*52;}
            return b;
        }
        private void ReleaseFury(FuryCue cue)
        {
            FuryWavesReleased++;attackTime[1]=clock;effects.PlayOneShot(shotSound);
            furyPatterns.Add(cue.pattern);
            if(cue.pattern>=6){ReleaseExpandedFury(cue);return;}
            float gap=Mathf.Sin(cue.serial*.8f+round)*65;
            if(cue.pattern==2)
            {furyFlameAt=clock;furyFlameAxis=cue.axis;furyFlameSafe=(cue.serial+round)%5;return;}
            if(cue.pattern==3)
            {
                for(int k=0;k<12;k++)if((k+cue.serial)%12>=4)
                {float a=k*Mathf.PI/6;Vector2 p=new Vector2(Mathf.Cos(a)*425,Mathf.Sin(a)*195);FuryShot(3,p,(-p).normalized*245);}
                return;
            }
            if(cue.pattern==4)
            {
                for(int side=-1;side<=1;side+=2)
                {Vector2 p=FuryPoint(new Vector2(side*425,side*100),cue.axis),d=(cue.aim-p).normalized;for(int k=-1;k<=1;k++)FuryShot(0,p,Rotate(d,k*14)*390);}
                return;
            }
            int lanes=cue.pattern==1?4:7;
            for(int side=-1;side<=1;side+=2)for(int k=0;k<lanes;k++)
            {
                float y=(k-(lanes-1)*.5f)*(cue.pattern==1?85:48);
                if(Mathf.Abs(y-gap)<60)continue;
                Vector2 p=FuryPoint(new Vector2(side*425,y),cue.axis),v=FuryPoint(new Vector2(-side*(cue.pattern==1?465:cue.pattern==5?425:365),0),cue.axis);
                var b=FuryShot(cue.pattern==0?0:1,p,v);
                if(b!=null&&cue.pattern==1){b.motion=1;b.life=3.25f;}
            }
            if(cue.pattern==5)
            {
                // Telegraph the second axis before its delayed cross-salvo.
                var echo=new FuryCue{pattern=0,serial=cue.serial,axis=!cue.axis,aim=cue.aim,at=clock+.95f};
                furyCues.Add(echo);TelegraphFury(echo,.95f);
            }
        }
        private void TickFuryFlames()
        {
            float age=clock-furyFlameAt;
            for(int lane=0;lane<6;lane++)
            {
                var image=furyFlames[lane];bool active=age>=0&&age<1.65f&&lane!=furyFlameSafe&&lane!=furyFlameSafe+1;
                image.gameObject.SetActive(active&&furyEffectsAtlas!=null);if(!active)continue;
                float growth=Mathf.Clamp01(age/.22f)*(1-Mathf.Clamp01((age-1.35f)/.3f));
                bool horizontal=furyFlameAxis;float x=(lane-2.5f)*120,y=(lane-2.5f)*120*ArenaAspect;
                image.uvRect=Grid(8+Mathf.Min(3,(int)(age*12)),4,4);
                image.rectTransform.anchoredPosition=horizontal?new Vector2(-385+385*growth,y):new Vector2(x,-170+170*growth);
                image.rectTransform.sizeDelta=horizontal?new Vector2(34,770*growth):new Vector2(75,340*growth);
                image.rectTransform.localRotation=Quaternion.Euler(0,0,horizontal?-90:0);
                Vector2 player=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
                bool hit=horizontal?Mathf.Abs(player.y-y)<12:Mathf.Abs(player.x-x)<28;
                if(age>=.25f&&age<1.35f&&hit&&clock>=invulnerableUntil){Damage();if(Phase!=TurnPhase.Enemy)return;}
            }
        }
    }
}
