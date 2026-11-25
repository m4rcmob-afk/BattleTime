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
            turn.Begin();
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
            typeof(FirstBattleTurn).GetMethod("Strike",Private).Invoke(turn,null);
            Check(turn.BossHealth[0]==36,"Perfect hit did not apply 18 damage to selected boss.");
            for(int i=0;i<3;i++)turn.BossHealth[i]=0;
            turn.Tick(2);
            Check(turn.Phase==FirstBattleTurn.TurnPhase.Victory,"All defeated bosses did not produce victory.");
            turn.Begin();
            for(int i=0;i<10;i++)typeof(FirstBattleTurn).GetMethod("Damage",Private).Invoke(turn,null);
            Check(turn.Phase==FirstBattleTurn.TurnPhase.Defeat && turn.Health==0 && turn.ActiveProjectiles==0,"Lethal damage did not stop the turn.");
            turn.Begin();
            Check(turn.Health==20 && turn.Potions==3 && turn.BossHealth[0]==54,"Retry did not reset battle state.");
            var catalog=new System.Collections.Generic.HashSet<FirstBattleTurn.AttackPattern>();
            int density=0;
            for(int wave=0;wave<4;wave++)
            {
                typeof(FirstBattleTurn).GetField("invulnerableUntil",Private).SetValue(turn,9999f);
                for(int tick=0;tick<Mathf.CeilToInt(FirstBattleTurn.EnemyDuration/.02f)+2;tick++)
                { turn.Tick(.02f);density=Mathf.Max(density,turn.ActiveProjectiles); }
                Check(turn.Phase==FirstBattleTurn.TurnPhase.Player && turn.ActiveProjectiles==0,"Variant wave did not clear.");
                foreach(var pattern in (System.Collections.Generic.HashSet<FirstBattleTurn.AttackPattern>)typeof(FirstBattleTurn).GetField("visited",Private).GetValue(turn))catalog.Add(pattern);
                if(wave<3)typeof(FirstBattleTurn).GetMethod("StartEnemy",Private).Invoke(turn,null);
            }
            Check(catalog.Count==12,"The four-round repertoire did not cover all 12 attack families.");
            Check(density<128 && density>=10,"Projectile density budget failed.");
            Debug.Log("BATTLETIME_PATTERN_CATALOG_PASS families="+catalog.Count+" peak="+density+" blue/orange movement rules passed.");
            Debug.Log("BATTLETIME_FIRST_TURN_PASS: collision cores, simultaneous-hit guard, patterned enemy wave, clean player handoff, healing, target/timed damage, repeat, defeat, victory and retry validated.");
        }
        finally{UnityEngine.Object.DestroyImmediate(turn.gameObject);}
    }
    private static void Check(bool valid,string message){if(!valid)throw new Exception(message);}
}
