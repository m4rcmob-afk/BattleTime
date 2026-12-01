using UnityEngine;
using UnityEngine.UI;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn
    {
        private GameObject attackMeter,impactView;
        private AttackTimingGraphic timingFace;
        private readonly Image[] cursorTrail=new Image[5],impactSparks=new Image[8];
        private Image slash,slashGlow,impactHp,impactHpTrail;
        private Text precisionLabel,damageNumber;
        private int hitBoss=-1,hitPreviousHp;
        private float hitAt=-100;
        private bool hitPerfect,hitLate;
        private const float ImpactDuration=.65f;

        private void BuildAttackFeedback()
        {
            attackMeter=Node("Attack Timing",panel.transform,new Vector2(0,-5),new Vector2(620,140));
            attackMeter.AddComponent<CanvasRenderer>();
            timingFace=attackMeter.AddComponent<AttackTimingGraphic>();timingFace.raycastTarget=false;
            for(int i=cursorTrail.Length-1;i>=0;i--)
                cursorTrail[i]=BattleUI.Image("Cursor Trail "+i,attackMeter.transform,Vector2.zero,new Vector2(5,118),new Color(1,.93f,.7f,.15f));
            BattleUI.Image("Cursor Shadow",attackMeter.transform,Vector2.zero,new Vector2(11,132),new Color(0,0,0,0));
            timingCursor=BattleUI.Image("Timing Cursor",attackMeter.transform,new Vector2(-280,0),new Vector2(5,130),Color.white);
            BattleUI.Image("Cursor Cap",timingCursor.transform,new Vector2(0,67),new Vector2(15,5),Gold);
            BattleUI.Image("Cursor Foot",timingCursor.transform,new Vector2(0,-67),new Vector2(15,5),Gold);
            precisionLabel=Label("Precision Feedback",panel.transform,new Vector2(0,-112),new Vector2(690,44),26);
            precisionLabel.text="";
            impactView=Node("Player Hit Feedback",stage.Bosses[0].transform.parent,Vector2.zero,new Vector2(460,460));
            slashGlow=BattleUI.Image("Slash Glow",impactView.transform,Vector2.zero,new Vector2(25,200),Gold);
            slash=BattleUI.Image("Strike Slash",impactView.transform,Vector2.zero,new Vector2(7,190),Color.white);
            slash.rectTransform.localRotation=Quaternion.Euler(0,0,-32);
            slashGlow.rectTransform.localRotation=slash.rectTransform.localRotation;
            for(int i=0;i<impactSparks.Length;i++)impactSparks[i]=BattleUI.Image("Hit Spark "+i,impactView.transform,Vector2.zero,new Vector2(7,7),Gold);
            damageNumber=Label("Damage Number",impactView.transform,new Vector2(0,190),new Vector2(250,65),48);
            damageNumber.fontStyle=FontStyle.Bold;
            var outline=damageNumber.gameObject.AddComponent<Outline>();outline.effectColor=Color.black;outline.effectDistance=new Vector2(3,-3);
            var hp=BattleUI.Image("Impact HP Empty",impactView.transform,new Vector2(0,145),new Vector2(180,12),new Color(.3f,.04f,.05f));
            impactHpTrail=BattleUI.Image("HP Damage Trail",hp.transform,Vector2.zero,new Vector2(180,12),Gold);
            impactHp=BattleUI.Image("HP Remaining",hp.transform,Vector2.zero,new Vector2(180,12),new Color(.2f,.85f,.35f));
            foreach(var fill in new[]{impactHp,impactHpTrail}){fill.rectTransform.pivot=new Vector2(0,.5f);fill.rectTransform.anchoredPosition=new Vector2(-90,0);}
            ResetAttackFeedback();
        }
        private void ResetAttackFeedback()
        {
            hitBoss=-1;hitAt=-100;
            if(attackMeter!=null)attackMeter.SetActive(false);
            if(impactView!=null)impactView.SetActive(false);
            if(precisionLabel!=null)precisionLabel.gameObject.SetActive(false);
        }
        private void StartAttackMeter()
        {
            hitBoss=-1;hitAt=-100;impactView.SetActive(false);
            MenuHeading(""+Name(target).ToUpperInvariant()+"  |  Detén la marca en el centro");
            precisionLabel.text="Z / ENTER   |   DETENER LA MARCA";precisionLabel.color=BattleUI.Muted;
            timingCursor.rectTransform.anchoredPosition=new Vector2(-280,0);
            UpdateAttackFeedback();
        }
        private void PlayBossImpact(int boss,int damage,int previous,bool perfect,bool late)
        {
            hitBoss=boss;hitPreviousHp=previous;hitAt=clock;hitPerfect=perfect;hitLate=late;
            damageNumber.text=damage.ToString();damageNumber.color=perfect?Gold:Color.white;
            precisionLabel.text=perfect?"¡PERFECTO!":late?"FUERA DE TIEMPO":"¡IMPACTO!";
            precisionLabel.color=perfect?Gold:late?BattleUI.Muted:Color.white;
            MenuHeading(""+Name(boss)+"   |   "+BossHealth[boss]+" / "+BossMaxHealth+" HP"+(BossHealth[boss]==0?"  |  DERROTADO":""));
            UpdateBosses();UpdateAttackFeedback();
        }
        private void UpdateAttackFeedback()
        {
            float age=clock-hitAt;
            bool result=Phase==TurnPhase.Result&&hitBoss>=0;
            bool visible=Phase==TurnPhase.Timing||result;
            attackMeter.SetActive(visible);precisionLabel.gameObject.SetActive(visible);
            if(visible)
            {
                float x=Mathf.Lerp(-280,280,Mathf.Clamp01(timing/1.15f));
                timingCursor.rectTransform.anchoredPosition=new Vector2(x,0);
                timingCursor.color=result?hitPerfect?Gold:Color.white:Color.white;
                float settle=result?Mathf.Clamp01(age/.15f):1;
                attackMeter.transform.localScale=Vector3.one*(result?1+Mathf.Sin(settle*Mathf.PI)*.025f:1);
                timingFace.Pulse=(Mathf.Sin(clock*7)+1)*.5f;
                timingFace.Flash=result?Mathf.Clamp01(1-age/.22f):0;timingFace.SetVerticesDirty();
                for(int i=0;i<cursorTrail.Length;i++)
                {
                    cursorTrail[i].rectTransform.anchoredPosition=new Vector2(Mathf.Max(-280,x-(i+1)*8),0);
                    cursorTrail[i].color=new Color(1,.9f,.65f,result?0:.18f*(1-i/(float)cursorTrail.Length));
                }
            }
            impactView.SetActive(result&&age<1.1f);
            if(!impactView.activeSelf)return;
            impactView.transform.localPosition=new Vector3((hitBoss-1)*470,270,0);
            float slashAge=Mathf.Clamp01(age/.28f),fade=1-Mathf.Clamp01((age-.4f)/.7f);
            slash.rectTransform.localScale=new Vector3(1,Mathf.Sin(slashAge*Mathf.PI),1);
            slashGlow.rectTransform.localScale=slash.rectTransform.localScale;
            slash.color=new Color(1,1,1,1-slashAge);slashGlow.color=new Color(1,.8f,.2f,(1-slashAge)*.35f);
            for(int i=0;i<impactSparks.Length;i++)
            {
                float a=i*Mathf.PI*2/impactSparks.Length+.3f;
                impactSparks[i].rectTransform.anchoredPosition=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(12+Mathf.Min(age,.5f)*140);
                impactSparks[i].rectTransform.localRotation=Quaternion.Euler(0,0,i*45+age*120);
                impactSparks[i].color=new Color(1,.8f,.3f,Mathf.Clamp01(1-age/.5f));
            }
            damageNumber.rectTransform.anchoredPosition=new Vector2(0,190+30*(1-Mathf.Exp(-age*7)));
            damageNumber.color=new Color(1,hitPerfect?.82f:1,hitPerfect?.2f:1,fade);
            float hp=BossHealth[hitBoss]/(float)BossMaxHealth;
            impactHp.rectTransform.sizeDelta=new Vector2(180*hp,12);
            impactHpTrail.rectTransform.sizeDelta=new Vector2(180*Mathf.Lerp(hitPreviousHp/(float)BossMaxHealth,hp,Mathf.Clamp01((age-.15f)/.5f)),12);
        }
        private void ApplyBossImpact(int index,BossIdleGraphic image)
        {
            float age=clock-hitAt;
            if(index!=hitBoss||Phase!=TurnPhase.Result||age<0||age>=ImpactDuration)return;
            float kick=Mathf.Sin(Mathf.Clamp01(age/.35f)*Mathf.PI);
            image.rectTransform.anchoredPosition+=new Vector2((index==0?-1:1)*kick*12,kick*3);
            image.rectTransform.localRotation=Quaternion.Euler(0,0,(index==0?-1:1)*kick*2);
            if(age<.22f)image.color=Color.Lerp(new Color(1,.35f,.25f),Color.white,Mathf.Clamp01(age/.22f));
            else if(BossHealth[index]<=0)image.color=new Color(.25f,.25f,.25f,Mathf.Lerp(1,.2f,(age-.22f)/(ImpactDuration-.22f)));
        }
    }
}
