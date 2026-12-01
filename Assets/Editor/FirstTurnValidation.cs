using System;
using System.Reflection;
using BattleTime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class FirstTurnValidation
{
    private const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static FirstTurnValidation(){EditorApplication.update+=PreviewUpdate;}
    [MenuItem("BattleTime/Preview first playable turn")]
    public static void Preview()
    {
        if(EditorApplication.isPlaying)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(MainMenuSceneBuilder.ScenePath);
        SessionState.SetInt("BattleTime.CombatPreview",1);SessionState.SetInt("BattleTime.CombatShot",0);
        EditorApplication.isPlaying=true;
    }
    private static void PreviewUpdate()
    {
        int step=SessionState.GetInt("BattleTime.CombatPreview",0);
        if(step==0 || !EditorApplication.isPlaying)return;
        var menu=UnityEngine.Object.FindAnyObjectByType<MainMenuSequence>();if(menu==null)return;
        if(step==1 && menu.Phase=="Menu"){menu.SelectSection(0);SessionState.SetInt("BattleTime.CombatPreview",2);}
        if(step==2 && menu.Phase=="Battle")
        {
            var turn=menu.GetComponent<BattleIntroSequence>().Combat;
            int shot=SessionState.GetInt("BattleTime.CombatShot",0);
            float elapsed=(float)typeof(FirstBattleTurn).GetField("elapsed",Private).GetValue(turn);
            if(shot<3 && elapsed>new[]{2f,8f,14f}[shot])
            {System.IO.Directory.CreateDirectory("Docs/Previews/Combat");ScreenCapture.CaptureScreenshot("Docs/Previews/Combat/Enemy_"+shot+".png");SessionState.SetInt("BattleTime.CombatShot",shot+1);}
            if(turn.Phase==FirstBattleTurn.TurnPhase.Player || turn.Phase==FirstBattleTurn.TurnPhase.Defeat)
            {
                System.IO.Directory.CreateDirectory("Docs/Previews/Combat");ScreenCapture.CaptureScreenshot("Docs/Previews/Combat/PlayerTurn.png");
                Debug.Log("BATTLETIME_FIRST_TURN_PLAY_PREVIEW phase="+turn.Phase+" hp="+turn.Health+" bullets="+turn.ActiveProjectiles);
                SessionState.SetInt("BattleTime.CombatPreview",0);
            }
        }
    }
    [MenuItem("BattleTime/Validate first enemy and player turn")]
    public static void Run()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play before running deterministic combat validation.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(MainMenuSceneBuilder.ScenePath);
        var intro=UnityEngine.Object.FindAnyObjectByType<BattleIntroSequence>();
        typeof(BattleIntroSequence).GetMethod("Build",Private).Invoke(intro,null);
        var turn=intro.Combat;
        try
        {
            ValidateAttackRendererLifecycle();
            turn.Begin();
            ValidateDirectionalVariants(turn);
            Check(Resources.Load<Texture2D>("Combat/SpecialMechanics_v1")!=null,"Special attack spritesheet is missing.");
            Check(Resources.Load<AudioClip>("Audio/PlayerDamage")!=null&&Resources.Load<AudioClip>("Audio/BossDamage")!=null,"Provided player/boss damage sounds are missing.");
            var damageAudio=(AudioSource)typeof(FirstBattleTurn).GetField("damageEffects",Private).GetValue(turn);
            Check(damageAudio.volume>=.8f&&damageAudio.spatialBlend==0,"Damage sounds must use their audible, non-spatial channel.");
            Check(FirstBattleTurn.CoreHit(0,Vector2.zero,Vector2.right),"Dagger core missed.");
            Check(!FirstBattleTurn.CoreHit(0,new Vector2(0,30),Vector2.right),"Dagger glow became damaging.");
            Check(FirstBattleTurn.CoreHit(2,new Vector2(0,10),Vector2.up),"Rotated bolt core missed.");
            Check(!FirstBattleTurn.CoreHit(1,new Vector2(-25,0),Vector2.right),"Crescent inner empty space became damaging.");
            Check(!FirstBattleTurn.RuleHurts(1,false) && FirstBattleTurn.RuleHurts(1,true),"Blue barrier movement rule failed.");
            Check(FirstBattleTurn.RuleHurts(2,false) && !FirstBattleTurn.RuleHurts(2,true),"Orange barrier movement rule failed.");
            var spawn=typeof(FirstBattleTurn).GetMethod("Spawn",Private);
            spawn.Invoke(turn,new object[]{0,0,Vector2.zero,Vector2.right*100});
            spawn.Invoke(turn,new object[]{0,1,Vector2.zero,Vector2.right*100});
            turn.Tick(.02f);
            Check(turn.Health==18,"Two simultaneous projectiles bypassed invulnerability or damage did not apply.");
            typeof(FirstBattleTurn).GetMethod("Clear",Private).Invoke(turn,null);
            typeof(FirstBattleTurn).GetField("invulnerableUntil",Private).SetValue(turn,9999f);
            int peak=0;
            for(int i=0;i<Mathf.CeilToInt(FirstBattleTurn.EnemyDuration/.02f)+2;i++){turn.Tick(.02f);peak=Mathf.Max(peak,turn.ActiveProjectiles);}
            Check(peak>=6,"Enemy pattern did not spawn the planned volleys.");
            Check(turn.Phase==FirstBattleTurn.TurnPhase.Player && turn.ActiveProjectiles==0,"Enemy turn did not hand over cleanly.");
            turn.RequestHeal();
            Check(turn.Health==18 && turn.Potions==3 && turn.Phase==FirstBattleTurn.TurnPhase.Items,"Opening inventory consumed health, an item or the turn.");
            turn.SelectItem(2);
            turn.UseSelectedItem();
            Check(turn.Health==20 && turn.Potions==2 && turn.Phase==FirstBattleTurn.TurnPhase.Result,"Healing did not consume an item and the turn.");
            turn.Tick(2);
            Check(turn.Phase==FirstBattleTurn.TurnPhase.Enemy,"Next enemy round did not start after item use.");
            typeof(FirstBattleTurn).GetMethod("BeginPlayer",Private).Invoke(turn,null);
            turn.RequestAttack();
            Check(turn.Phase==FirstBattleTurn.TurnPhase.Target,"Attack did not open target selection.");
            // Directly enter the timed action to avoid UI's same-frame duplicate
            // input guard in this non-frame-based deterministic editor test.
            typeof(FirstBattleTurn).GetProperty("Phase").SetValue(turn,FirstBattleTurn.TurnPhase.Timing);
            typeof(FirstBattleTurn).GetField("timing",Private).SetValue(turn,.575f);
            typeof(FirstBattleTurn).GetMethod("UpdateAttackFeedback",Private).Invoke(turn,null);
            var attackFace=(AttackTimingGraphic)typeof(FirstBattleTurn).GetField("timingFace",Private).GetValue(turn);
            Check(attackFace.GetComponent<CanvasRenderer>()!=null,"Attack meter is missing its CanvasRenderer.");
            Canvas.ForceUpdateCanvases(); // Exercise RectMask2D clipping, not only damage logic.
            typeof(FirstBattleTurn).GetMethod("Strike",Private).Invoke(turn,null);
            Check(turn.BossHealth[0]==36,"Perfect hit did not apply 18 damage to selected boss.");
            Check(FirstBattleTurn.DefeatFrame(0)==0&&FirstBattleTurn.DefeatFrame(.5f)==12&&FirstBattleTurn.DefeatFrame(10)==23,"Defeat animation must advance and hold its final pose.");
            foreach(var boss in new[]{"Jheremy","Marco","Steven"})
                Check(Resources.Load<Texture2D>("Combat/"+boss+"_Defeat_v1")!=null,"Missing generated defeat spritesheet for "+boss);
            Check((int)typeof(FirstBattleTurn).GetField("hitBoss",Private).GetValue(turn)==0,"Impact animation was assigned to the wrong boss.");
            Check(((GameObject)typeof(FirstBattleTurn).GetField("impactView",Private).GetValue(turn)).activeSelf,"Successful hit did not show impact feedback.");
            Check(turn.BossHealth[1]==54&&turn.BossHealth[2]==54,"Player hit damaged unselected bosses.");
            // A second confirmation during the result must not deal damage again.
            typeof(FirstBattleTurn).GetMethod("Strike",Private).Invoke(turn,null);
            Check(turn.BossHealth[0]==36,"Result phase allowed duplicate attack damage.");
            for(int i=0;i<3;i++)turn.BossHealth[i]=0;
            turn.Tick(2);
            Check(turn.Phase==FirstBattleTurn.TurnPhase.Victory,"All defeated bosses did not produce victory.");
            turn.Begin();
            for(int i=0;i<10;i++)typeof(FirstBattleTurn).GetMethod("Damage",Private).Invoke(turn,null);
            Check(turn.Phase==FirstBattleTurn.TurnPhase.Defeat && turn.Health==0 && turn.ActiveProjectiles==0,"Lethal damage did not stop the turn.");
            turn.Begin();
            Check(turn.Health==20 && turn.Potions==3 && turn.BossHealth[0]==54,"Retry did not reset battle state.");
            ValidateInventoryAndTargets(turn);
            turn.Begin();
            var catalog=new System.Collections.Generic.HashSet<FirstBattleTurn.AttackPattern>();
            var specials=new System.Collections.Generic.HashSet<int>();
            var cannonPatterns=new System.Collections.Generic.HashSet<int>();
            int maxCannons=0;
            int impacts=0,tracking=0,support=0;
            Check(FirstBattleTurn.CannonCountForPattern(0)==2&&FirstBattleTurn.CannonCountForPattern(1)==4&&FirstBattleTurn.CannonCountForPattern(2)==4&&FirstBattleTurn.CannonCountForPattern(3)==3,"Cannon formations do not include double, quadruple and triple fire.");
            int density=0;
            for(int wave=0;wave<6;wave++)
            {
                typeof(FirstBattleTurn).GetField("invulnerableUntil",Private).SetValue(turn,9999f);
                for(int tick=0;tick<Mathf.CeilToInt(FirstBattleTurn.EnemyDuration/.02f)+2;tick++)
                {
                    turn.Tick(.02f);density=Mathf.Max(density,turn.ActiveProjectiles);
                    if((bool)typeof(FirstBattleTurn).GetField("specialStarted",Private).GetValue(turn))
                    {
                        int special=(int)typeof(FirstBattleTurn).GetField("specialBoss",Private).GetValue(turn);specials.Add(special);
                        if(special==2)
                        {cannonPatterns.Add((int)typeof(FirstBattleTurn).GetField("cannonPattern",Private).GetValue(turn));maxCannons=Mathf.Max(maxCannons,(int)typeof(FirstBattleTurn).GetField("cannonCount",Private).GetValue(turn));}
                        Check(turn.CanMove==!turn.ShieldMode,"Shield phase did not lock movement, or another special locked it.");
                        float closingAt=(float)typeof(FirstBattleTurn).GetField("specialClosingAt",Private).GetValue(turn);
                        float now=(float)typeof(FirstBattleTurn).GetField("clock",Private).GetValue(turn);
                        Check(closingAt<0||now-closingAt<=.57f,"Enemy closing remained idle after its recovery animation.");
                        impacts=Mathf.Max(impacts,(int)typeof(FirstBattleTurn).GetField("markedImpacts",Private).GetValue(turn));
                        tracking=Mathf.Max(tracking,(int)typeof(FirstBattleTurn).GetField("trackingShots",Private).GetValue(turn));
                        support=Mathf.Max(support,(int)typeof(FirstBattleTurn).GetField("supportShots",Private).GetValue(turn));
                    }
                }
                Check(turn.Phase==FirstBattleTurn.TurnPhase.Player && turn.ActiveProjectiles==0,"Variant wave did not clear.");
                foreach(var pattern in (System.Collections.Generic.HashSet<FirstBattleTurn.AttackPattern>)typeof(FirstBattleTurn).GetField("visited",Private).GetValue(turn))catalog.Add(pattern);
                if(wave<5)typeof(FirstBattleTurn).GetMethod("StartEnemy",Private).Invoke(turn,null);
            }
            Check(catalog.Count==20,"The six-round repertoire did not cover all 20 attack families.");
            Check(specials.Count==3,"The six-round rotation did not include all three special mechanics.");
            Check(cannonPatterns.Count==4&&maxCannons==4,"Cannon sequences did not cover all four formations or activate four cannons.");
            Check(impacts>0&&tracking>0&&support>=2,"Functional impact marks, tracking shots or supporting bosses did not execute.");
            ValidateSurvivorDifficulty(turn);
            ValidateMarcoFuryAndFinalHit(turn);
            Check(density<128 && density>=10,"Projectile density budget failed.");
            Debug.Log("BATTLETIME_PATTERN_CATALOG_PASS families="+catalog.Count+" peak="+density+" blue/orange movement rules passed.");
            Debug.Log("BATTLETIME_FIRST_TURN_PASS: collision cores, simultaneous-hit guard, patterned enemy wave, clean player handoff, healing, target/timed damage, repeat, defeat, victory and retry validated.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(turn.gameObject);
            // Runtime UI assembled by this editor check must not remain in the
            // authored scene or be saved as a duplicate presentation hierarchy.
            EditorSceneManager.OpenScene(MainMenuSceneBuilder.ScenePath);
        }
    }
    private static void Check(bool valid,string message){if(!valid)throw new Exception(message);}
    private static void ValidateDirectionalVariants(FirstBattleTurn turn)
    {
        var type=typeof(FirstBattleTurn);
        var jobType=type.GetNestedType("Job",BindingFlags.NonPublic);
        var release=type.GetMethod("Release",Private);
        var clear=type.GetMethod("Clear",Private);
        var roundField=type.GetField("round",Private);
        int savedRound=(int)roundField.GetValue(turn);
        foreach(var pattern in new[]{FirstBattleTurn.AttackPattern.Rain,FirstBattleTurn.AttackPattern.FallingBlades,FirstBattleTurn.AttackPattern.Scissors,FirstBattleTurn.AttackPattern.ReturnDaggers,
            FirstBattleTurn.AttackPattern.CrescentLanes,FirstBattleTurn.AttackPattern.SwordTunnel,
            FirstBattleTurn.AttackPattern.SweepBars,FirstBattleTurn.AttackPattern.ColorGates,
            FirstBattleTurn.AttackPattern.DaggerWeave,FirstBattleTurn.AttackPattern.StarCorridor,
            FirstBattleTurn.AttackPattern.Crossfire,FirstBattleTurn.AttackPattern.RoyalPincer,FirstBattleTurn.AttackPattern.ThroneCrush})
        {
            Vector2[] first=null;
            // Round parity switches orientation without changing the salvo serial.
            for(int orientation=0;orientation<2;orientation++)
            {
                clear.Invoke(turn,null);roundField.SetValue(turn,1+orientation);
                object job=Activator.CreateInstance(jobType);
                jobType.GetField("boss").SetValue(job,pattern==FirstBattleTurn.AttackPattern.Scissors||pattern==FirstBattleTurn.AttackPattern.ReturnDaggers||pattern==FirstBattleTurn.AttackPattern.DaggerWeave?0:pattern==FirstBattleTurn.AttackPattern.SwordTunnel||pattern==FirstBattleTurn.AttackPattern.Crossfire?2:1);
                jobType.GetField("pattern").SetValue(job,pattern);
                release.Invoke(turn,new[]{job});
                var active=new System.Collections.Generic.List<object>();
                foreach(object bullet in (System.Collections.IEnumerable)type.GetField("bullets",Private).GetValue(turn))
                    if((bool)bullet.GetType().GetField("active").GetValue(bullet))active.Add(bullet);
                Check(active.Count>0,"Directional variant emitted no projectiles: "+pattern);
                object sample=active[0];var bt=sample.GetType();
                Vector2 position=(Vector2)bt.GetField("position").GetValue(sample);
                Vector2 velocity=(Vector2)bt.GetField("velocity").GetValue(sample);
                Check(Mathf.Abs(position.x)<520&&Mathf.Abs(position.y)<285,"Directional source is outside projectile lifetime bounds: "+pattern);
                // Their lane index can vary with round; the crossing axis must still rotate.
                if(orientation==0)first=new[]{position,velocity};
                else if(velocity.sqrMagnitude>0)
                    Check(Mathf.Abs(first[1].x)>Mathf.Abs(first[1].y)?Mathf.Abs(velocity.y)>Mathf.Abs(velocity.x):Mathf.Abs(velocity.x)>Mathf.Abs(velocity.y),"Attack did not switch crossing axis: "+pattern);
                else
                {
                    var image=(UnityEngine.UI.RawImage)bt.GetField("image").GetValue(sample);
                    Check(image.rectTransform.sizeDelta.x>image.rectTransform.sizeDelta.y,"Energy sweep did not become horizontal.");
                }
            }
        }
        clear.Invoke(turn,null);roundField.SetValue(turn,savedRound);
        Debug.Log("BATTLETIME_DIRECTIONAL_VARIANTS_PASS: 13 families, both axes, valid spawn bounds.");
    }
    private static void ValidateSurvivorDifficulty(FirstBattleTurn turn)
    {
        turn.Begin();float baseline=(float)typeof(FirstBattleTurn).GetProperty("Pressure",Private).GetValue(turn);
        turn.BossHealth[0]=0;float duo=(float)typeof(FirstBattleTurn).GetProperty("Pressure",Private).GetValue(turn);
        turn.BossHealth[1]=0;float solo=(float)typeof(FirstBattleTurn).GetProperty("Pressure",Private).GetValue(turn);
        Check(duo>baseline&&solo>duo&&solo<=1.5f,"Survivor pressure must increase with a hard cap.");
        foreach(int survivor in new[]{0,1,2})
        {
            turn.Begin();for(int i=0;i<3;i++)if(i!=survivor)turn.BossHealth[i]=0;
            typeof(FirstBattleTurn).GetMethod("StartEnemy",Private).Invoke(turn,null);
            typeof(FirstBattleTurn).GetField("invulnerableUntil",Private).SetValue(turn,9999f);
            float budget=survivor==1?FirstBattleTurn.FuryDurationBudget:FirstBattleTurn.EnemyDuration;
            for(int tick=0;tick<Mathf.CeilToInt(budget/.02f)+3;tick++)turn.Tick(.02f);
            Check(turn.Phase==FirstBattleTurn.TurnPhase.Player&&turn.ActiveProjectiles==0,"Solo boss failed to finish its special and return control: "+survivor);
            Check(turn.AliveBossCount==1&&turn.EnrageLevel==2,"Solo difficulty state was not retained.");
        }
        Debug.Log("BATTLETIME_SURVIVORS_PASS: escalating pressure capped at 1.5, all three solo bosses complete their rounds.");
    }
    private static void ValidateMarcoFuryAndFinalHit(FirstBattleTurn turn)
    {
        Check(Resources.Load<Texture2D>("Combat/Marco_Fury_v1")!=null&&Resources.Load<Texture2D>("Combat/Marco_FuryEffects_v1")!=null,"New Marco fury atlases are missing.");
        Check(Resources.Load<Texture2D>("Combat/Marco_FuryGuard_v1")!=null&&Resources.Load<Texture2D>("Combat/Marco_RoyalBlaster_v1")!=null,"Fury guard / animated royal blaster atlases are missing.");
        var heavy=Resources.Load<AudioClip>("Audio/FinalHeavyHit");var riser=Resources.Load<AudioClip>("Audio/VictoryRiser");
        Check(heavy!=null&&riser!=null&&heavy.length>0&&riser.length>0,"Final hit / victory transition audio is missing.");
        var type=typeof(FirstBattleTurn);var start=type.GetMethod("StartEnemy",Private);
        turn.Begin();Check(!turn.MarcoFuryActive,"Marco entered fury with both allies alive.");
        turn.BossHealth[0]=0;start.Invoke(turn,null);Check(!turn.MarcoFuryActive,"Marco entered fury with Steven still alive.");
        turn.BossHealth[2]=0;turn.BossHealth[1]=18;start.Invoke(turn,null);
        Check(turn.MarcoFuryActive&&!turn.CanMove&&turn.BossHealth[1]==18,"Last-standing Marco did not transform, or transformation reset his health.");
        float activated=(float)type.GetField("furyAt",Private).GetValue(turn);
        type.GetField("invulnerableUntil",Private).SetValue(turn,9999f);
        int peak=0;var cannonVariants=new System.Collections.Generic.HashSet<int>();bool sawShield=false,sawFreeSpiral=false;
        for(int furyTurn=0;furyTurn<3;furyTurn++)
        {
            for(int i=0;i<Mathf.CeilToInt(FirstBattleTurn.FuryDurationBudget/.02f)+1;i++)
            {
                turn.Tick(.02f);peak=Mathf.Max(peak,turn.ActiveProjectiles);
                if(turn.ShieldMode){sawShield=true;Check(!turn.CanMove,"Fury shield did not anchor the soul.");}
                if(turn.FuryCannonVolleys>0&&turn.Phase==FirstBattleTurn.TurnPhase.Enemy)
                {sawFreeSpiral=true;Check(turn.CanMove,"Fury spiral left the shield movement lock enabled.");}
            }
            Check(turn.Phase==FirstBattleTurn.TurnPhase.Player&&turn.ActiveProjectiles==0,"Fury did not drain attacks and return the player's turn.");
            Check(turn.FuryGuardSpearsReleased==20&&turn.FuryCannonVolleys==3&&turn.FuryRingShots==40,"Fury omitted guard projectiles, spiral volleys or sequential ring blasts.");
            cannonVariants.Add(turn.FuryCannonVariant);
            if(furyTurn<2)
            {
                start.Invoke(turn,null);
                Check((float)type.GetField("furyAt",Private).GetValue(turn)==activated&&turn.CanMove,"Transformation replayed at the next fury turn.");
            }
        }
        Check(turn.FuryPatternVariety==14&&turn.FuryWavesReleased>=24&&peak>=8&&peak<64,"Expanded fury repertoire, challenge density or pool budget failed.");
        Check(sawShield&&sawFreeSpiral&&cannonVariants.Count==3,"Guard or one of the three spiral variants failed.");
        ValidateFurySpiralCollision(turn);
        ValidateFuryMovementAndRing(turn);
        for(int boss=0;boss<3;boss++)
        {
            turn.Begin();for(int i=0;i<3;i++)turn.BossHealth[i]=i==boss?6:0;
            type.GetField("target",Private).SetValue(turn,boss);type.GetField("timing",Private).SetValue(turn,1.15f);
            type.GetProperty("Phase").SetValue(turn,FirstBattleTurn.TurnPhase.Timing);
            type.GetMethod("Strike",Private).Invoke(turn,null);
            Check(turn.LastStrikeWasFinal&&turn.LastBossHitClip==heavy,"Final blow did not substitute heavy sound for boss "+boss);
            float now=(float)type.GetField("clock",Private).GetValue(turn),until=(float)type.GetField("resultUntil",Private).GetValue(turn);
            Check(until-now>=heavy.length,"Victory transition would truncate heavy impact.");
            turn.Tick(Mathf.Max(2,heavy.length+.2f));Check(turn.Phase==FirstBattleTurn.TurnPhase.Victory,"Final boss did not reach victory.");
        }
        turn.Begin();Check(!turn.MarcoFuryActive&&!turn.LastStrikeWasFinal&&turn.FuryWavesReleased==0,"Retry retained fury / final-hit state.");
        type.GetField("target",Private).SetValue(turn,0);type.GetField("timing",Private).SetValue(turn,.575f);
        type.GetProperty("Phase").SetValue(turn,FirstBattleTurn.TurnPhase.Timing);type.GetMethod("Strike",Private).Invoke(turn,null);
        Check(!turn.LastStrikeWasFinal&&turn.LastBossHitClip!=heavy,"Ordinary hits incorrectly use the final blow sound.");
        var menu=UnityEngine.Object.FindAnyObjectByType<MainMenuSequence>();
        var presentation=(BattlePresentation)typeof(MainMenuSequence).GetMethod("EnsurePresentation",Private).Invoke(menu,null);
        presentation.ShowVictoryTransition(riser.length);presentation.Evaluate(riser.length*.5f);
        Check(presentation.Current==BattlePresentation.Screen.VictoryTransition,"Victory transition did not precede the victory screen.");
        presentation.ShowOutcome(true);Check(presentation.Current==BattlePresentation.Screen.Victory,"Victory screen missing after transition.");
        presentation.ShowCredits();Check(presentation.Current==BattlePresentation.Screen.Credits,"Credits missing after victory.");presentation.Hide();
        Debug.Log("BATTLETIME_MARCO_FURY_PASS: one-time trigger, 14 patterns, 20 fury guard projectiles/turn, 3 spiral variants x 3 volleys, 20-head ring x 40 blasts, peak="+peak+", clean handoff, retry reset, heavy="+heavy.length+"s, riser="+riser.length+"s.");
    }
    private static void ValidateFurySpiralCollision(FirstBattleTurn turn)
    {
        var type=typeof(FirstBattleTurn);var clock=type.GetField("clock",Private);var invulnerable=type.GetField("invulnerableUntil",Private);
        var tick=type.GetMethod("TickFuryCannons",Private);
        var soul=(SoulSpriteGraphic)type.GetField("soul",Private).GetValue(turn);
        var arena=(RectTransform)type.GetField("arena",Private).GetValue(turn);
        var heads=(UnityEngine.UI.RawImage[])type.GetField("cannonHeads",Private).GetValue(turn);
        for(int variant=0;variant<3;variant++)
        {
            type.GetProperty("Phase").SetValue(turn,FirstBattleTurn.TurnPhase.Enemy);
            type.GetMethod("BeginFuryCannons",Private).Invoke(turn,null);
            type.GetProperty("FuryCannonVariant").SetValue(turn,variant);
            clock.SetValue(turn,(float)type.GetField("furyStageAt",Private).GetValue(turn)+1.35f);
            invulnerable.SetValue(turn,9999f);tick.Invoke(turn,new object[]{0f});
            Vector2 first=heads[0].rectTransform.anchoredPosition-arena.anchoredPosition;
            Vector2 second=heads[1].rectTransform.anchoredPosition-arena.anchoredPosition;
            Vector2 safe=(first.normalized+second.normalized).normalized*110;
            type.GetProperty("Health").SetValue(turn,20);invulnerable.SetValue(turn,0f);
            soul.rectTransform.anchoredPosition=arena.anchoredPosition+safe;tick.Invoke(turn,new object[]{0f});
            Check(turn.Health==20,"Spiral left no safe sector between adjacent rays: "+variant);
            soul.rectTransform.anchoredPosition=arena.anchoredPosition+first.normalized*110;tick.Invoke(turn,new object[]{0f});
            Check(turn.Health<20,"Visible fury beam did not damage the soul: "+variant);
            invulnerable.SetValue(turn,9999f);clock.SetValue(turn,(float)clock.GetValue(turn)+.05f);tick.Invoke(turn,new object[]{.05f});
            float step=Vector2.Distance(first,heads[0].rectTransform.anchoredPosition-arena.anchoredPosition);
            Check(step>1&&step<15,"Rotating cannon snapped or stopped between frames: "+variant);
        }
        Debug.Log("BATTLETIME_FURY_SPIRAL_COLLISION_PASS: 3 variants, visible ray hits, safe adjacent sectors, continuous rotation.");
    }
    private static void ValidateFuryMovementAndRing(FirstBattleTurn turn)
    {
        var type=typeof(FirstBattleTurn);var clock=type.GetField("clock",Private);var invulnerable=type.GetField("invulnerableUntil",Private);
        var intro=(BattleIntroSequence)type.GetField("intro",Private).GetValue(turn);
        var soul=(SoulSpriteGraphic)type.GetField("soul",Private).GetValue(turn);var arena=(RectTransform)type.GetField("arena",Private).GetValue(turn);
        bool ready=intro.IsBattleReady;typeof(BattleIntroSequence).GetProperty("IsBattleReady").SetValue(intro,true);
        try
        {
            turn.Begin();turn.BossHealth[0]=turn.BossHealth[2]=0;type.GetMethod("StartEnemy",Private).Invoke(turn,null);
            clock.SetValue(turn,(float)type.GetField("furyTransformUntil",Private).GetValue(turn)+.1f);
            type.GetMethod("BeginFuryGuard",Private).Invoke(turn,null);
            Check(!intro.MoveSoul(Vector2.right,.1f),"Guard did not lock actual soul movement.");
            type.GetMethod("BeginFuryCannons",Private).Invoke(turn,null);
            // Reproduce stale legacy flags: they must not relock a free fury attack.
            type.GetField("specialStarted",Private).SetValue(turn,true);type.GetField("marcoGuard",Private).SetValue(turn,true);type.GetField("specialBoss",Private).SetValue(turn,1);
            Check(turn.CanMove&&!turn.ShieldMode&&intro.MoveSoul(Vector2.right,.1f),"Soul stayed locked after guard -> blasters.");
            Vector2 moved=soul.rectTransform.anchoredPosition;
            type.GetMethod("ReadShieldInput",Private).Invoke(turn,null);
            Check(Vector2.Distance(moved,soul.rectTransform.anchoredPosition)<.01f,"Stale shield callback recentered the soul after release.");
            type.GetMethod("BeginFuryRing",Private).Invoke(turn,null);
            Check(intro.MoveSoul(Vector2.up,.1f),"Soul stayed locked in the new circular blaster attack.");
            var stage=type.GetField("furyStage",Private);stage.SetValue(turn,Enum.Parse(stage.FieldType,"Salvos"));type.GetMethod("EndSpecialAttack",Private).Invoke(turn,null);
            Check(intro.MoveSoul(Vector2.left,.1f),"Soul stayed locked after guard -> ordinary attack.");
            type.GetMethod("BeginFuryRing",Private).Invoke(turn,null);
            float at=(float)type.GetField("furyStageAt",Private).GetValue(turn);clock.SetValue(turn,at+1f);invulnerable.SetValue(turn,9999f);
            var tick=type.GetMethod("TickFuryRing",Private);tick.Invoke(turn,new object[]{0f});
            var heads=(UnityEngine.UI.RawImage[])type.GetField("furyRingHeads",Private).GetValue(turn);
            int first=0;for(int i=1;i<heads.Length;i++)if((float)type.GetMethod("RingFireAt",Private).Invoke(turn,new object[]{i,0})<(float)type.GetMethod("RingFireAt",Private).Invoke(turn,new object[]{first,0}))first=i;
            Vector2 radial=(heads[first].rectTransform.anchoredPosition-arena.anchoredPosition).normalized;
            type.GetProperty("Health").SetValue(turn,20);invulnerable.SetValue(turn,0f);
            soul.rectTransform.anchoredPosition=arena.anchoredPosition+new Vector2(-radial.y,radial.x)*110;tick.Invoke(turn,new object[]{0f});
            Check(turn.Health==20,"Ring had no safe perpendicular sector.");
            soul.rectTransform.anchoredPosition=arena.anchoredPosition+radial*100;tick.Invoke(turn,new object[]{0f});
            Check(turn.Health<20,"Circular blaster's visible beam did not damage the soul.");
            Canvas.ForceUpdateCanvases();
            Check(heads.Length==20,"Circular blaster attack did not build the full ring.");
            turn.Begin();type.GetField("specialStarted",Private).SetValue(turn,true);type.GetField("marcoGuard",Private).SetValue(turn,true);type.GetField("specialBoss",Private).SetValue(turn,1);
            Check(!intro.MoveSoul(Vector2.right,.1f),"Ordinary shield phase did not lock movement.");
            type.GetMethod("EndSpecialAttack",Private).Invoke(turn,null);
            Check(intro.MoveSoul(Vector2.right,.1f),"Ordinary special retained movement lock after ending.");
            Debug.Log("BATTLETIME_FURY_MOVEMENT_RING_PASS: real movement guard -> spiral/ring/ordinary, stale flags and recentering guarded, 20 heads, safe sector and beam hit.");
        }
        finally{typeof(BattleIntroSequence).GetProperty("IsBattleReady").SetValue(intro,ready);}
    }
    private static void ValidateAttackRendererLifecycle()
    {
        string failure=null;
        Application.LogCallback log=(text,stack,type)=>{if(type==LogType.Exception||type==LogType.Error)failure=text;};
        Application.logMessageReceived+=log;
        try
        {
            for(int cycle=0;cycle<5;cycle++)
            {
                var root=new GameObject("Attack Renderer Regression",typeof(RectTransform),typeof(Canvas));
                try
                {
                    root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                    var mask=new GameObject("Mask",typeof(RectTransform),typeof(UnityEngine.UI.RectMask2D));mask.transform.SetParent(root.transform,false);
                    var node=new GameObject("Attack Timing",typeof(RectTransform));node.transform.SetParent(mask.transform,false);
                    var face=node.AddComponent<AttackTimingGraphic>();
                    Check(face.GetComponent<CanvasRenderer>()!=null,"Custom attack graphic did not require its renderer.");
                    Canvas.ForceUpdateCanvases();node.SetActive(false);Canvas.ForceUpdateCanvases();node.SetActive(true);Canvas.ForceUpdateCanvases();
                }
                finally{root.SetActive(false);UnityEngine.Object.DestroyImmediate(root);Canvas.ForceUpdateCanvases();}
                Check(failure==null,"Attack renderer lifecycle error: "+failure);
            }
        }
        finally{Application.logMessageReceived-=log;}
        Debug.Log("BATTLETIME_ATTACK_RENDERER_PASS: five creation, mask clipping, disable/enable and destruction cycles.");
    }
    private static void ValidateInventoryAndTargets(FirstBattleTurn turn)
    {
        var beginPlayer=typeof(FirstBattleTurn).GetMethod("BeginPlayer",Private);
        var frame=typeof(FirstBattleTurn).GetField("lastActionFrame",Private);
        beginPlayer.Invoke(turn,null);
        turn.RequestHeal();turn.SelectItem(1);turn.CancelCommand();
        Check(turn.Phase==FirstBattleTurn.TurnPhase.Player&&turn.Potions==3&&turn.Health==20,"Cancel inventory changed battle resources.");
        turn.RequestHeal();turn.SelectItem(0);frame.SetValue(turn,-1);turn.UseSelectedItem();
        Check(turn.Phase==FirstBattleTurn.TurnPhase.Items&&turn.Potions==3,"Full-health use wasted an item.");
        turn.CancelCommand();
        foreach(int item in new[]{2,1,0})
        {
            typeof(FirstBattleTurn).GetProperty("Health").SetValue(turn,1);
            beginPlayer.Invoke(turn,null);turn.RequestHeal();turn.SelectItem(item);frame.SetValue(turn,-1);turn.UseSelectedItem();
            Check(turn.Health==(item==2?6:item==1?11:20),"Incorrect recovery or missing max-health cap for item "+item);
            int remaining=turn.Potions;turn.UseSelectedItem();
            Check(turn.Potions==remaining&&turn.Phase==FirstBattleTurn.TurnPhase.Result,"Item could be consumed twice or did not end the turn.");
        }
        beginPlayer.Invoke(turn,null);turn.RequestHeal();
        Check(turn.Potions==0&&turn.Phase==FirstBattleTurn.TurnPhase.Items,"Empty inventory did not remain inspectable.");
        turn.UseSelectedItem();turn.CancelCommand();
        Check(turn.Potions==0&&turn.Phase==FirstBattleTurn.TurnPhase.Player,"Empty inventory could consume an item or could not be closed.");
        turn.BossHealth[0]=0;turn.BossHealth[1]=36;frame.SetValue(turn,-1);turn.RequestAttack();
        Check(turn.Phase==FirstBattleTurn.TurnPhase.Target,"Target list did not open.");
        turn.ChooseTarget(2);
        Check(turn.Phase==FirstBattleTurn.TurnPhase.Target&&turn.BossHealth[2]==54,"Inspecting a target attacked immediately.");
        turn.ChooseTarget(0);
        Check((int)typeof(FirstBattleTurn).GetField("target",Private).GetValue(turn)==2,"Defeated boss remained selectable.");
        turn.CancelCommand();
        Check(turn.Phase==FirstBattleTurn.TurnPhase.Player,"Target cancellation consumed the turn.");
        Debug.Log("BATTLETIME_INVENTORY_TARGETS_PASS: inspect/cancel, three unique items, tea +5, cookies +10, full heal, no double use, empty inventory and defeated-target guard.");
    }
}
