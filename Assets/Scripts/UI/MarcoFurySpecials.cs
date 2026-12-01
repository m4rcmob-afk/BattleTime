using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        private enum FuryStage { Salvos, Guard, Cannons, Circle, Recovery }
        private FuryStage furyStage;
        private float furyStageAt,furyCannonAngle;
        private int furyCannonCycle=-1;
        private struct FurySpearCue {public float at,travel;public int initial,final,style;}
        private readonly List<FurySpearCue> furySpears=new List<FurySpearCue>();
        private bool FuryGuardMode=>MarcoFuryActive&&furyStage==FuryStage.Guard;
        public int FuryGuardSpearsReleased {get;private set;}
        public int FuryCannonVolleys {get;private set;}
        public int FuryCannonVariant {get;private set;}
        private void ResetFurySpecials()
        {
            furyStage=FuryStage.Salvos;furyStageAt=clock;furyCannonCycle=-1;furySpears.Clear();
            FuryGuardSpearsReleased=FuryCannonVolleys=0;HideFurySpecials();
            ResetFuryRing();
        }
        private void HideFurySpecials()
        {
            HideCannons();
            if(specialFx[0]!=null)specialFx[0].gameObject.SetActive(false);
            HideFuryRing();
        }
        private void ReadShieldInput()
        {
            if(!ShieldMode)return;
            soul.rectTransform.anchoredPosition=arena.anchoredPosition;
            var k=Keyboard.current;
            if(k!=null)
            {
                if(k.rightArrowKey.isPressed||k.dKey.isPressed)shieldDirection=0;
                else if(k.upArrowKey.isPressed||k.wKey.isPressed)shieldDirection=1;
                else if(k.leftArrowKey.isPressed||k.aKey.isPressed)shieldDirection=2;
                else if(k.downArrowKey.isPressed||k.sKey.isPressed)shieldDirection=3;
            }
            bool touch=Touchscreen.current!=null&&Touchscreen.current.primaryTouch.press.isPressed;
            if(touch||(Mouse.current!=null&&Mouse.current.leftButton.isPressed))
            {
                Vector2 screen=touch?Touchscreen.current.primaryTouch.position.ReadValue():Mouse.current.position.ReadValue();
                RectTransformUtility.ScreenPointToLocalPointInRectangle(arena,screen,null,out Vector2 p);
                if(arena.rect.Contains(p)&&p.magnitude>20)shieldDirection=Mathf.Abs(p.x)>Mathf.Abs(p.y)?(p.x>0?0:2):(p.y>0?1:3);
            }
            ShowSpecial(0,12+(int)(clock*8)%4,ShieldDirections[shieldDirection]*37,new Vector2(52,72),shieldDirection*90);
        }
        private void BeginFuryGuard()
        {
            furyStage=FuryStage.Guard;furyStageAt=clock;shieldDirection=1;
            soul.rectTransform.anchoredPosition=arena.anchoredPosition;soul.color=Color.white;
            intro.ResetMovementInput();
            intro.SetCombatHud(Health,false,"CONTRAGUARDIA CARMESÍ / Orienta el escudo / Aguja roja: rápida / Marca dorada: lado final");
            for(int i=0;i<20;i++)
            {
                int style=(i+round)%8,direction=(i*3+round+i/4)%4;
                float travel=new[]{.56f,.84f,.9f,1.02f,.76f,1.08f,.64f,.88f}[style];
                int final=style==0||style==4?direction:(direction+(style==2||style==5||style==7?2:1+i%2*2))%4;
                furySpears.Add(new FurySpearCue{at=clock+1.55f+i*.35f+i/5*.18f-travel,travel=travel,initial=direction,final=final,style=style});
            }
            Debug.Log("BATTLETIME_FURY_GUARD_BEGIN");
        }
        private void BeginFuryCannons()
        {
            EndSpecialAttack();
            furyStage=FuryStage.Cannons;furyStageAt=clock;furyCannonCycle=-1;
            FuryCannonVariant=(round-1)%3;furyCannonAngle=round*.47f;
            specialFx[0].gameObject.SetActive(false);soul.color=Color.white;
            foreach(var head in cannonHeads)head.rectTransform.SetAsFirstSibling();
            intro.SetCombatHud(Health,false,"ESPIRAL REAL / Aléjate del centro y gira por los espacios entre rayos");
            Debug.Log("BATTLETIME_FURY_SPIRAL_BEGIN variant="+FuryCannonVariant);
        }
        private void TickFurySpecials(float dt)
        {
            if(furyStage==FuryStage.Guard)
            {
                ReadShieldInput();specialFx[0].color=new Color(1,.55f,.25f);status.text="MARCO / CONTRAGUARDIA CARMESÍ / "+FuryGuardSpearsReleased+" DE 20";
                for(int i=furySpears.Count-1;i>=0;i--)if(clock>=furySpears[i].at)
                {
                    var cue=furySpears[i];furySpears.RemoveAt(i);
                    LaunchFuryGuardProjectile(cue);
                    FuryGuardSpearsReleased++;attackTime[1]=clock;
                }
                MoveBullets(dt);
                if(Phase!=TurnPhase.Enemy)return;
                if(furySpears.Count==0&&ActiveProjectiles==0)BeginFuryCannons();
            }
            else if(furyStage==FuryStage.Cannons)
            {
                TickFuryCannons(dt);if(Phase!=TurnPhase.Enemy)return;
            }
            else if(furyStage==FuryStage.Circle)TickFuryRing(dt);
            else if(furyStage==FuryStage.Recovery)
            {
                HideFurySpecials();
                if(clock-furyStageAt>=.35f)BeginPlayer();
            }
        }
        private void TickFuryCannons(float dt)
        {
            const float period=2.65f;
            float age=clock-furyStageAt;int cycle=Mathf.FloorToInt(age/period);float phase=age-cycle*period;
            if(cycle>=3){HideCannons();BeginFuryRing();return;}
            if(furyCannonCycle!=cycle){furyCannonCycle=cycle;FuryCannonVolleys++;attackTime[1]=clock;}
            int count=FuryCannonVariant==0?3:4;
            float spin=(round%2==0?1:-1)*(FuryCannonVariant==1&&cycle%2==1?-1:1);
            furyCannonAngle+=dt*(FuryCannonVariant==2?.48f:.39f)*spin;
            status.text="MARCO / "+new[]{"ESPIRAL DE TRES","ESPIRAL INVERSA","ESPIRAL ESCALONADA"}[FuryCannonVariant]+" / "+(cycle+1)+" DE 3";
            for(int i=0;i<4;i++)
            {
                if(i>=count){cannonHeads[i].gameObject.SetActive(false);cannonBeams[i].gameObject.SetActive(false);continue;}
                float t=phase-(FuryCannonVariant==2?i*.12f:0);
                bool active=t>=0&&t<2.25f;
                var head=cannonHeads[i];var beam=cannonBeams[i];var core=cannonCores[i];
                head.gameObject.SetActive(active);beam.gameObject.SetActive(active&&t<2.05f);if(!active)continue;
                float a=furyCannonAngle+i*Mathf.PI*2/count;
                Vector2 origin=new Vector2(Mathf.Cos(a)*505,Mathf.Sin(a)*255),direction=-origin.normalized;
                float rotation=Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg;
                float length=origin.magnitude+20;
                origin=AnimateFuryBlaster(head,origin,direction,t,.95f,.85f,.25f);length=origin.magnitude+20;
                float envelope=t<.95f?0:t<1.1f?Mathf.InverseLerp(.95f,1.1f,t):t<1.8f?1:1-Mathf.InverseLerp(1.8f,2.05f,t);
                float width=t<.95f?3:Mathf.Max(1,(FuryCannonVariant==1?15:19)*envelope+Mathf.Sin(clock*48+i)*1.5f*envelope);
                beam.rectTransform.anchoredPosition=origin+direction*length*.5f;
                beam.rectTransform.localRotation=Quaternion.Euler(0,0,rotation);beam.rectTransform.sizeDelta=new Vector2(length,width);
                beam.color=t<.95f?new Color(1,.7f,.25f,.2f+.3f*t/.95f):new Color(1,.19f,.08f,envelope);
                core.rectTransform.sizeDelta=new Vector2(length,width*.4f);core.color=new Color(1,.94f,.65f,envelope);
                if(t>=1.1f&&t<1.8f&&clock>=invulnerableUntil)
                {
                    Vector2 player=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
                    if(SegmentDistance(player,origin,origin+direction*length)<width*.5f+5)Damage();
                    if(Phase!=TurnPhase.Enemy)return;
                }
            }
            soul.color=clock<invulnerableUntil?new Color(1,1,1,Mathf.Sin(clock*42)>0?.3f:1):Color.white;
        }
        private void CullEscapedFuryShots()
        {
            foreach(var b in bullets)if(b.active&&(b.motion==0||b.motion==7||b.motion==14))
            {
                bool escaped=(Mathf.Abs(b.position.x)>430&&b.position.x*b.velocity.x>0)||(Mathf.Abs(b.position.y)>215&&b.position.y*b.velocity.y>0);
                if(escaped){b.active=false;b.image.gameObject.SetActive(false);}
            }
        }
    }
}
