using System;
using System.Reflection;
using BattleTime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class EndingFlowValidation
{
    private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static EndingFlowValidation(){EditorApplication.update+=Step;}
    [MenuItem("BattleTime/Validate animated endings and credits")]
    public static void Run()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play before starting the ending flow validation.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(MainMenuSceneBuilder.ScenePath);
        SessionState.SetInt("BattleTime.EndingTest",1);SessionState.SetFloat("BattleTime.EndingTestAt",0);
        SessionState.SetBool("BattleTime.EndingSoulShot",false);
        EditorApplication.isPlaying=true;
    }
    private static void Step()
    {
        int step=SessionState.GetInt("BattleTime.EndingTest",0);if(step==0||!EditorApplication.isPlaying)return;
        try
        {
            var menu=UnityEngine.Object.FindAnyObjectByType<MainMenuSequence>();if(menu==null)return;
            var intro=menu.GetComponent<BattleIntroSequence>();var turn=intro.Combat;var view=menu.Presentation;
            float age=Time.unscaledTime-SessionState.GetFloat("BattleTime.EndingTestAt",Time.unscaledTime);
            if(step==3 && age>.9f && !SessionState.GetBool("BattleTime.EndingSoulShot",false))
            {Capture("SoulFracture");SessionState.SetBool("BattleTime.EndingSoulShot",true);}
            if(step==1 && menu.Phase=="Menu"){menu.SelectSection(0);Next(2);}
            else if(step==2 && menu.Phase=="Battle")
            {Capture("HUD");Next(14);}
            else if(step==14 && age>.3f){Kill(turn);Next(3);}
            else if(step==3 && view!=null && view.ChoicesReady)
            {
                Check(turn.Phase==FirstBattleTurn.TurnPhase.Defeat,"Defeat was not entered.");
                Check(menu.MusicSource.clip==Resources.Load<AudioClip>("Audio/GameOver")&&menu.MusicSource.isPlaying&&menu.MusicSource.loop,"Game Over music did not continue through defeat choices.");
                var heading=(PixelWordGraphic)typeof(BattlePresentation).GetField("headline",Private).GetValue(view);
                Check(heading.GetComponent<CanvasRenderer>()!=null,"Pixel title renderer is missing.");
                var mesh=heading.canvasRenderer.GetMesh();Check(mesh!=null && mesh.vertexCount>0,"Pixel title mesh is empty.");
                Capture("Defeat");view.Retry();Next(4);
            }
            else if(step==4 && menu.Phase=="Battle")
            {
                Check(intro.IsBattleReady&&turn.Health==20&&turn.Potions==3&&turn.BossHealth[0]==54,"Retry did not reset encounter.");
                Check(turn.Phase==FirstBattleTurn.TurnPhase.Enemy,"Retry did not skip directly to playable battle.");
                Check(menu.MusicSource.clip==menu.sectionMusic[0]&&menu.MusicSource.isPlaying,"Retry battle music failed.");
                Next(15);
            }
            else if(step==15 && age>.3f){Kill(turn);Next(5);}
            else if(step==5 && view.ChoicesReady){view.Exit();Next(6);}
            else if(step==6 && menu.Phase=="Title")
            {Capture("OpeningReplay");Debug.Log("BATTLETIME_ENDING_OPENING_REPLAY_PASS");Next(7);}
            else if(step==7 && menu.Phase=="Menu"){menu.SelectSection(2);Next(8);}
            else if(step==8 && menu.Phase=="Section" && view.Current==BattlePresentation.Screen.Credits)
            {
                Check(menu.MusicSource.clip==menu.sectionMusic[2]&&menu.MusicSource.isPlaying,"Menu credits music failed.");
                if(age<8)return;Capture("MenuCredits");menu.ReturnToMenu();Next(9);
            }
            else if(step==9 && menu.Phase=="Menu"){menu.SelectSection(0);Next(10);}
            else if(step==10 && menu.Phase=="Battle")
            {
                for(int i=0;i<3;i++)turn.BossHealth[i]=0;
                typeof(FirstBattleTurn).GetMethod("Finish",Private).Invoke(turn,new object[]{true});Next(11);
            }
            else if(step==11 && age>2 && menu.Phase=="Outcome")
            {Check(view.Current==BattlePresentation.Screen.Victory,"Victory screen failed.");Capture("Victory");Next(12);}
            else if(step==12 && menu.Phase=="Section" && view.Current==BattlePresentation.Screen.Credits)
            {
                Check(menu.MusicSource.clip==menu.sectionMusic[2],"Victory did not switch to credits music.");
                if(age<13)return;Capture("VictoryCredits");Next(16);
            }
            else if(step==16 && age>.3f)
            {
                typeof(BattlePresentation).GetField("creditsTime",Private).SetValue(view,49f);view.Evaluate(49);Next(17);
            }
            else if(step==17 && age>.3f)
            {
                var roll=(RectTransform)typeof(BattlePresentation).GetField("roll",Private).GetValue(view);
                var thanks=(RectTransform)roll.Find("Thanks");
                float y=((RectTransform)roll.parent).InverseTransformPoint(thanks.position).y;
                Check(Mathf.Abs(y)<100,"Credits final thanks did not settle in the viewport.");
                Capture("CreditsThanks");menu.ReturnToMenu();Next(13);
            }
            else if(step==13 && menu.Phase=="Menu")
            {Debug.Log("BATTLETIME_ENDING_FLOW_PASS defeat choices, full retry reset without cinematic, opening replay, victory lift, both animated credits and music validated.");Next(0);}
            if(age>65)throw new Exception("Ending flow timed out at step "+step+" phase="+menu.Phase);
        }
        catch(Exception e){Next(0);Debug.LogException(e);}
    }
    private static void Kill(FirstBattleTurn turn)
    {for(int i=0;i<10;i++)typeof(FirstBattleTurn).GetMethod("Damage",Private).Invoke(turn,null);}
    private static void Next(int step){SessionState.SetInt("BattleTime.EndingTest",step);SessionState.SetFloat("BattleTime.EndingTestAt",Time.unscaledTime);}
    private static void Check(bool result,string reason){if(!result)throw new Exception(reason);}
    private static void Capture(string name)
    {System.IO.Directory.CreateDirectory("Docs/Previews/Endings");ScreenCapture.CaptureScreenshot("Docs/Previews/Endings/"+name+".png");}
}
