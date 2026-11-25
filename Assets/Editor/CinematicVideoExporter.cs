using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BattleTime.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CinematicVideoExporter
{
    private const int Fps=60, Frames=780, Width=1280, Height=720;
    [MenuItem("BattleTime/Export 13s cinematic AVI")]
    public static void Export()
    {
        if(EditorApplication.isPlaying) throw new Exception("Stop Play Mode before exporting.");
        var motionShader=Resources.Load<Shader>("UI/CinematicMotion");
        if(motionShader==null || !motionShader.isSupported || ShaderUtil.ShaderHasError(motionShader))
            throw new Exception("Cinematic motion shader failed validation.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(MainMenuSceneBuilder.ScenePath);
        var intro=UnityEngine.Object.FindAnyObjectByType<BattleIntroSequence>();
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        typeof(BattleIntroSequence).GetMethod("Build",flags).Invoke(intro,null);
        var shot=intro.GetComponentInChildren<ThroneCinematic>();
        if(shot==null || !shot.AssetsReady) throw new Exception("Cinematic sheets are missing.");
        var render=typeof(BattleIntroSequence).GetMethod("RenderAt",flags);
        var canvas=shot.GetComponentInParent<Canvas>();
        var cameraObject=new GameObject("Cinematic Export Camera",typeof(Camera));
        var camera=cameraObject.GetComponent<Camera>(); camera.orthographic=true;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
        camera.transform.position=new Vector3(0,0,-10); camera.orthographicSize=540;
        var target=new RenderTexture(Width,Height,24);target.Create();camera.targetTexture=target;
        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
        var image=new Texture2D(Width,Height,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        var soul=intro.SoulRect.GetComponent<SoulSpriteGraphic>();
        typeof(SoulSpriteGraphic).GetMethod("Awake",flags).Invoke(soul,null);
        Directory.CreateDirectory("Docs/Cinematic");
        try
        {
            using(var avi=new MjpegAvi("Docs/Cinematic/BattleTime_Intro_13s.avi",Width,Height,Fps,Frames))
            {
                for(int frame=0;frame<Frames;frame++)
                {
                    render.Invoke(intro,new object[]{frame/(double)Fps});
                    typeof(SoulSpriteGraphic).GetMethod("LateUpdate",flags).Invoke(soul,null);
                    Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,Width,Height),0,0);image.Apply();
                    avi.WriteFrame(image.EncodeToJPG(88));
                    if(frame%60==0)
                    {
                        File.WriteAllBytes($"Docs/Cinematic/shot_{frame/60:00}.jpg",image.EncodeToJPG(90));
                        EditorUtility.DisplayProgressBar("BattleTime cinematic","Rendering exact 13-second sequence",frame/(float)Frames);
                    }
                }
            }
            Debug.Log("BATTLETIME_CINEMATIC_VIDEO_PASS: Docs/Cinematic/BattleTime_Intro_13s.avi, 780 frames, 60 fps, 13.000 seconds. Silent review video; game music remains DSP-synchronized.");
        }
        finally
        {
            EditorUtility.ClearProgressBar();RenderTexture.active=previous;camera.targetTexture=null;
            target.Release();UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(cameraObject);UnityEngine.Object.DestroyImmediate(canvas.gameObject);
        }
    }

    // Portable MJPEG AVI export avoids external encoders and preserves the exact
    // rational frame count. This review video is silent; runtime retains music.
    private sealed class MjpegAvi:IDisposable
    {
        private readonly BinaryWriter writer;
        private readonly long riffSize,moviSize,moviOrigin;
        private readonly List<(uint offset,uint size)> index=new List<(uint,uint)>();
        public MjpegAvi(string path,int width,int height,int fps,int frames)
        {
            writer=new BinaryWriter(File.Create(path));Tag("RIFF");riffSize=writer.BaseStream.Position;writer.Write(0);Tag("AVI ");
            long hdrl=List("hdrl");Tag("avih");writer.Write(56);
            writer.Write(1000000/fps);writer.Write(0);writer.Write(0);writer.Write(0x10);writer.Write(frames);
            writer.Write(0);writer.Write(1);writer.Write(width*height*3);writer.Write(width);writer.Write(height);
            for(int i=0;i<4;i++)writer.Write(0);
            long strl=List("strl");Tag("strh");writer.Write(56);Tag("vids");Tag("MJPG");
            writer.Write(0);writer.Write((ushort)0);writer.Write((ushort)0);writer.Write(0);
            writer.Write(1);writer.Write(fps);writer.Write(0);writer.Write(frames);writer.Write(width*height*3);
            writer.Write(-1);writer.Write(0);writer.Write((short)0);writer.Write((short)0);writer.Write((short)width);writer.Write((short)height);
            Tag("strf");writer.Write(40);writer.Write(40);writer.Write(width);writer.Write(height);
            writer.Write((ushort)1);writer.Write((ushort)24);Tag("MJPG");writer.Write(width*height*3);
            for(int i=0;i<4;i++)writer.Write(0);
            End(strl);End(hdrl);moviSize=List("movi");moviOrigin=writer.BaseStream.Position-4;
        }
        public void WriteFrame(byte[] jpeg)
        {
            uint offset=(uint)(writer.BaseStream.Position-moviOrigin);Tag("00dc");writer.Write(jpeg.Length);writer.Write(jpeg);
            if((jpeg.Length&1)!=0)writer.Write((byte)0);index.Add((offset,(uint)jpeg.Length));
        }
        public void Dispose()
        {
            End(moviSize);Tag("idx1");writer.Write(index.Count*16);
            foreach(var entry in index){Tag("00dc");writer.Write(0x10);writer.Write(entry.offset);writer.Write(entry.size);}
            End(riffSize);writer.Dispose();
        }
        private void Tag(string tag)=>writer.Write(Encoding.ASCII.GetBytes(tag));
        private long List(string kind){Tag("LIST");long size=writer.BaseStream.Position;writer.Write(0);Tag(kind);return size;}
        private void End(long size){long end=writer.BaseStream.Position;writer.BaseStream.Position=size;writer.Write((uint)(end-size-4));writer.BaseStream.Position=end;}
    }
}
