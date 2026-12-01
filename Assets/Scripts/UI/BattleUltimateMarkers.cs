using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        private sealed class UltimateMarker
        {public RawImage image;public Vector2 point,source;public float started;public bool active,launched;}
        private readonly UltimateMarker[] ultimateMarkers=new UltimateMarker[4];
        private readonly float[] nextUltimateSupport=new float[3];
        private int markedImpacts,trackingShots,supportShots;
        private void BuildUltimateMarkers()
        {
            for(int i=0;i<ultimateMarkers.Length;i++)
            {
                var image=Node(i==3?"Tracking Reticle":"Meteor Impact Mark "+i,arena,Vector2.zero,Vector2.one*78).AddComponent<RawImage>();
                image.raycastTarget=false;image.gameObject.SetActive(false);ultimateMarkers[i]=new UltimateMarker{image=image};
            }
        }
        private void HideUltimateMarkers()
        {foreach(var m in ultimateMarkers)if(m!=null){m.active=false;m.image.gameObject.SetActive(false);}}
        private void ResetUltimateMarkers()
        {
            HideUltimateMarkers();markedImpacts=0;trackingShots=0;supportShots=0;
            for(int boss=0;boss<3;boss++)nextUltimateSupport[boss]=2.0f+boss*.65f;
        }
        private void MarkMeteorImpacts(int wave)
        {
            Vector2 player=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
            int count=1+EnrageLevel;
            for(int i=0;i<count;i++)
            {
                var m=ultimateMarkers[i];
                m.point=new Vector2(Mathf.Clamp(player.x+(i-(count-1)*.5f)*130,-300,300),Mathf.Clamp(player.y+(wave%2==0?30:-30),-100,75));
                m.started=clock+i*.18f;m.active=true;m.launched=false;m.image.texture=jheremyUltimateAtlas;
            }
        }
        private void StartTrackingShot(int wave)
        {
            var m=ultimateMarkers[3];m.started=clock;m.active=true;m.launched=false;m.image.texture=stevenUltimateAtlas;
            m.source=new Vector2(wave%2==0?-425:425,Mathf.Sin(wave+round)*115);
            if((wave+round)%2==0)m.source=TurnAttackAxis(m.source);
        }
        private void TickUltimateMarkers()
        {
            for(int i=0;i<ultimateMarkers.Length;i++)
            {
                var m=ultimateMarkers[i];if(!m.active)continue;
                float age=clock-m.started;
                if(age<0){m.image.gameObject.SetActive(false);continue;}
                m.image.gameObject.SetActive(true);
                m.image.uvRect=Grid(12+(int)(age*10)%4,4,4);
                if(i==3&&age<.8f)m.point=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
                m.image.rectTransform.anchoredPosition=m.point;
                m.image.rectTransform.sizeDelta=Vector2.one*(74+4*Mathf.Sin(age*12));
                m.image.color=i==3?(age<.8f?new Color(.4f,1,1,.7f):Gold):new Color(1,.65f,.25f,.75f);
                float fireAt=i==3?1.15f:.8f;
                if(i==3&&age>=.8f&&!m.launched)
                {
                    Vector2 d=m.point-m.source;
                    Warn((m.point+m.source)*.5f,new Vector2(d.magnitude,3),Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,.06f,new Color(.3f,1,1,.3f));
                }
                if(!m.launched&&age>=fireAt)
                {
                    m.launched=true;
                    if(i==3)
                    {
                        UltimateShot(2,1,m.source,(m.point-m.source).normalized*Mathf.Min(650,480*Pressure));
                        trackingShots++;attackTime[2]=clock;
                    }
                    else
                    {
                        Vector2 from=new Vector2(m.point.x,205);
                        var meteor=UltimateShot(0,2,from,(m.point-from)/.55f);
                        if(meteor!=null){meteor.motion=12;meteor.origin=m.point;meteor.life=.55f;}
                        if(clock-attackTime[0]>.9f)attackTime[0]=clock;
                    }
                }
                // Keep the impact mark visible until the falling sprite lands.
                if(age>1.5f){m.active=false;m.image.gameObject.SetActive(false);}
            }
        }
        private void MoveImpactMeteor(Bullet b,float dt)
        {
            b.position+=b.velocity*dt;
            if(b.age<b.life)return;
            Vector2 point=b.origin;b.active=false;b.image.gameObject.SetActive(false);markedImpacts++;
            Vector2 player=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
            float escape=Mathf.Atan2(player.y-point.y,player.x-point.x)*Mathf.Rad2Deg;
            int count=8+EnrageLevel*2;
            for(int k=0;k<count;k++)
            {
                float angle=k*360f/count;
                if(Mathf.Abs(Mathf.DeltaAngle(angle,escape))<35)continue;
                Vector2 d=Rotate(Vector2.right,angle);
                var star=UltimateShot(0,1,point+d*15,d*180*Pressure);if(star!=null)star.life=2.4f;
            }
            effects.PlayOneShot(shotSound,.65f);
        }
        private void TickUltimateSupport(float age)
        {
            if(age<12.5f)
                for(int boss=0;boss<3;boss++)if(boss!=specialBoss&&BossHealth[boss]>0&&age>=nextUltimateSupport[boss])
                {
                    int serial=Mathf.FloorToInt(nextUltimateSupport[boss]);nextUltimateSupport[boss]+=3.4f;
                    var pattern=boss==0?AttackPattern.DaggerWeave:boss==1?AttackPattern.CrescentLanes:AttackPattern.AimedFan;
                    Queue(new Cue{at=age,boss=boss,serial=serial,pattern=pattern});supportShots++;
                }
            for(int i=jobs.Count-1;i>=0;i--)if(clock>=jobs[i].at){Release(jobs[i]);jobs.RemoveAt(i);}
        }
    }
}
