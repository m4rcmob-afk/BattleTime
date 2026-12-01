using UnityEngine;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        private Texture2D jheremyUltimateAtlas,stevenUltimateAtlas;
        private int ultimateWave=-1,pendingRift=-1;
        private float riftAt;
        private void BuildUltimates()
        {
            jheremyUltimateAtlas=Resources.Load<Texture2D>("Combat/Jheremy_Ultimate_v1");
            stevenUltimateAtlas=Resources.Load<Texture2D>("Combat/Steven_Ultimate_v1");
            BuildUltimateMarkers();
        }
        private void ResetUltimates(){ultimateWave=-1;pendingRift=-1;ResetUltimateMarkers();}
        private Bullet UltimateShot(int boss,int row,Vector2 p,Vector2 v)
        {
            // Cap new-special pressure independently of the shared 128 slots.
            if(ActiveProjectiles>=64)return null;
            var b=Launch(boss,row,p,v);b.visualFamily=boss==0?1:2;
            b.image.texture=boss==0?jheremyUltimateAtlas:stevenUltimateAtlas;
            b.image.rectTransform.sizeDelta=Vector2.one*52;b.life=3.2f;return b;
        }
        private void TickUltimate(float age,float dt)
        {
            bool chaos=specialBoss==0;
            status.text=(chaos?"JHEREMY / TORMENTA DEL CAOS":"STEVEN / RUPTURA DE MARIONETA")+(EnrageLevel>0?" / FURIA "+EnrageLevel:"");
            specialFx[6].gameObject.SetActive(false);
            TickUltimateSupport(age);
            TickUltimateMarkers();
            float period=chaos?2.4f:2.6f;
            int wave=Mathf.FloorToInt((age-1.2f)/period);
            if(wave>=0&&wave!=ultimateWave&&age<(chaos?12.5f:9f))
            {
                ultimateWave=wave;attackTime[chaos?0:2]=clock;
                if(chaos){ReleaseChaos(wave);MarkMeteorImpacts(wave);}else{ReleaseMarionette(wave);StartTrackingShot(wave);}
            }
            if(pendingRift>=0&&clock>=riftAt)
            {
                int safe=(pendingRift+round)%6;
                for(int k=0;k<6;k++)if(k!=safe&&k!=(safe+1)%6)
                {
                    bool horizontal=(pendingRift+round)%2==0;
                    Vector2 point=new Vector2((k-2.5f)*120,0);
                    var b=UltimateShot(2,2,horizontal?TurnAttackAxis(point):point,Vector2.zero);
                    if(b==null)continue;b.motion=11;b.life=.55f;b.radius=horizontal?1:0;
                    b.image.rectTransform.sizeDelta=new Vector2(62,300);
                    if(horizontal)b.image.rectTransform.sizeDelta=new Vector2(62*ArenaAspect,300/ArenaAspect);
                }
                pendingRift=-1;
            }
            if(!chaos&&age>=9)
            {
                // New special ends in the established cannon vocabulary.
                float cannonAge=age-9;int cycle=Mathf.FloorToInt(cannonAge/3.6f);
                if(cannonAge>=7.2f){HideCannons();MoveBullets(dt);return;}
                TickCannon(cannonAge,cycle,cannonAge-cycle*3.6f,dt);return;
            }
            MoveBullets(dt);
        }
        private void ReleaseChaos(int wave)
        {
            if(wave%3==0)
            {
                int count=14+EnrageLevel*2;float gap=(round*.7f+wave*.4f)%(Mathf.PI*2);
                for(int i=0;i<count;i++)
                {
                    float angle=i*Mathf.PI*2/count;
                    if(Mathf.Abs(Mathf.DeltaAngle(angle*Mathf.Rad2Deg,gap*Mathf.Rad2Deg))<35)continue;
                    Vector2 p=new Vector2(Mathf.Cos(angle)*430,Mathf.Sin(angle)*200);
                    var b=UltimateShot(0,1,p,Vector2.one);if(b==null)continue;
                    b.motion=10;b.angle=angle;b.spin=wave%2==0?.52f:-.52f;b.life=3.3f;
                }
            }
            else if(wave%3==1)
            {
                int gap=(wave+round)%8;
                for(int k=0;k<9;k++)if(k!=gap&&k!=gap+1)
                    UltimateShot(0,2,new Vector2((k-4)*84,205),new Vector2(wave%2==0?28:-28,-225)*Pressure);
            }
            else
            {
                float safe=Mathf.Sin(round+wave)*70;
                for(int side=-1;side<=1;side+=2)for(int k=0;k<5;k++)
                {float y=(k-2)*72;if(Mathf.Abs(y-safe)<65)continue;Vector2 p=new Vector2(side*425,y),v=new Vector2(-side*245,0)*Pressure;if((wave+round)%2==0){p=TurnAttackAxis(p);v=TurnAttackAxis(v);}var b=UltimateShot(0,0,p,v);if(b!=null){b.motion=7;b.spin=k;}}
            }
        }
        private void ReleaseMarionette(int wave)
        {
            if(wave%2==0)
            {
                Vector2 target=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
                for(int side=-1;side<=1;side+=2)
                {
                    Vector2 p=new Vector2(side*425,(wave%3-1)*90);
                    if((wave+round)%2==0)p=TurnAttackAxis(p);
                    var b=UltimateShot(2,0,p,(target-p).normalized*180*Pressure);if(b==null)continue;
                    b.motion=10;b.angle=Mathf.Atan2(target.y-p.y,target.x-p.x);b.life=2.8f;
                    Warn((p+target)*.5f,new Vector2(Vector2.Distance(p,target),3),b.angle*Mathf.Rad2Deg,.8f,new Color(.8f,.3f,1,.25f));
                }
            }
            else
            {
                pendingRift=wave;riftAt=clock+.85f;int safe=(wave+round)%6;
                for(int k=0;k<6;k++)if(k!=safe&&k!=(safe+1)%6)
                    Warn((wave+round)%2==0?TurnAttackAxis(new Vector2((k-2.5f)*120,0)):new Vector2((k-2.5f)*120,0),(wave+round)%2==0?TurnAttackSize(new Vector2(30,315)):new Vector2(30,315),0,.85f,new Color(.7f,.25f,1,.3f));
            }
        }
        private void MoveUltimateBullet(Bullet b,float dt)
        {
            if(b.visualFamily==1)
            {
                b.angle+=b.spin*dt;float radius=Mathf.Lerp(1,.25f,Mathf.Clamp01(b.age/b.life));
                Vector2 old=b.position;b.position=new Vector2(Mathf.Cos(b.angle)*430,Mathf.Sin(b.angle)*200)*radius;
                b.velocity=(b.position-old)/Mathf.Max(dt,.001f);
            }
            else
            {
                if(b.age<.7f)b.position+=b.velocity*dt;
                else if(b.age<1.05f)b.image.color=Color.Lerp(Color.white,new Color(1,.2f,.7f),(Mathf.Sin(b.age*35)+1)*.5f);
                else
                {
                    b.active=false;b.image.gameObject.SetActive(false);
                    Vector2 direction=new Vector2(Mathf.Cos(b.angle),Mathf.Sin(b.angle));
                    for(int k=-1;k<=1;k++)UltimateShot(2,1,b.position,Rotate(direction,k*24)*250*Pressure);
                }
            }
        }
    }
}
