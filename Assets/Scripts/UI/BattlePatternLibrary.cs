using System.Collections.Generic;
using UnityEngine;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        public enum AttackPattern { Rain, Pinwheel, Scissors, ReturnDaggers, CrescentLanes, Orbit, SweepBars, ColorGates, AimedFan, Spiral, FragmentBolts, SwordTunnel, DaggerWeave, FallingBlades, RoyalStars, StarCorridor, ChargedVolley, Crossfire, RoyalPincer, ThroneCrush }
        private struct Cue { public float at;public int boss,serial;public AttackPattern pattern; }
        private readonly List<Cue> schedule=new List<Cue>();
        private readonly HashSet<AttackPattern> visited=new HashSet<AttackPattern>();
        public AttackPattern CurrentPattern {get;private set;}
        public int PatternVariety => visited.Count;
        private Vector2 previousSoul;
        private bool playerMoving;
        private static readonly string[] PatternNames={"DAGAS  |  LLUVIA MÓVIL","DAGAS  |  MOLINETE","DAGAS  |  PINZA CRUZADA","DAGAS  |  RETORNO","ONDAS  |  CARRILES","ONDAS  |  ÓRBITA ABIERTA","ENERGÍA  |  BARRIDO","BARRERAS  |  AZUL QUIETO / NARANJA MOVER","VIROTES  |  ABANICO","VIROTES  |  ESPIRAL","VIROTES  |  FRAGMENTACIÓN","VIROTES  |  TÚNEL"};
        public int AliveBossCount {get{int n=0;foreach(int hp in BossHealth)if(hp>0)n++;return n;}}
        public int EnrageLevel=>Mathf.Clamp(3-AliveBossCount,0,2);
        private float Pressure=>Mathf.Min(1.5f,1.06f+Mathf.Min(round-1,5)*.045f+EnrageLevel*.11f);
        private static AttackPattern BossPattern(int boss,int variant)
        {int count=boss==1?8:6;variant=(variant%count+count)%count;if(boss==1&&variant>=6)return variant==6?AttackPattern.RoyalPincer:AttackPattern.ThroneCrush;return (AttackPattern)(variant<4?boss*4+variant:12+boss*2+variant-4);}

        private void BuildSchedule()
        {
            schedule.Clear();visited.Clear();
            for(int boss=0;boss<3;boss++)
                for(int part=0;part<2;part++)
                    for(int burst=0;burst<2;burst++)
                    {
                        int offset=boss==1?1:0;
                        int variant=((round-1)+part*3+offset)%(boss==1?8:6);
                        schedule.Add(new Cue{at=.8f+part*6f+boss*.8f+burst*2f,boss=boss,serial=part*2+burst,pattern=BossPattern(boss,variant)});
                    }
            schedule.Add(new Cue{at=4.6f,boss=0,serial=4,pattern=round%2==0?AttackPattern.ReturnDaggers:AttackPattern.DaggerWeave});
            schedule.Add(new Cue{at=10.6f,boss=0,serial=5,pattern=round%2==0?AttackPattern.FallingBlades:AttackPattern.Scissors});
            if(AliveBossCount<3)
            {
                schedule.Clear();int slot=0;
                for(int boss=0;boss<3;boss++)if(BossHealth[boss]>0)
                {
                    int beats=AliveBossCount==1?7:5;
                    for(int beat=0;beat<beats;beat++)schedule.Add(new Cue{at=.8f+beat*(AliveBossCount==1?1.65f:2.4f)+slot*.9f,boss=boss,serial=beat,pattern=BossPattern(boss,round+beat)});
                    slot++;
                }
            }
            // A shared lane gap and staggered releases coordinate the finale.
            // No blue/orange movement gates are layered over aimed fire.
            schedule.Sort((a,b)=>a.at.CompareTo(b.at));
        }

        private void QueueCore(Cue cue)
        {
            int boss=cue.boss;
            if(BossHealth[boss]<=0)
            {
                return; // Defeated bosses never lend their attacks to a survivor.
            }
            CurrentPattern=cue.pattern;visited.Add(cue.pattern);attackTime[boss]=clock;
            float lead=cue.pattern==AttackPattern.SweepBars || cue.pattern==AttackPattern.ColorGates?.7f:boss==0?.48f:.58f;
            Vector2 aim=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
            if((int)cue.pattern>=12)
            {
                lead=.7f;
                Color advancedTint=new Color(1,.7f,.25f,.35f);
                if(cue.pattern==AttackPattern.DaggerWeave||cue.pattern==AttackPattern.StarCorridor||cue.pattern==AttackPattern.Crossfire||cue.pattern==AttackPattern.RoyalPincer)
                {Warn(new Vector2(-374,0),new Vector2(8,330),0,lead,advancedTint);Warn(new Vector2(374,0),new Vector2(8,330),0,lead,advancedTint);}
                else if(cue.pattern==AttackPattern.ChargedVolley)
                {Vector2 source=Origin(cue.serial+round),d=aim-source;Warn((source+aim)*.5f,new Vector2(d.magnitude,4),Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,lead,advancedTint);}
                else if(cue.pattern!=AttackPattern.ThroneCrush)Warn(new Vector2(0,158),new Vector2(740,5),0,lead,advancedTint);
            }
            if(cue.pattern==AttackPattern.ThroneCrush)
            {
                lead=.9f;
                Warn(new Vector2(-365,0),new Vector2(16,330),0,lead,new Color(1,.55f,.2f,.5f));
                Warn(new Vector2(365,0),new Vector2(16,330),0,lead,new Color(1,.55f,.2f,.5f));
                intro.SetCombatHud(Health,false,"CERCO REAL: las paredes avanzan. Busca el corredor central.");
            }
            jobs.Add(new Job{boss=boss,index=cue.serial,at=clock+lead,aim=aim,pattern=cue.pattern});
            Color tint=new Color(1,.65f,.15f,.35f);
            if(cue.pattern==AttackPattern.SweepBars)
            {
                for(int lane=0;lane<5;lane++)if(lane!=((cue.serial+round)%5))
                    Warn(new Vector2((lane-2)*146,0),new Vector2(15,340),0,lead,tint);
            }
            else if(cue.pattern==AttackPattern.ColorGates)
            {
                bool blue=cue.serial%2==0;
                Warn(new Vector2(0,158),new Vector2(770,10),0,lead,blue?Cyan:Gold);
                intro.SetCombatHud(Health,false,blue?"BARRERA AZUL: QUÉDATE QUIETO al atravesarte":"BARRERA NARANJA: MUÉVETE al atravesarte");
            }
            else if(cue.pattern==AttackPattern.Orbit)
            {
                for(int k=0;k<12;k++)if(!OrbitGap(k,cue.serial))
                    Warn(new Vector2(Mathf.Cos(k*Mathf.PI/6)*370,Mathf.Sin(k*Mathf.PI/6)*154),Vector2.one*12,45,lead,tint);
            }
            else if(cue.pattern==AttackPattern.SwordTunnel)
            {
                float gapY=Mathf.Sin((cue.serial+round)*1.2f)*65;
                Warn(new Vector2(0,gapY),new Vector2(755,88),0,lead,new Color(.15f,1,.65f,.12f));
                Warn(new Vector2(cue.serial%2==0?-374:374,0),new Vector2(8,320),0,lead,tint);
            }
            else if(cue.pattern==AttackPattern.AimedFan || cue.pattern==AttackPattern.FragmentBolts)
            {
                Vector2 origin=Origin(cue.serial);Vector2 d=(aim-origin).normalized;
                Warn((origin+aim)*.5f,new Vector2(Vector2.Distance(origin,aim),4),Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,lead,tint);
            }
            else if((int)cue.pattern<12)
            {
                bool horizontal=cue.pattern==AttackPattern.Scissors || cue.pattern==AttackPattern.SwordTunnel || cue.pattern==AttackPattern.CrescentLanes || cue.pattern==AttackPattern.ReturnDaggers;
                if(horizontal){Warn(new Vector2(-374,0),new Vector2(9,300),0,lead,tint);Warn(new Vector2(374,0),new Vector2(9,300),0,lead,tint);}
                else Warn(new Vector2(0,160),new Vector2(720,7),0,lead,tint);
            }
            Debug.Log("BATTLETIME_PATTERN "+cue.pattern+" round="+round);
        }

        private void ReleaseCore(Job job)
        {
            if(BossHealth[job.boss]<=0)return;
            effects.PlayOneShot(shotSound);int n=job.index;float speed=Pressure;
            if((int)job.pattern>=12){ReleaseAdvanced(job);return;}
            switch(job.pattern)
            {
                case AttackPattern.Rain:
                    int gap=(n*2+round)%8;
                    for(int k=0;k<9;k++)if(Mathf.Abs(k-gap)>0)Spawn(0,n%2,new Vector2((k-4)*82,205),new Vector2((n%2==0?1:-1)*24,-195)*speed);
                    break;
                case AttackPattern.Pinwheel:
                    for(int corner=0;corner<4;corner++)
                    {
                        Vector2 origin=new Vector2(corner%2==0?-410:410,corner<2?-190:190);
                        Vector2 d=(-origin).normalized;
                        for(int ray=-1;ray<=1;ray++)Spawn(0,corner%2,origin,Rotate(d,ray*20+n*7-14)*215*speed);
                    }
                    break;
                case AttackPattern.Scissors:
                    for(int k=0;k<5;k++)if(k!=(n+round)%5)
                    {
                        Spawn(0,0,new Vector2(-420,(k-2)*68),Rotate(Vector2.right,n%2==0?10:-10)*265*speed);
                        Spawn(0,1,new Vector2(420,(k-2)*68),Rotate(Vector2.left,n%2==0?-10:10)*265*speed);
                    }
                    break;
                case AttackPattern.ReturnDaggers:
                    for(int k=0;k<3;k++)
                    {
                        var left=Launch(0,k%2,new Vector2(-420,(k-1)*105),Vector2.right*490*speed);left.motion=1;left.life=3.25f;
                        var right=Launch(0,1-k%2,new Vector2(420,(k-1)*105),Vector2.left*490*speed);right.motion=1;right.life=3.25f;
                    }
                    break;
                case AttackPattern.CrescentLanes:
                    int safe=(n+round)%4;
                    for(int k=0;k<4;k++)if(k!=safe)
                    {
                        var b=Launch(1,0,new Vector2(n%2==0?-435:435,(k-1.5f)*82),new Vector2(n%2==0?245:-245,0)*speed);
                        b.motion=5;b.spin=k*.8f+n;
                    }
                    break;
                case AttackPattern.Orbit:
                    for(int k=0;k<12;k++)if(!OrbitGap(k,n))
                    {
                        float angle=k*Mathf.PI/6;
                        var b=Launch(1,0,new Vector2(Mathf.Cos(angle)*420,Mathf.Sin(angle)*185),Vector2.right);
                        b.motion=2;b.angle=angle;b.radius=1;b.spin=(n%2==0?1:-1)*.62f;b.life=3.6f;
                    }
                    break;
                case AttackPattern.SweepBars:
                    for(int k=0;k<5;k++)if(k!=(n+round)%5)Beam(new Vector2((k-2)*146,0),new Vector2(13,350),.24f,0,Vector2.zero);
                    break;
                case AttackPattern.ColorGates:
                    Beam(new Vector2(0,206),new Vector2(800,9),2.1f,n%2==0?1:2,Vector2.down*230);
                    break;
                case AttackPattern.AimedFan:
                    Vector2 source=Origin(n);Vector2 aimed=(job.aim-source).normalized;
                    for(int k=-2;k<=2;k++)Spawn(2,0,source,Rotate(aimed,k*13)*330*speed);
                    break;
                case AttackPattern.Spiral:
                    for(int k=0;k<14;k++)
                    {
                        float angle=k*360/14f+n*27+round*11;
                        // The source is above the box; this is a rotating fan,
                        // never a ring appearing directly on the player's soul.
                        Spawn(2,0,new Vector2(Mathf.Sin(n*1.3f)*190,210),Rotate(Vector2.down,angle)*235*speed);
                    }
                    break;
                case AttackPattern.FragmentBolts:
                    for(int k=0;k<2;k++)
                    {
                        Vector2 from=Origin(n+k);Vector2 d=(job.aim-from).normalized;
                        var b=Launch(2,0,from,d*225*speed);b.motion=6;b.life=1.2f;b.image.color=Gold;
                    }
                    break;
                case AttackPattern.SwordTunnel:
                    float gapY=Mathf.Sin((n+round)*1.2f)*65;
                    for(int k=0;k<8;k++)
                    {
                        float y=(k-3.5f)*46;if(Mathf.Abs(y-gapY)<54)continue;
                        Spawn(2,0,new Vector2(n%2==0?-430:430,y),new Vector2(n%2==0?345:-345,0)*speed);
                    }
                    break;
            }
        }
        private Bullet Launch(int boss,int variant,Vector2 p,Vector2 v)
        {
            foreach(var b in bullets)if(!b.active){Spawn(boss,variant,p,v);return b;}
            throw new System.InvalidOperationException("Combat projectile pool exhausted; pattern density budget exceeded.");
        }
        private void Beam(Vector2 p,Vector2 size,float life,int rule,Vector2 velocity)
        {
            if(rotatePattern)size=TurnAttackSize(size);
            var b=Launch(1,0,p,velocity);b.motion=rule==0?3:4;b.rule=rule;b.life=life;
            b.image.texture=Texture2D.whiteTexture;b.image.rectTransform.sizeDelta=size;b.image.rectTransform.localRotation=Quaternion.identity;
            b.image.color=rule==1?new Color(.1f,.75f,1):rule==2?new Color(1,.53f,.06f):new Color(.85f,.95f,1);
        }
        private void MovePatternBullet(Bullet b,float dt)
        {
            if(b.motion==15){MoveFuryGuardProjectile(b);return;}
            if(b.motion==13){MoveFuryMine(b,dt);return;}
            if(b.motion==14){if(b.age>.65f)b.velocity=Vector2.ClampMagnitude(b.velocity*Mathf.Exp(dt*.8f),480);b.position+=b.velocity*dt;return;}
            if(b.motion==12){MoveImpactMeteor(b,dt);return;}
            if(b.motion==10){MoveUltimateBullet(b,dt);return;}
            if(b.motion==9){MoveGuardSpear(b);return;}
            Vector2 old=b.position;
            if(b.motion==1)
            {
                float t=b.age;
                Vector2 normal=new Vector2(-b.velocity.normalized.y,Mathf.Abs(b.velocity.normalized.x));
                b.position=b.origin+b.velocity*(t-t*t/3.2f)+normal*(Mathf.Sin(t*Mathf.PI/3.2f)*55);
                // Keep launch speed immutable for the return trajectory.
            }
            else if(b.motion==2)
            {
                b.angle+=b.spin*dt;b.radius=Mathf.Max(.55f,1-b.age*.105f);
                b.position=new Vector2(Mathf.Cos(b.angle)*420*b.radius,Mathf.Sin(b.angle)*185*b.radius);
                b.velocity=(b.position-old)/Mathf.Max(.001f,dt);
            }
            else if(b.motion==5)
            {Vector2 normal=new Vector2(-b.velocity.normalized.y,Mathf.Abs(b.velocity.normalized.x));b.position=b.origin+b.velocity*b.age+normal*Mathf.Sin(b.age*3+b.spin)*16;}
            else if(b.motion==7)
            {Vector2 normal=new Vector2(-b.velocity.normalized.y,Mathf.Abs(b.velocity.normalized.x));b.position=b.origin+b.velocity*b.age+normal*Mathf.Sin(b.age*5+b.spin)*18;}
            else b.position+=b.velocity*dt;
            if(b.motion==6)
            {
                b.image.color=Color.Lerp(Gold,Color.white,.5f+.5f*Mathf.Sin(b.age*27));
                b.image.rectTransform.sizeDelta=Vector2.one*(62+5*Mathf.Sin(b.age*22));
            }
            if(b.motion==6 && b.age>=b.life)
            {
                b.active=false;b.image.gameObject.SetActive(false);
                float safeAngle=Mathf.Atan2(previousSoul.y-b.position.y,previousSoul.x-b.position.x)*Mathf.Rad2Deg;
                for(int k=0;k<10;k++)
                {
                    float angle=k*36;
                    if(Mathf.Abs(Mathf.DeltaAngle(angle,safeAngle))<42)continue;
                    Spawn(2,0,b.position,Rotate(Vector2.right,angle)*205*Pressure);
                }
            }
        }
        private bool BulletHit(Bullet b,Vector2 offset)
        {
            if(b.motion==11)return b.radius>0?Mathf.Abs(offset.x)<145/(350f/780f)&&Mathf.Abs(offset.y)<14*(350f/780f):Mathf.Abs(offset.x)<14&&Mathf.Abs(offset.y)<145;
            if(b.visualFamily==3&&b.variant==1)return CoreHit(1,offset*1.5f,b.velocity);
            if(b.visualFamily==3&&b.variant==0)return CoreHit(2,offset,b.velocity);
            if(b.visualFamily>0)return offset.sqrMagnitude<81;
            if(b.motion>=3 && b.motion<=4)
            {
                Vector2 half=b.image.rectTransform.sizeDelta*.5f;
                return Mathf.Abs(offset.x)<half.x+5 && Mathf.Abs(offset.y)<half.y+5;
            }
            return CoreHit(b.boss,offset,b.velocity);
        }
        public static bool RuleHurts(int rule,bool moving)=>rule==0 || (rule==1?moving:!moving);
        private static bool OrbitGap(int k,int serial)=>((k-serial*2+24)%12)<3;
        private Vector2 Origin(int serial)
        {Vector2 p=new Vector2(serial%2==0?-420:420,Mathf.Sin(serial*1.7f)*120);return (round+serial)%2==0?TurnAttackAxis(p):p;}
        public static string PatternTitle(AttackPattern p)
        {
            if((int)p>=12)return new[]{"DAGAS ENTRELAZADAS","LLUVIA DE FILOS","ESTRELLAS REALES","CORREDOR ESTELAR","SALVA CARGADA","FUEGO CRUZADO","TENAZA REAL","CERCO DEL TRONO"}[(int)p-12];
            return PatternNames[(int)p];
        }
    }
}
