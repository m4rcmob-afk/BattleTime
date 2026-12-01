using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BattleTime.UI
{
    public sealed partial class FirstBattleTurn : MonoBehaviour
    {
        public enum TurnPhase { Dormant, Enemy, Player, Target, Timing, Result, Defeat, Victory, Items }
        public const int MaxHealth=20, BossMaxHealth=54;
        public TurnPhase Phase { get; private set; }
        public int Health { get; private set; }=20;
        public int Potions { get; private set; }=3;
        public readonly int[] BossHealth={54,54,54};
        public bool CanMove => Phase==TurnPhase.Enemy && !ShieldMode && (!MarcoFuryActive || clock>=furyTransformUntil);
        public int ActiveProjectiles { get { int n=0;foreach(var b in bullets)if(b.active)n++;return n;} }
        public const float EnemyDuration=36;
        public const float FuryDurationBudget=48;
        private BattleIntroSequence intro;
        private BattleStageVisuals stage;
        private RectTransform arena;
        private SoulSpriteGraphic soul;
        private Text message,status;
        private GameObject panel;
        private Image timingCursor;
        private readonly List<Bullet> bullets=new List<Bullet>();
        private readonly List<Warning> warnings=new List<Warning>();
        private readonly List<Job> jobs=new List<Job>();
        private readonly float[] attackTime={-10,-10,-10};
        private readonly float[] defeatedAt={-100,-100,-100};
        private readonly Texture2D[] defeatSheets=new Texture2D[3];
        private readonly Texture2D[] projectileSheets=new Texture2D[3],attackSheets=new Texture2D[3],idleSheets=new Texture2D[3];

        private float clock,elapsed,invulnerableUntil,resultUntil,timing,deathAt;
        private int nextEvent,target,lastActionFrame=-1,round;
        private AudioSource effects;
        private AudioSource damageEffects;
        private AudioClip hurtSound,shotSound,strikeSound;
        private bool generatedHurtSound,generatedStrikeSound;
        private static readonly Color Gold=new Color(1,.82f,.2f),Cyan=new Color(.1f,.85f,1);
        private class Bullet { public RawImage image;public bool active,warned;public int boss,variant,guardStyle,visualFamily;public Vector2 position,velocity;public float age;public int motion,rule;public float spin,angle,radius,life;public Vector2 origin; }
        private class Warning { public Image image;public float until; }
        private struct Job { public int boss,index;public float at;public Vector2 aim;public AttackPattern pattern; }

        public void Initialize(BattleIntroSequence owner,BattleStageVisuals visuals,RectTransform box,SoulSpriteGraphic player)
        {
            intro=owner;stage=visuals;arena=box;soul=player;
            box.gameObject.AddComponent<RectMask2D>();
            string[] names={"Jheremy","Marco","Steven"};
            for(int i=0;i<3;i++)
            {
                projectileSheets[i]=Resources.Load<Texture2D>("Combat/"+names[i]+"_Projectiles_v1");
                attackSheets[i]=Resources.Load<Texture2D>("Combat/"+names[i]+"_Attack_v1");
                defeatSheets[i]=Resources.Load<Texture2D>("Combat/"+names[i]+"_Defeat_v1");
                idleSheets[i]=(Texture2D)stage.Bosses[i].texture;
                stage.Bosses[i].uvRect=BattleStageVisuals.Cell(0);
            }
            for(int i=0;i<128;i++)
            {
                var image=Node("Projectile "+i,arena,Vector2.zero,Vector2.one).AddComponent<RawImage>();image.raycastTarget=false;
                image.gameObject.SetActive(false);bullets.Add(new Bullet{image=image});
            }
            for(int i=0;i<64;i++)
            {
                var image=Node("Attack Warning "+i,arena,Vector2.zero,Vector2.one).AddComponent<Image>();image.raycastTarget=false;
                image.gameObject.SetActive(false);warnings.Add(new Warning{image=image});
            }
            status=Label("Turn Status",arena.parent,arena.anchoredPosition+new Vector2(0,195),new Vector2(700,35),23);
            panel=Node("Turn Choices",arena,Vector2.zero,new Vector2(750,300));
            message=Label("Turn Message",panel.transform,new Vector2(0,80),new Vector2(710,100),27);
            BuildCommandMenus();
            BuildAttackFeedback();
            BuildSpecialAttacks();
            BuildMarcoFury();
            panel.SetActive(false);status.gameObject.SetActive(false);
            effects=gameObject.AddComponent<AudioSource>();effects.playOnAwake=false;effects.volume=.14f;
            damageEffects=gameObject.AddComponent<AudioSource>();damageEffects.playOnAwake=false;
            damageEffects.loop=false;damageEffects.spatialBlend=0;damageEffects.volume=.85f;damageEffects.priority=64;
            hurtSound=Resources.Load<AudioClip>("Audio/PlayerDamage");generatedHurtSound=hurtSound==null;
            if(generatedHurtSound)hurtSound=Tone("Soul Damage",170,65,.13f);
            shotSound=Tone("Energy Release",850,420,.055f);
            strikeSound=Resources.Load<AudioClip>("Audio/BossDamage");generatedStrikeSound=strikeSound==null;
            if(generatedStrikeSound)strikeSound=Tone("Player Strike",1100,120,.15f);
        }

        public void Begin()
        {
            Clear();Health=MaxHealth;Potions=3;round=0;clock=0;invulnerableUntil=0;lastActionFrame=-1;
            ResetAttackFeedback();
            ResetMarcoFury();LastStrikeWasFinal=false;
            for(int i=0;i<itemUsed.Length;i++)itemUsed[i]=false;
            for(int i=0;i<3;i++)BossHealth[i]=54;
            for(int i=0;i<3;i++)defeatedAt[i]=-100;
            soul.SetState(SoulSpriteGraphic.SoulState.Idle);StartEnemy();
        }
        public void Stop() { Phase=TurnPhase.Dormant;Clear();EndSpecialAttack();ResetMarcoFury();ResetAttackFeedback();if(panel!=null)panel.SetActive(false);RestoreBosses(); }
        private void StartEnemy()
        {
            EndSpecialAttack();
            ResetAttackFeedback();
            Clear();elapsed=0;nextEvent=0;round++;BuildSchedule();previousSoul=Vector2.zero;Phase=TurnPhase.Enemy;panel.SetActive(false);
            soul.gameObject.SetActive(true);soul.rectTransform.anchoredPosition=arena.anchoredPosition;soul.color=Color.white;
            intro.SetCombatHud(Health,false,"ESQUIVA  |  Flechas/WASD  |  Shift: precisión  |  Arrastra el alma en móvil");
            status.gameObject.SetActive(true);status.text="TURNO ENEMIGO  |  "+round+(EnrageLevel>0?" / FURIA "+EnrageLevel:"");
            PrepareMarcoFuryTurn();
            Debug.Log("BATTLETIME_ENEMY_TURN_BEGIN round="+round);
        }
        private void Update() { if(Phase!=TurnPhase.Dormant)Tick(Mathf.Min(Time.unscaledDeltaTime,.05f)); }
        public void Tick(float dt)
        {
            clock+=dt;
            UpdateBosses();
            UpdateMarcoFuryVisuals();
            foreach(var warning in warnings) if(warning.image.gameObject.activeSelf && clock>=warning.until)warning.image.gameObject.SetActive(false);
            if(Phase==TurnPhase.Enemy)
            {
                if(MarcoFuryActive){TickMarcoFury(dt);return;}
                elapsed+=dt;
                if(specialStarted || (elapsed>=14 && ActiveProjectiles==0 && jobs.Count==0))
                {
                    if(!specialStarted)StartSpecialAttack();
                    TickSpecialAttack(dt);
                    UpdateEnemyTurnClosing();
                    return;
                }
                status.text=PatternTitle(CurrentPattern)+"  |  "+Mathf.Max(0,Mathf.CeilToInt(EnemyDuration-elapsed))+" s";
                while(nextEvent<schedule.Count && elapsed>=schedule[nextEvent].at)Queue(schedule[nextEvent++]);
                for(int i=jobs.Count-1;i>=0;i--)if(clock>=jobs[i].at){Release(jobs[i]);jobs.RemoveAt(i);}
                MoveBullets(dt);
                if(Phase!=TurnPhase.Enemy)return;
                soul.color=clock<invulnerableUntil?new Color(1,1,1,Mathf.Sin(clock*42)>0?.3f:1):Color.white;
                if(elapsed>=EnemyDuration)BeginPlayer();
            }
            else if(Phase==TurnPhase.Timing)
            {
                timing+=dt;timingCursor.rectTransform.anchoredPosition=new Vector2(Mathf.Lerp(-280,280,timing/1.15f),0);
                if(timing>=1.15f)Strike();
            }
            else if(Phase==TurnPhase.Result && clock>=resultUntil)
            {if(BossHealth[0]+BossHealth[1]+BossHealth[2]==0)Finish(true);else StartEnemy();}
            HandleKeys();
            UpdateAttackFeedback();
        }
        private void Spawn(int boss,int variant,Vector2 position,Vector2 velocity)
        {
            if(rotatePattern){position=TurnAttackAxis(position);velocity=TurnAttackAxis(velocity);}
            foreach(var b in bullets)if(!b.active)
            {
                b.active=true;b.boss=boss;b.variant=variant;b.position=position;b.velocity=velocity;b.age=0;b.motion=0;b.rule=0;b.spin=0;b.origin=position;b.life=5;b.angle=0;b.radius=0; b.image.color=Color.white;
                b.guardStyle=0;
                b.warned=false;
                b.visualFamily=0;
                b.image.texture=projectileSheets[boss];b.image.gameObject.SetActive(true);
                b.image.rectTransform.sizeDelta=Vector2.one*(boss==0?52:boss==1?78:62);
                b.image.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(velocity.y,velocity.x)*Mathf.Rad2Deg);
                b.image.rectTransform.anchoredPosition=position;return;
            }
        }
        private void MoveBullets(float dt)
        {
            Vector2 player=soul.rectTransform.anchoredPosition-arena.anchoredPosition;
            playerMoving=Vector2.Distance(player,previousSoul)>dt*8;previousSoul=player;
            for(int bi=0;bi<bullets.Count;bi++)
            {
                var b=bullets[bi];if(!b.active)continue;
                Vector2 old=b.position;b.age+=dt;
                MovePatternBullet(b,dt);
                if(!b.active)continue;
                b.image.rectTransform.anchoredPosition=b.position;
                int frame=b.visualFamily>0?b.variant*4+(int)(b.age*12)%4:b.motion==9?8+(int)(b.age*16)%4:(int)(b.age*16)%8+(b.boss==0?b.variant*8:0);
                b.image.uvRect=(b.motion==3 || b.motion==4)?new Rect(0,0,1,1):Grid(frame,4,4);
                if(b.motion!=3 && b.motion!=4)b.image.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(b.velocity.y,b.velocity.x)*Mathf.Rad2Deg);
                if(b.motion==11&&b.radius>0)b.image.rectTransform.localRotation=Quaternion.Euler(0,0,90);
                if(b.visualFamily==1&&b.variant==2)b.image.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(b.velocity.y,b.velocity.x)*Mathf.Rad2Deg+90);
                if(b.motion==15)
                {
                    if(b.age>=b.life-.04f&&b.position.magnitude<45)
                    {
                        if((int)b.spin!=shieldDirection&&clock>=invulnerableUntil)Damage();
                        else if((int)b.spin==shieldDirection)effects.PlayOneShot(shotSound,.5f);
                        b.active=false;b.image.gameObject.SetActive(false);
                    }
                    continue;
                }
                if(b.motion==9 && b.age<b.life-.2f)continue;
                if(b.motion==9 && b.position.magnitude<55)
                {
                    if((int)b.spin!=shieldDirection && clock>=invulnerableUntil)Damage();
                    else if((int)b.spin==shieldDirection)effects.PlayOneShot(shotSound,.5f);
                    b.active=false;b.image.gameObject.SetActive(false);continue;
                }
                if(clock>=invulnerableUntil && RuleHurts(b.rule,playerMoving))
                {
                    int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(old,b.position)/5));
                    for(int j=0;j<=steps;j++)if(BulletHit(b,player-Vector2.Lerp(old,b.position,j/(float)steps)))
                    {Damage();b.active=false;b.image.gameObject.SetActive(false);break;}
                }
                if(b.age>b.life || Mathf.Abs(b.position.x)>520 || Mathf.Abs(b.position.y)>285){b.active=false;b.image.gameObject.SetActive(false);}
            }
        }
        public static bool CoreHit(int boss,Vector2 offset,Vector2 velocity)
        {
            Vector2 direction=velocity.normalized;Vector2 p=new Vector2(Vector2.Dot(offset,direction),Vector2.Dot(offset,new Vector2(-direction.y,direction.x)));
            if(boss==1)return SegmentDistance(p,new Vector2(-4,-22),new Vector2(14,0))<9 || SegmentDistance(p,new Vector2(14,0),new Vector2(-4,22))<9;
            return SegmentDistance(p,new Vector2(boss==0?-4:-16,0),new Vector2(17,0))<(boss==0?9:8);
        }
        public static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b)
        {Vector2 d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude));}
        private void Damage()
        {
            Health=Mathf.Max(0,Health-(round>=3?3:2));invulnerableUntil=clock+.65f;soul.PlayHurt();damageEffects.PlayOneShot(hurtSound);
            intro.SetCombatHud(Health,false,"¡Impacto!  |  Recuperación breve: 0,65 s");
            if(Health==0)Finish(false);
        }
        private void BeginPlayer()
        {
            ResetAttackFeedback();
            Clear();RestoreBosses();Phase=TurnPhase.Player;lastActionFrame=-1;soul.color=Color.white;soul.gameObject.SetActive(false);
            panel.SetActive(true);ShowPlayerCommands();status.text="TU TURNO";
            Debug.Log("BATTLETIME_PLAYER_TURN_READY hp="+Health+" bullets="+ActiveProjectiles);
        }
        public void RequestAttack()
        {
            if(Phase!=TurnPhase.Player && Phase!=TurnPhase.Target && Phase!=TurnPhase.Timing)return;
            if(lastActionFrame==Time.frameCount)return;lastActionFrame=Time.frameCount;
            if(Phase==TurnPhase.Player){Phase=TurnPhase.Target;target=FirstAlive();ShowTarget();}
            else if(Phase==TurnPhase.Target){Phase=TurnPhase.Timing;timing=0;HideCommandMenus();StartAttackMeter();intro.SetCombatHud(Health,true,"Z / Enter: golpear cuando la marca cruce el centro");}
            else if(Phase==TurnPhase.Timing)Strike();
        }
        public void ChooseTarget(int index)
        {if(index<0||index>=3||(Phase!=TurnPhase.Player && Phase!=TurnPhase.Target)||BossHealth[index]<=0)return;target=index;Phase=TurnPhase.Target;ShowTarget();}
        public void RequestHeal()
        {
            if(Phase!=TurnPhase.Player && Phase!=TurnPhase.Target)return;
            Phase=TurnPhase.Items;selectedItem=FirstAvailableItem();ShowItems();
        }
        private void Strike()
        {
            if(Phase!=TurnPhase.Timing)return;
            int damage=timing<1.15f?(Mathf.Abs(timing/1.15f-.5f)<.075f?18:12):6;
            int previous=BossHealth[target];
            BossHealth[target]=Mathf.Max(0,BossHealth[target]-damage);
            LastStrikeWasFinal=BossHealth[0]+BossHealth[1]+BossHealth[2]==0;
            LastBossHitClip=LastStrikeWasFinal&&finalHitSound!=null?finalHitSound:strikeSound;
            damageEffects.PlayOneShot(LastBossHitClip);
            if(previous>0&&BossHealth[target]==0)defeatedAt[target]=clock;
            intro.SetCombatHud(Health,false,"Golpe: "+damage+"  |  "+Name(target)+" HP "+BossHealth[target]+" / 54");
            Result(""+Name(target)+" recibe "+damage+" de daño."+(BossHealth[target]==0?"\nHa caído.":""));
            if(LastStrikeWasFinal&&finalHitSound!=null)resultUntil=clock+Mathf.Max(1.6f,finalHitSound.length+.1f);
            PlayBossImpact(target,previous-BossHealth[target],previous,damage==18,timing>=1.15f);
        }
        private void Result(string text){Phase=TurnPhase.Result;HideCommandMenus();message.rectTransform.anchoredPosition=new Vector2(0,35);message.rectTransform.sizeDelta=new Vector2(710,180);resultUntil=clock+1.6f;message.text=text;intro.SetCombatHud(Health,false,text);}
        private void Finish(bool won)
        {
            EndSpecialAttack();
            HideMarcoFuryVisuals();
            Clear();RestoreBosses();Phase=won?TurnPhase.Victory:TurnPhase.Defeat;deathAt=clock;
            panel.SetActive(false);status.gameObject.SetActive(false);soul.gameObject.SetActive(false);
            intro.SetCombatHud(Health,false,won?"Victoria":"Derrota");intro.PresentOutcome(won);
        }
        private void HandleKeys()
        {
            var k=Keyboard.current;if(k==null)return;
            if(Phase==TurnPhase.Target || Phase==TurnPhase.Items)
            {
                int dir=(k.downArrowKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame||k.dKey.wasPressedThisFrame)?1:(k.upArrowKey.wasPressedThisFrame||k.wKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame||k.aKey.wasPressedThisFrame)?-1:0;
                if(dir!=0)MoveMenuSelection(dir);
                if(k.escapeKey.wasPressedThisFrame||k.xKey.wasPressedThisFrame){CancelCommand();return;}
            }
            if(k.enterKey.wasPressedThisFrame||k.zKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame){if(Phase==TurnPhase.Items)UseSelectedItem();else RequestAttack();}
            if(k.cKey.wasPressedThisFrame)RequestHeal();
        }
        private int FirstAlive(){for(int i=0;i<3;i++)if(BossHealth[i]>0)return i;return 0;}
        private static string Name(int n)=>n==0?"Jheremy":n==1?"Marco":"Steven";
        private void UpdateBosses()
        {
            for(int i=0;i<3;i++)
            {
                var image=(BossIdleGraphic)stage.Bosses[i];float age=clock-attackTime[i];
                float duration=i==1?1.1f:.85f;
                bool commanding=specialStarted&&specialBoss==1&&i==1&&BossHealth[i]>0&&marcoCommandAtlas!=null;
                bool attacking=Phase==TurnPhase.Enemy && age>=0 && age<duration && BossHealth[i]>0;
                // Rigid, selected key poses: no optical-flow face/weapon morph.
                image.material=null;image.DeformationStrength=0;
                image.texture=attacking?attackSheets[i]:idleSheets[i];
                float p=attacking?age/duration:0;
                int frame=p<.27f?3:p<.72f?(i==0?15:i==1?12:13):p<.9f?19:23;
                image.uvRect=attacking?Grid(frame,6,4):BattleStageVisuals.Cell(0);
                float anticipation=attacking?Mathf.Sin(Mathf.Clamp01(p/.4f)*Mathf.PI):0;
                float recoil=attacking && p>.4f?Mathf.Sin(Mathf.Clamp01((p-.4f)/.6f)*Mathf.PI):0;
                image.rectTransform.anchoredPosition=new Vector2((i-1)*470+(i==0?-1:1)*recoil*9,270-anticipation*5+recoil*3);
                image.rectTransform.localRotation=Quaternion.Euler(0,0,attacking?(i==0?-1:1)*(anticipation-recoil)*1.7f:0);
                image.color=BossHealth[i]>0?Color.white:new Color(.25f,.25f,.25f,.2f);
                if(commanding)
                {
                    image.texture=marcoCommandAtlas;
                    float commandAge=clock-specialAt;
                    int commandFrame=specialClosingAt>=0?Mathf.RoundToInt(Mathf.Lerp(specialClosingFrame,0,Mathf.Clamp01((clock-specialClosingAt)/.55f))):MarcoCommandFrame(commandAge);
                    image.uvRect=Grid(commandFrame,4,4);
                    image.rectTransform.localRotation=Quaternion.identity;
                    image.rectTransform.anchoredPosition=new Vector2(0,270);
                }
                if(i==1&&MarcoFuryActive)RenderMarcoFury(image);
                ApplyBossImpact(i,image);
                if(BossHealth[i]<=0)
                {
                    // Newly drawn 24-pose defeat atlases, one per character.
                    // Play once and retain the final wounded pose permanently.
                    float defeatAge=Mathf.Max(0,clock-defeatedAt[i]);
                    image.texture=defeatSheets[i]!=null?defeatSheets[i]:idleSheets[i];
                    image.uvRect=defeatSheets[i]!=null?Grid(DefeatFrame(defeatAge),6,4):BattleStageVisuals.Cell(0);
                    image.rectTransform.anchoredPosition=new Vector2((i-1)*470,270);
                    image.rectTransform.localRotation=Quaternion.identity;
                    image.color=Color.white;
                }
                var energy=image.GetComponentInChildren<WeaponEnergyGraphic>();if(energy!=null)energy.enabled=!attacking && BossHealth[i]>0 && !(i==1&&MarcoFuryActive);
            }
        }
        private void RestoreBosses(){for(int i=0;i<3;i++)attackTime[i]=-10;UpdateBosses();}
        public static int DefeatFrame(float seconds)=>Mathf.Clamp(Mathf.FloorToInt(seconds*24),0,23);
        private void Clear(){jobs.Clear();foreach(var b in bullets){b.active=false;b.image.gameObject.SetActive(false);}foreach(var w in warnings)w.image.gameObject.SetActive(false);}
        private void Warn(Vector2 p,Vector2 size,float angle,float duration,Color color)
        {if(rotatePattern){p=TurnAttackAxis(p);size=TurnAttackSize(size);}foreach(var w in warnings)if(!w.image.gameObject.activeSelf){w.until=clock+duration;w.image.rectTransform.anchoredPosition=p;w.image.rectTransform.sizeDelta=size;w.image.rectTransform.localRotation=Quaternion.Euler(0,0,angle);w.image.color=color;w.image.gameObject.SetActive(true);return;}}
        private static Vector2 Rotate(Vector2 v,float degrees){float a=degrees*Mathf.Deg2Rad;return new Vector2(v.x*Mathf.Cos(a)-v.y*Mathf.Sin(a),v.x*Mathf.Sin(a)+v.y*Mathf.Cos(a));}
        private static Rect Grid(int frame,int columns,int rows)=>new Rect(frame%columns/(float)columns+.001f,1-(frame/columns+1)/(float)rows+.001f,1f/columns-.002f,1f/rows-.002f);
        private static GameObject Node(string name,Transform parent,Vector2 p,Vector2 size){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=p;r.sizeDelta=size;return go;}
        private static Text Label(string name,Transform parent,Vector2 p,Vector2 size,int font){var t=Node(name,parent,p,size).AddComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=font;t.alignment=TextAnchor.MiddleCenter;t.color=Color.white;t.raycastTarget=false;return t;}
        private static Button Choice(string text,Transform parent,Vector2 p,Vector2 size,UnityEngine.Events.UnityAction action)=>BattleUI.Button(text,parent,p,size,action);
        private static AudioClip Tone(string name,float from,float to,float seconds){int n=(int)(44100*seconds);var data=new float[n];float phase=0;for(int i=0;i<n;i++){float t=i/(float)n;phase+=Mathf.Lerp(from,to,t)*2*Mathf.PI/44100;data[i]=Mathf.Sin(phase)*Mathf.Sin(t*Mathf.PI)*.35f;}var clip=AudioClip.Create(name,n,1,44100,false);clip.SetData(data,0);return clip;}
        private void OnDestroy(){if(generatedHurtSound)ReleaseClip(hurtSound);ReleaseClip(shotSound);if(generatedStrikeSound)ReleaseClip(strikeSound);}
        private static void ReleaseClip(AudioClip clip){if(clip==null)return;if(Application.isPlaying)Destroy(clip);else DestroyImmediate(clip);}
    }
}

