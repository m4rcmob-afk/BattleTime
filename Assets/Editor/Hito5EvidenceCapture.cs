using System;
using System.Reflection;
using BattleTime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Hito5EvidenceCapture
{
    static Hito5EvidenceCapture(){EditorApplication.update+=Tick;}
    [MenuItem("BattleTime/Capture Hito 5 report evidence")]
    public static void Start()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play before the evidence capture.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(MainMenuSceneBuilder.ScenePath);
        Next(1);EditorApplication.isPlaying=true;
    }
    private static void Next(int step){SessionState.SetInt("BattleTime.ReportCapture",step);SessionState.SetFloat("BattleTime.ReportAt",Time.unscaledTime);}
    private static void Shot(string label){System.IO.Directory.CreateDirectory("Docs/Previews/Hito5");ScreenCapture.CaptureScreenshot("Docs/Previews/Hito5/"+label+".png");}
    private static void Tick()
    {
        int step=SessionState.GetInt("BattleTime.ReportCapture",0);if(step==0||!EditorApplication.isPlaying)return;
        Application.runInBackground=true;
        try
        {
            var menu=UnityEngine.Object.FindAnyObjectByType<MainMenuSequence>();if(menu==null)return;
            var intro=menu.GetComponent<BattleIntroSequence>();var turn=intro.Combat;
            float age=Time.unscaledTime-SessionState.GetFloat("BattleTime.ReportAt",Time.unscaledTime);
            if(step==1 && menu.Phase=="Menu"){Shot("01_Menu");Next(2);}
            else if(step==2 && age>.3f){menu.SelectSection(1);Next(3);}
            else if(step==3 && menu.Phase=="Section" && age>2){Shot("02_Options");Debug.Log("BATTLETIME_REPORT_AUDIO options="+menu.MusicSource.clip.name+" playing="+menu.MusicSource.isPlaying);Next(4);}
            else if(step==4 && age>.3f){menu.ReturnToMenu();Next(5);}
            else if(step==5 && menu.Phase=="Menu"){menu.SelectSection(0);Next(6);}
            else if(step==6 && menu.Phase=="Cinematic" && AudioSettings.dspTime-intro.ScheduledStart>4){Shot("03_Cinematic");Next(7);}
            else if(step==7 && menu.Phase=="Battle"){Next(8);}
            else if(step==8 && age>3){Shot("04_Defense");Debug.Log("BATTLETIME_REPORT_AUDIO battle="+menu.MusicSource.clip.name+" playing="+menu.MusicSource.isPlaying);Next(9);}
            else if(step==9 && turn.Phase==FirstBattleTurn.TurnPhase.Player){Shot("05_PlayerTurn");Next(10);}
            else if(step==10 && age>.3f){turn.RequestAttack();Next(11);}
            else if(step==11 && age>.3f){Shot("06_Target");Next(12);}
            else if(step==12 && age>.3f){menu.ReturnToMenu();Next(13);}
            else if(step==13 && menu.Phase=="Menu"){menu.SelectSection(2);Next(14);}
            else if(step==14 && menu.Phase=="Section" && age>18){Shot("07_Credits");Debug.Log("BATTLETIME_REPORT_AUDIO credits="+menu.MusicSource.clip.name+" playing="+menu.MusicSource.isPlaying);Next(15);}
            else if(step==15 && age>.3f){menu.ReturnToMenu();Next(16);}
            else if(step==16 && menu.Phase=="Menu"){Debug.Log("BATTLETIME_REPORT_CAPTURE_PASS");Next(0);}
            if(age>180)throw new Exception("Evidence capture timed out at "+step+" phase="+menu.Phase);
        }
        catch(Exception e){Next(0);Debug.LogException(e);}
    }
}
