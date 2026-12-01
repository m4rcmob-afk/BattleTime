using UnityEngine;
namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        private void AdvancedShot(int boss,Vector2 position,Vector2 velocity,bool wave=false)
        {
            bool free=false;foreach(var b in bullets)if(!b.active){free=true;break;}if(!free)return;
            var shot=Launch(boss,boss==0?round%2:0,position,velocity);
            shot.life=3.4f;if(wave){shot.motion=7;shot.spin=position.y*.02f;}
        }
        private void ReleaseAdvanced(Job job)
        {
            int n=job.index;float speed=Pressure;float gap=Mathf.Sin(round*1.2f)*65;
            switch(job.pattern)
            {
                case AttackPattern.RoyalPincer:
                    float passage=Mathf.Sin(round+n*.7f)*60;
                    for(int side=-1;side<=1;side+=2)for(int pincerLane=0;pincerLane<6;pincerLane++)
                    {
                        float y=(pincerLane-2.5f)*57;if(Mathf.Abs(y-passage)<62)continue;
                        AdvancedShot(1,new Vector2(side*430,y),new Vector2(-side*285*speed,0),true);
                    }
                    break;
                case AttackPattern.ThroneCrush:
                    // Stop before the center: a permanent >=180px escape lane.
                    // Wall travel is independent of the enrage speed multiplier.
                    Beam(new Vector2(-375,0),new Vector2(13,345),1.3f,0,Vector2.right*210);
                    Beam(new Vector2(375,0),new Vector2(13,345),1.3f,0,Vector2.left*210);
                    for(int crushLane=-3;crushLane<=3;crushLane++)if(Mathf.Abs(crushLane)>=2)
                        AdvancedShot(1,new Vector2(crushLane*100,205),Vector2.down*215*speed);
                    break;
                case AttackPattern.DaggerWeave:
                    for(int side=-1;side<=1;side+=2)for(int k=0;k<5;k++)
                    {float y=(k-2)*72;if(Mathf.Abs(y-gap)<65)continue;AdvancedShot(0,new Vector2(side*420,y),new Vector2(-side*265*speed,0),true);}
                    break;
                case AttackPattern.FallingBlades:
                    int lane=(round+n)%7;
                    for(int k=0;k<8;k++)if(k!=lane&&k!=lane+1)AdvancedShot(0,new Vector2((k-3.5f)*94,205),new Vector2(0,-240*speed));
                    break;
                case AttackPattern.RoyalStars:
                    Vector2 origin=new Vector2(n%2==0?-420:420,205);Vector2 aim=(job.aim-origin).normalized;
                    for(int k=-3;k<=3;k++)AdvancedShot(1,origin,Rotate(aim,k*18)*195*speed);
                    break;
                case AttackPattern.StarCorridor:
                    for(int k=0;k<6;k++){float y=(k-2.5f)*62;if(Mathf.Abs(y-gap)<65)continue;AdvancedShot(1,new Vector2(n%2==0?-420:420,y),new Vector2(n%2==0?215:-215,0)*speed);}
                    break;
                case AttackPattern.ChargedVolley:
                    Vector2 source=Origin(n+round);Vector2 direction=(job.aim-source).normalized;
                    for(int k=-1;k<=1;k++)AdvancedShot(2,source,Rotate(direction,k*19)*310*speed);
                    break;
                case AttackPattern.Crossfire:
                    for(int side=-1;side<=1;side+=2)for(int k=0;k<5;k++)
                    {float y=(k-2)*75;if(Mathf.Abs(y-gap)<65)continue;AdvancedShot(2,new Vector2(side*430,y),new Vector2(-side*330,0)*speed);}
                    break;
            }
        }
    }
}
