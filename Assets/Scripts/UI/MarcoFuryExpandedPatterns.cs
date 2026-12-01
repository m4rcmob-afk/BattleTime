using UnityEngine;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        private void TelegraphExpandedFury(FuryCue cue,float lead,Color tint)
        {
            if(cue.pattern==8)
            {
                for(int side=-1;side<=1;side+=2)Warn(FuryPoint(new Vector2(side*276,side*85),cue.axis),Vector2.one*24,45,lead+1.2f,tint);
            }
            if(cue.pattern==6)
            {
                int side=cue.serial%2==0?-1:1;
                for(int row=-1;row<=1;row+=2)
                {Vector2 from=FuryPoint(new Vector2(side*425,row*140),cue.axis),d=cue.aim-from;Warn((from+cue.aim)*.5f,new Vector2(d.magnitude,4),Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,lead,tint);}
            }
            if(cue.pattern==11)
            {
                Vector2 from=FuryPoint(new Vector2(cue.serial%2==0?-425:425,0),cue.axis),d=cue.aim-from;
                Warn((from+cue.aim)*.5f,new Vector2(d.magnitude,5),Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,lead,tint);
            }
            if(cue.pattern==7||cue.pattern==12)
            {FuryWarn(new Vector2(0,162),new Vector2(740,6),cue.axis,lead,tint);if(cue.pattern==7)FuryWarn(new Vector2(0,-162),new Vector2(740,6),cue.axis,lead,tint);}
            if(cue.pattern==9)
                for(int k=0;k<12;k++)if((k+cue.serial)%12>=4)Warn(new Vector2(Mathf.Cos(k*Mathf.PI/6)*365,Mathf.Sin(k*Mathf.PI/6)*155),Vector2.one*12,45,lead,tint);
        }
        private void ReleaseExpandedFury(FuryCue cue)
        {
            bool axis=cue.axis;int n=cue.serial;
            if(cue.pattern==6)
            {
                int side=n%2==0?-1:1;
                for(int row=-1;row<=1;row+=2)
                {Vector2 p=FuryPoint(new Vector2(side*425,row*140),axis),d=(cue.aim-p).normalized;for(int ray=-2;ray<=2;ray++)FuryShot(0,p,Rotate(d,ray*11)*360);}
            }
            else if(cue.pattern==7)
            {
                int safe=(round+n)%5;
                for(int side=-1;side<=1;side+=2)for(int lane=0;lane<6;lane++)if(lane!=safe&&lane!=safe+1)
                {
                    Vector2 p=FuryPoint(new Vector2((lane-2.5f)*125,side*205),axis),v=FuryPoint(new Vector2(0,-side*260),axis);
                    var b=FuryShot(0,p,v);if(b!=null){b.motion=7;b.spin=lane*.7f+(side<0?Mathf.PI:0);}
                }
            }
            else if(cue.pattern==8)
            {
                for(int side=-1;side<=1;side+=2)
                {var b=FuryShot(3,FuryPoint(new Vector2(side*425,side*85),axis),FuryPoint(new Vector2(-side*248,0),axis));if(b!=null){b.motion=13;b.life=1.2f;}}
            }
            else if(cue.pattern==9)
            {
                for(int k=0;k<12;k++)if((k+n)%12>=4)
                {
                    float angle=k*Mathf.PI/6;var b=FuryShot(3,new Vector2(Mathf.Cos(angle)*420,Mathf.Sin(angle)*185),Vector2.right);
                    if(b!=null){b.motion=2;b.angle=angle;b.radius=1;b.spin=(n%2==0?1:-1)*.7f;b.life=2.5f;}
                }
            }
            else if(cue.pattern==10||cue.pattern==13)
            {
                float gap=Mathf.Sin(round+n)*65;
                for(int side=-1;side<=1;side+=2)for(int lane=0;lane<6;lane++)
                {
                    float y=(lane-2.5f)*57;if(Mathf.Abs(y-gap)<67)continue;
                    Vector2 v=cue.pattern==10?Rotate(new Vector2(-side*320,0),side*(n%2==0?18:-18)):new Vector2(-side*365,(lane%2==0?1:-1)*58);
                    FuryShot(cue.pattern==10?1:0,FuryPoint(new Vector2(side*425,y),axis),FuryPoint(v,axis));
                }
                if(cue.pattern==13)
                {
                    var echo=new FuryCue{pattern=12,serial=n+1,axis=!axis,at=clock+.9f,aim=cue.aim};
                    furyCues.Add(echo);TelegraphFury(echo,.9f);
                }
            }
            else if(cue.pattern==11)
            {
                Vector2 p=FuryPoint(new Vector2(n%2==0?-425:425,0),axis),d=(cue.aim-p).normalized,normal=new Vector2(-d.y,d.x);
                var heavy=FuryShot(0,p,d*485);if(heavy!=null)heavy.image.rectTransform.sizeDelta=Vector2.one*86;
                for(int side=-1;side<=1;side+=2)FuryShot(3,p+normal*75,Rotate(d,side*15)*315);
            }
            else if(cue.pattern==12)
            {
                int safe=(round+n)%6;
                for(int k=0;k<8;k++)if(k!=safe&&k!=safe+1)
                {
                    var b=FuryShot(3,FuryPoint(new Vector2((k-3.5f)*94,205),axis),FuryPoint(new Vector2(Mathf.Sin(k+n)*45,-180),axis));
                    if(b!=null)b.motion=14;
                }
            }
        }
        private void MoveFuryMine(Bullet b,float dt)
        {
            // Advance into the announced point, hold, then break into stars.
            if(b.age<.6f)b.position+=b.velocity*dt;
            b.image.color=Color.Lerp(Color.white,Gold,(Mathf.Sin(b.age*22)+1)*.5f);
            if(b.age<b.life)return;
            b.active=false;b.image.gameObject.SetActive(false);
            Vector2 player=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
            float gap=Mathf.Atan2(player.y-b.position.y,player.x-b.position.x)*Mathf.Rad2Deg;
            for(int i=0;i<8;i++)
            {float angle=i*45;if(Mathf.Abs(Mathf.DeltaAngle(angle,gap))<50)continue;var star=FuryShot(3,b.position,Rotate(Vector2.right,angle)*225);if(star!=null)star.life=2.1f;}
        }
    }
}
