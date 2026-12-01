using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        private bool specialStarted;
        private int specialBoss,shieldDirection,lastSpecialWave=-1;
        private float specialAt,specialLane;
        private float specialClosingAt=-1;
        private int specialClosingFrame;
        private Texture2D specialAtlas,marcoCommandAtlas;
        private float nextSpearAt;
        private readonly RawImage[] cannonHeads=new RawImage[4];
        private readonly Image[] cannonBeams=new Image[4],cannonCores=new Image[4];
        private readonly Vector2[] cannonOrigins=new Vector2[4],cannonAims=new Vector2[4];
        private int cannonPattern,cannonCount,cannonCycle=-1,guardWave,lastGuardOwner,lastPillarDaggers=-1;
        private readonly RawImage[] specialFx=new RawImage[7];
        private bool marcoGuard,stevenUltimate;
        public bool ShieldMode=>Phase==TurnPhase.Enemy&&(MarcoFuryActive?FuryGuardMode:specialStarted&&specialBoss==1&&marcoGuard);
        private static readonly Vector2[] ShieldDirections={Vector2.right,Vector2.up,Vector2.left,Vector2.down};
        private void BuildSpecialAttacks()
        {
            specialAtlas=Resources.Load<Texture2D>("Combat/SpecialMechanics_v1");
            marcoCommandAtlas=Resources.Load<Texture2D>("Combat/Marco_Command_v1");
            BuildUltimates();
            for(int i=0;i<4;i++)
            {
                cannonHeads[i]=Node("Distant Cannon "+i,arena.parent,Vector2.zero,new Vector2(115,95)).AddComponent<RawImage>();
                cannonHeads[i].texture=specialAtlas;cannonHeads[i].raycastTarget=false;cannonHeads[i].gameObject.SetActive(false);
                cannonBeams[i]=BattleUI.Image("Energy Beam "+i,arena,Vector2.zero,Vector2.one,Color.cyan);
                cannonCores[i]=BattleUI.Image("Energy Core",cannonBeams[i].transform,Vector2.zero,Vector2.one,Color.white);
                cannonBeams[i].gameObject.SetActive(false);
            }
            for(int i=0;i<specialFx.Length;i++)
            {
                specialFx[i]=Node("Special Effect "+i,arena,Vector2.zero,Vector2.one).AddComponent<RawImage>();
                specialFx[i].texture=specialAtlas;specialFx[i].raycastTarget=false;specialFx[i].gameObject.SetActive(false);
            }
        }
        private void StartSpecialAttack()
        {
            Clear();specialStarted=true;specialAt=clock;lastSpecialWave=-1;shieldDirection=1;nextSpearAt=1.4f;lastCannonSupport=-1;cannonCycle=-1;guardWave=0;lastPillarDaggers=-1;lastGuardOwner=0;
            specialBoss=(round-1)%3;
            specialClosingAt=-1;
            for(int i=0;i<3&&BossHealth[specialBoss]<=0;i++)specialBoss=(specialBoss+1)%3;
            marcoGuard=specialBoss==1&&round%2==0;
            stevenUltimate=specialBoss==2&&(round%2==1||EnrageLevel==2);
            ResetUltimates();
            if(ShieldMode)soul.rectTransform.anchoredPosition=arena.anchoredPosition;
            intro.SetCombatHud(Health,false,specialBoss==0?"TORMENTA DEL CAOS: sigue la abertura de las órbitas y busca el hueco entre cometas.":ShieldMode?"GUARDIA: orienta el escudo con flechas/WASD o toca un lado. Dorado: giro anunciado.":specialBoss==1?"PILARES: evita las columnas marcadas.":stevenUltimate?"RUPTURA DE MARIONETA: los núcleos se detienen antes de disparar. Evita los cortes anunciados.":"CAÑONES: sal de las líneas de carga.");
        }
        private void EndSpecialAttack()
        {
            specialStarted=false;marcoGuard=false;lastSpecialWave=-1;
            intro.ResetMovementInput();
            HideUltimateMarkers();
            HideCannons();
            foreach(var fx in specialFx)if(fx!=null){fx.gameObject.SetActive(false);fx.texture=specialAtlas;}
            if(stage!=null){stage.transform.localScale=Vector3.one;stage.transform.localPosition=Vector3.zero;}
        }
        private void ShowSpecial(int index,int frame,Vector2 position,Vector2 size,float rotation=0)
        {
            var fx=specialFx[index];fx.gameObject.SetActive(specialAtlas!=null);fx.uvRect=Grid(frame,4,4);
            fx.color=Color.white;
            fx.rectTransform.anchoredPosition=position;fx.rectTransform.sizeDelta=size;
            fx.rectTransform.localRotation=Quaternion.Euler(0,0,rotation);
        }
        private void TickSpecialAttack(float dt)
        {
            if(specialClosingAt>=0)
            {
                foreach(var fx in specialFx)fx.gameObject.SetActive(false);
                HideCannons();HideUltimateMarkers();
                float t=Mathf.Clamp01((clock-specialClosingAt)/.55f);
                stage.transform.localScale=Vector3.Lerp(stage.transform.localScale,Vector3.one,t);
                stage.transform.localPosition=Vector3.Lerp(stage.transform.localPosition,Vector3.zero,t);
                return;
            }
            float age=clock-specialAt;
            status.text=specialBoss==0?"GUARDIA CENTRAL":specialBoss==1?"PILARES DEL TRONO":"CAÑONES DE ASEDIO";

            // Scenic motion only: arena coordinates and input never rotate.
            float recovery=1-Mathf.Clamp01((age-13)/4);
            float drift=Mathf.Sin(age*1.2f)*recovery;
            stage.transform.localScale=Vector3.one*(1+.012f*Mathf.Sin(age*.7f)*Mathf.Sin(age*.7f)*recovery);
            stage.transform.localPosition=new Vector3(drift*6,0,0);
            if(specialBoss==0||stevenUltimate){TickUltimate(age,dt);return;}
            if(ShieldMode)
            {
                ReadShieldInput();
                while(guardWave<20)
                {
                    int wave=guardWave;
                    int[] order={0,1,0,2,0,1,2,0};int owner=order[(wave+round-1)%order.Length];
                    for(int i=0;i<3&&BossHealth[owner]<=0;i++)owner=(owner+1)%3;
                    float travel=(owner==2?.72f:owner==1?1.3f:.95f)*(1-EnrageLevel*.045f);
                    float arrival=2.4f+wave*(.68f-EnrageLevel*.025f);
                    if(age<arrival-travel)break;
                    guardWave++;int direction=(wave*3+round+wave/4)%4;
                    var spear=Launch(owner,0,ShieldDirections[direction]*150,Vector2.zero);
                    spear.motion=9;spear.spin=direction;spear.radius=direction;
                    spear.guardStyle=owner==1?1+wave%3:owner==0&&wave%3==0?4:0;
                    spear.angle=owner==1?(direction+(spear.guardStyle==2?2:1+(wave%2)*2))%4:direction;
                    spear.life=travel;spear.image.texture=specialAtlas;spear.image.rectTransform.sizeDelta=new Vector2(60,60);
                    spear.image.color=owner==2?new Color(1,.35f,.3f):owner==1?Gold:Color.white;
                    attackTime[owner]=clock;lastGuardOwner=owner;
                    status.text="GUARDIA / "+Name(owner).ToUpperInvariant()+" / "+(owner==1?"GIRO ANUNCIADO":owner==2?"LANZA RÁPIDA":"RÁFAGA DE DAGAS");
                }
                status.text="GUARDIA / "+Name(lastGuardOwner).ToUpperInvariant()+" / "+(lastGuardOwner==1?"GIRO ANUNCIADO":lastGuardOwner==2?"LANZA RÁPIDA":"RÁFAGA Y FINTA");
                MoveBullets(dt);
                return;
            }
            float period=specialBoss==2?3.6f:2.6f;
            int cycle=Mathf.FloorToInt(age/period);float phase=age-cycle*period;
            if(age<13&&cycle!=lastSpecialWave)
            {
                lastSpecialWave=cycle;
                specialLane=Mathf.Clamp((soul.rectTransform.anchoredPosition-arena.anchoredPosition).y,-125,125);
                if(specialBoss==1)
                {
                    int safe=(cycle+round)%6;
                    for(int lane=0;lane<6;lane++)if(!IsPillarSafe(lane,cycle))
                        Warn(HorizontalPillars(cycle)?new Vector2(0,(lane-2.5f)*52):new Vector2((lane-2.5f)*120,0),HorizontalPillars(cycle)?new Vector2(740,24):new Vector2(50,330),0,.85f,new Color(1,.55f,.15f,.25f));
                }

            }
            if(specialBoss==1)
            {
                if(age>=13){foreach(var fx in specialFx)fx.gameObject.SetActive(false);MoveBullets(dt);return;}
                int safe=(cycle+round)%6;
                for(int lane=0;lane<6;lane++)
                {
                    bool firing=phase>=.85f&&phase<2f&&!IsPillarSafe(lane,cycle);
                    specialFx[lane].gameObject.SetActive(false);
                    if(!firing)continue;
                    float x=(lane-2.5f)*120;
                    float growth=Mathf.Clamp01((phase-.85f)/.25f)*(1-Mathf.Clamp01((phase-1.7f)/.3f));
                    bool horizontal=HorizontalPillars(cycle);
                    float laneY=(lane-2.5f)*52;
                    ShowSpecial(lane,Mathf.Min(3,(int)((phase-.85f)*12)),horizontal?new Vector2(-385+385*growth,laneY):new Vector2(x,-170+170*growth),horizontal?new Vector2(34,770*growth):new Vector2(75,340*growth),horizontal?-90:0);
                    Vector2 player=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
                    bool inside=horizontal?Mathf.Abs(player.y-laneY)<12:Mathf.Abs(player.x-x)<28;
                    if(phase>=1.12f&&phase<1.7f&&inside&&clock>=invulnerableUntil)Damage();
                }
                if(phase>=.35f&&BossHealth[0]>0&&lastPillarDaggers!=cycle)
                {lastPillarDaggers=cycle;attackTime[0]=clock;for(int side=-1;side<=1;side+=2)SupportShot(0,cycle%2,new Vector2(side*420,side*100),new Vector2(-side*205,0),cycle);}
                if(phase>2.1f&&lastCannonSupport!=cycle&&BossHealth[2]>0)
                {lastCannonSupport=cycle;attackTime[2]=clock;var direction=(previousSoul-Origin(cycle)).normalized;for(int ray=-1;ray<=1;ray++)Spawn(2,0,Origin(cycle),Rotate(direction,ray*22)*210);}
                MoveBullets(dt);
            }
            else TickCannon(age,cycle,phase,dt);
        }
        private void MoveGuardSpear(Bullet b)
        {
            float t=Mathf.Clamp01(b.age/b.life);
            if(b.radius!=b.angle&&t>.18f&&b.variant==0)
            {b.variant=1;Warn(ShieldDirections[(int)b.angle]*78,new Vector2(14,14),45,.6f,Gold);}
            float turn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,.58f,t));
            float angle=Mathf.LerpAngle(b.radius*90,b.angle*90,turn)*Mathf.Deg2Rad;
            if(b.guardStyle==3)
            {
                float middle=(b.radius+3)%4*90;
                angle=(t<.42f?Mathf.LerpAngle(b.radius*90,middle,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.4f,t))):Mathf.LerpAngle(middle,b.angle*90,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.65f,t))))*Mathf.Deg2Rad;
            }
            float progress=b.guardStyle==4?(t<.4f?t:t<.53f?.4f:Mathf.Lerp(.4f,1,Mathf.InverseLerp(.53f,1,t))):t;
            b.position=new Vector2(Mathf.Cos(angle)*380,Mathf.Sin(angle)*155)*(1-progress);
            b.velocity=-new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*200;
            if(t>=.58f)b.spin=b.angle;
            if(b.radius!=b.angle&&t>.18f&&t<.58f)
                b.image.color=Color.Lerp(Gold,Color.white,(Mathf.Sin(t*40)+1)*.5f);
        }
        public static int CannonCountForPattern(int pattern)=>pattern%4==0?2:pattern%4==3?3:4;
        private void HideCannons()
        {for(int i=0;i<4;i++){if(cannonHeads[i]!=null)cannonHeads[i].gameObject.SetActive(false);if(cannonBeams[i]!=null)cannonBeams[i].gameObject.SetActive(false);}}
        private void TickCannon(float age,int cycle,float phase,float dt)
        {
            if(cycle>=4){HideCannons();MoveBullets(dt);return;}
            if(cannonCycle!=cycle)
            {
                cannonCycle=cycle;cannonPattern=(cycle+round)%4;cannonCount=CannonCountForPattern(cannonPattern);
                Vector2 targetPoint=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
                float baseAngle=(round*23+cycle*37)*Mathf.Deg2Rad;
                for(int i=0;i<cannonCount;i++)
                {
                    float angle=baseAngle+(cannonPattern==0?0:i*Mathf.PI*2/cannonCount);
                    Vector2 axis=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));Vector2 normal=new Vector2(-axis.y,axis.x);
                    float lane=cannonPattern==0?(i==0?-85:85):cannonPattern==1?(i%2==0?-75:75):0;
                    cannonOrigins[i]=-new Vector2(axis.x*560,axis.y*330)+normal*lane;
                    cannonAims[i]=targetPoint+normal*lane;
                }
            }
            status.text="CAÑONES / "+new[]{"DOBLE CORREDOR","CERCO DE CUATRO","SECUENCIA GIRATORIA","TRIPLE CRUZ"}[cannonPattern];
            for(int i=0;i<4;i++)
            {
                if(i>=cannonCount){cannonHeads[i].gameObject.SetActive(false);cannonBeams[i].gameObject.SetActive(false);continue;}
                float delay=cannonPattern==2?i*.28f:cannonPattern==3?i*.18f:0;
                float t=phase-delay;bool active=t>=0&&t<2.6f;
                cannonHeads[i].gameObject.SetActive(active);cannonBeams[i].gameObject.SetActive(active&&t<2.15f);
                if(!active)continue;
                Vector2 origin=cannonOrigins[i],d=(cannonAims[i]-origin).normalized;
                float rotation=Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;
                var head=cannonHeads[i];var beam=cannonBeams[i];var core=cannonCores[i];
                head.uvRect=Grid(4+Mathf.Min(3,(int)(t/.28f)),4,4);
                head.rectTransform.anchoredPosition=arena.anchoredPosition+origin;
                head.rectTransform.localRotation=Quaternion.Euler(0,0,rotation);
                head.color=new Color(1,1,1,t>2.15f?Mathf.Clamp01((2.6f-t)/.45f):1);
                float envelope=t<1.1f?.1f:t<1.24f?Mathf.InverseLerp(1.1f,1.24f,t):t<1.85f?1:1-Mathf.InverseLerp(1.85f,2.15f,t);
                float width=t<1.1f?3:Mathf.Max(1,24*envelope+Mathf.Sin(age*48+i)*2*envelope);
                beam.rectTransform.anchoredPosition=origin+d*700;
                beam.rectTransform.localRotation=Quaternion.Euler(0,0,rotation);beam.rectTransform.sizeDelta=new Vector2(1400,width);
                beam.color=t<1.1f?new Color(.15f,.8f,1,.18f+Mathf.Clamp01(t/1.1f)*.3f):new Color(.1f,.8f,1,envelope);
                core.rectTransform.sizeDelta=new Vector2(1400,width*.42f);core.color=new Color(1,1,1,envelope);
                if(t>=1.24f&&t<1.85f&&clock>=invulnerableUntil)
                {
                    Vector2 p=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
                    if(SegmentDistance(p,origin,origin+d*1400)<width*.5f+5)Damage();
                }
            }
            if(phase>=3.15f&&BossHealth[0]>0&&lastCannonSupport!=cycle)
            {lastCannonSupport=cycle;attackTime[0]=clock;for(int i=-2;i<=2;i++)SupportShot(0,cycle%2,new Vector2(-420,i*66),Rotate(Vector2.right,i*3)*215,cycle);}
            MoveBullets(dt);
        }
        private int lastCannonSupport=-1;
        private static int MarcoCommandFrame(float age)=>age<15?Mathf.Clamp(Mathf.FloorToInt(age*12),0,15):Mathf.Clamp(Mathf.FloorToInt(15*(1-(age-15)/1.5f)),0,15);
        private void UpdateEnemyTurnClosing()
        {
            float age=clock-specialAt;
            bool finished=specialBoss==0?age>=12.5f:ShieldMode?guardWave>=20:specialBoss==1?age>=13:stevenUltimate?age>=16.2f:age>=14.4f;
            if(!finished)return;
            // Outgoing sprites already beyond the clipped arena are no longer
            // a threat. Do not wait on their off-screen lifetime timers.
            foreach(var b in bullets)if(b.active&&(b.motion==0||b.motion==5||b.motion==7))
            {
                bool escaped=(Mathf.Abs(b.position.x)>arena.rect.width*.5f+40&&b.position.x*b.velocity.x>0)||(Mathf.Abs(b.position.y)>arena.rect.height*.5f+40&&b.position.y*b.velocity.y>0);
                if(escaped){b.active=false;b.image.gameObject.SetActive(false);}
            }
            bool marker=false;foreach(var m in ultimateMarkers)if(m!=null&&m.active){marker=true;break;}
            if(ActiveProjectiles>0||jobs.Count>0||pendingRift>=0||marker)return;
            if(specialClosingAt<0){specialClosingAt=clock;specialClosingFrame=MarcoCommandFrame(age);}
            float recovery=specialBoss==1&&marcoCommandAtlas!=null?.55f:.25f;
            if(clock-specialClosingAt>=recovery){EndSpecialAttack();BeginPlayer();}
        }
        private bool IsPillarSafe(int lane,int cycle)
        {
            int safe=(cycle+round)%6;
            return cycle%3==0?lane==safe||lane==(safe+1)%6:cycle%3==1?lane==0||lane==5:lane==safe||lane==(safe+3)%6;
        }
    }
}
