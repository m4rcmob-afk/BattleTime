using UnityEngine;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        private Texture2D furyGuardAtlas;
        private void LaunchFuryGuardProjectile(FurySpearCue cue)
        {
            int row=cue.style==0||cue.style==6?0:cue.style==1||cue.style==3||cue.style==5?1:cue.style==2?2:3;
            var shot=Launch(1,row,ShieldDirections[cue.initial]*150,Vector2.zero);
            shot.motion=15;shot.visualFamily=4;shot.spin=cue.initial;shot.radius=cue.initial;
            shot.angle=cue.final;shot.guardStyle=cue.style;shot.life=cue.travel;
            shot.image.texture=furyGuardAtlas!=null?furyGuardAtlas:furyEffectsAtlas;
            shot.image.rectTransform.sizeDelta=Vector2.one*(row==0?48:58);
            shot.image.color=Color.white;
        }
        private void MoveFuryGuardProjectile(Bullet shot)
        {
            float t=Mathf.Clamp01(shot.age/shot.life),start=shot.radius*90,finish=shot.angle*90;
            float sign=shot.guardStyle%2==0?-1:1,angle=start;
            int style=shot.guardStyle;
            if(style==1||style==2||style==3||style==5||style==6||style==7)
            {
                // Piecewise eased routes preserve a readable final approach,
                // while the outer part can reverse two or three times.
                float a=start+sign*90,b=start-sign*90,c=start+sign*180;
                if(style==2){a=start-sign*90;b=start+sign*90;}
                if(style==5){a=start+sign*135;b=start+sign*270;c=start+sign*360;}
                if(style==6){a=start-sign*55;b=start+sign*55;c=start;}
                if(t<.2f)angle=Mathf.LerpAngle(start,a,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.2f,t)));
                else if(t<.36f)angle=Mathf.LerpAngle(a,b,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.36f,t)));
                else if(t<.5f)angle=Mathf.LerpAngle(b,style==3||style==5||style==7?c:b,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.5f,t)));
                else angle=Mathf.LerpAngle(style==3||style==5||style==7?c:b,finish,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.5f,.67f,t)));
            }
            float progress=t;
            if(style==4||style==7)
                progress=t<.3f?t*1.6f:t<.48f?.48f:Mathf.Lerp(.48f,1,Mathf.InverseLerp(.48f,1,t));
            else if(style==5)
                progress=t<.5f?t*.65f:Mathf.Lerp(.325f,1,Mathf.InverseLerp(.5f,1,t));
            float radians=angle*Mathf.Deg2Rad;
            Vector2 axis=new Vector2(Mathf.Cos(radians),Mathf.Sin(radians));
            shot.position=new Vector2(axis.x*380,axis.y*155)*(1-progress);
            shot.velocity=-axis*500;
            if(t>=.67f)shot.spin=shot.angle;
            if(shot.radius!=shot.angle&&t>=.58f&&!shot.warned)
            {shot.warned=true;Warn(ShieldDirections[(int)shot.angle]*76,Vector2.one*22,45,Mathf.Max(.15f,shot.life-shot.age),Gold);}
        }
    }
}
