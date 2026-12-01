using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BattleTime.UI
{
    // One shared presentation for the two endings and both credit entry points.
    public sealed class BattlePresentation:MonoBehaviour
    {
        public const float SoulFractureDelay=.35f;
        public enum Screen { Hidden, Defeat, Victory, Credits, VictoryTransition }
        public Screen Current {get;private set;}
        public bool ChoicesReady=>Current==Screen.Defeat && time>=3.1f;
        public float CreditsProgress=>Mathf.Clamp01(creditsTime/49);
        private MainMenuSequence owner;
        private GameObject root,outcome,credits;
        private CanvasGroup outcomeGroup,choiceGroup;
        private RectTransform outcomeRect,roll;
        private PresentationSheetPlayer soul,crest,creditCrest;
        private Texture2D defeatSheet,victorySheet;
        private PixelWordGraphic headline;
        private Text subtitle,creditHint;
        private Button retry,exit;
        private Image veil,background;
        private float victoryTransitionDuration=1;
        private float time,creditsTime;
        private bool paused,transitioning;
        private readonly RectTransform[] motes=new RectTransform[28];
        private readonly RawImage[] cast=new RawImage[4];
        private readonly AtlasFrameBlender[] castBlend=new AtlasFrameBlender[4];
        public void Initialize(MainMenuSequence menu)
        {
            owner=menu;if(root!=null)return;
            root=BattleUI.Node("Ending and Animated Credits",transform,Vector2.zero,Vector2.zero);
            var canvas=root.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=60;
            var scaler=root.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;root.AddComponent<GraphicRaycaster>();
            var black=BattleUI.Image("Black",root.transform,Vector2.zero,Vector2.zero,Color.black);
            background=black;
            black.rectTransform.anchorMin=Vector2.zero;black.rectTransform.anchorMax=Vector2.one;black.rectTransform.offsetMin=black.rectTransform.offsetMax=Vector2.zero;black.raycastTarget=true;
            for(int i=0;i<motes.Length;i++)
            {
                var m=BattleUI.Image("Drifting Light",root.transform,Vector2.zero,Vector2.one*(i%3+2),new Color(1,.72f,.2f,.22f));
                motes[i]=m.rectTransform;
            }
            outcome=BattleUI.Node("Outcome",root.transform,Vector2.zero,new Vector2(1500,900));outcomeRect=(RectTransform)outcome.transform;
            outcomeGroup=outcome.AddComponent<CanvasGroup>();
            soul=BattleUI.Node("Soul Fracture",outcome.transform,new Vector2(0,185),new Vector2(280,280)).AddComponent<RawImage>().gameObject.AddComponent<PresentationSheetPlayer>();
            crest=BattleUI.Node("Winged Soul",outcome.transform,new Vector2(0,210),new Vector2(410,410)).AddComponent<RawImage>().gameObject.AddComponent<PresentationSheetPlayer>();
            headline=BattleUI.Node("Outcome Title",outcome.transform,new Vector2(0,0),new Vector2(1150,130)).AddComponent<PixelWordGraphic>();headline.raycastTarget=false;
            subtitle=BattleUI.Label("Outcome Message","",outcome.transform,new Vector2(0,-125),new Vector2(1150,100),30,BattleUI.Muted);
            var choices=BattleUI.Node("Defeat Choices",outcome.transform,new Vector2(0,-260),new Vector2(720,80));choiceGroup=choices.AddComponent<CanvasGroup>();
            retry=BattleUI.Button("REINICIAR",choices.transform,new Vector2(-190,0),new Vector2(340,76),Retry);
            exit=BattleUI.Button("SALIR",choices.transform,new Vector2(190,0),new Vector2(340,76),Exit);
            var nav=new Navigation{mode=Navigation.Mode.Explicit,selectOnRight=exit};retry.navigation=nav;
            nav=new Navigation{mode=Navigation.Mode.Explicit,selectOnLeft=retry};exit.navigation=nav;
            defeatSheet=Resources.Load<Texture2D>("Presentation/SoulDefeat_v1");victorySheet=Resources.Load<Texture2D>("Presentation/VictoryCrest_v1");
            BuildCredits();
            veil=BattleUI.Image("Transition Veil",root.transform,Vector2.zero,Vector2.zero,Color.clear);
            veil.rectTransform.anchorMin=Vector2.zero;veil.rectTransform.anchorMax=Vector2.one;veil.rectTransform.offsetMin=veil.rectTransform.offsetMax=Vector2.zero;
            Hide();
        }
        public void ShowOutcome(bool won)
        {
            background.color=Color.black;
            time=0;transitioning=false;Current=won?Screen.Victory:Screen.Defeat;root.SetActive(true);outcome.SetActive(true);credits.SetActive(false);
            outcomeRect.anchoredPosition=Vector2.zero;outcomeGroup.alpha=1;veil.color=Color.clear;
            soul.gameObject.SetActive(!won);crest.gameObject.SetActive(won);
            headline.text=won?"VICTORIA":"GAME OVER";headline.color=new Color(won?1:.95f,won?.79f:.95f,won?.23f:1,0);
            subtitle.text="";subtitle.color=BattleUI.Muted;choiceGroup.gameObject.SetActive(!won);choiceGroup.alpha=0;choiceGroup.interactable=choiceGroup.blocksRaycasts=false;
            EventSystem.current?.SetSelectedGameObject(null);Evaluate(0);
        }
        public void ShowCredits()
        {
            background.color=Color.black;
            Current=Screen.Credits;time=creditsTime=0;paused=false;transitioning=false;root.SetActive(true);outcome.SetActive(false);credits.SetActive(true);veil.color=Color.clear;
            EventSystem.current?.SetSelectedGameObject(null);Evaluate(0);
        }
        public void Hide(){Current=Screen.Hidden;if(root!=null)root.SetActive(false);}
        public void ShowVictoryTransition(float duration)
        {
            victoryTransitionDuration=Mathf.Max(.1f,duration);time=0;Current=Screen.VictoryTransition;
            root.SetActive(true);outcome.SetActive(false);credits.SetActive(false);
            background.color=Color.clear;veil.color=Color.clear;
            EventSystem.current?.SetSelectedGameObject(null);Evaluate(0);
        }
        public void SetFade(float amount){if(veil!=null)veil.color=new Color(0,0,0,Mathf.Clamp01(amount));}
        public void Retry(){if(!ChoicesReady||transitioning)return;transitioning=true;choiceGroup.interactable=false;owner.RestartFight();}
        public void Exit(){if(!ChoicesReady||transitioning)return;transitioning=true;choiceGroup.interactable=false;owner.ReplayOpening();}
        private void Update()
        {
            if(Current==Screen.Hidden)return;
            float dt=Time.unscaledDeltaTime;time+=dt;
            if(Current==Screen.Credits && !paused)creditsTime+=dt;
            Evaluate(time);
            var k=Keyboard.current;
            if(Current==Screen.Credits && k!=null && k.escapeKey.wasPressedThisFrame)owner.ReturnToMenu();
        }
        public void Evaluate(float t)
        {
            for(int i=0;i<motes.Length;i++)
            {
                motes[i].gameObject.SetActive(Current!=Screen.Defeat);
                motes[i].anchoredPosition=new Vector2(-900+Mathf.Repeat(i*173.31f,1800)+Mathf.Sin(t*.23f+i)*12,-530+Mathf.Repeat(i*93.7f+t*(8+i%5),1060));
            }
            if(Current==Screen.VictoryTransition)
            {
                float p=Mathf.Clamp01(t/victoryTransitionDuration);
                background.color=new Color(0,0,0,Mathf.SmoothStep(0,1,p));
                veil.color=new Color(1,.88f,.55f,Mathf.Sin(p*Mathf.PI)*.12f);
            }
            else if(Current==Screen.Defeat)
            {
                soul.Render(defeatSheet,Mathf.Max(0,t-SoulFractureDelay),1.85f);
                float a=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-2)/.65f));headline.color=new Color(.95f,.95f,1,a);
                const string line="Alessandro… aún puedes volver a intentarlo.";
                subtitle.text=line.Substring(0,Mathf.Clamp((int)((t-2.3f)*32),0,line.Length));
                choiceGroup.alpha=Mathf.Clamp01((t-2.85f)/.3f);
                if(ChoicesReady && !transitioning && !choiceGroup.interactable)
                {choiceGroup.interactable=choiceGroup.blocksRaycasts=true;EventSystem.current?.SetSelectedGameObject(retry.gameObject);}
            }
            else if(Current==Screen.Victory)
            {
                crest.Render(victorySheet,t,2.4f,true);float a=Mathf.Clamp01((t-.35f)/.7f);headline.color=new Color(1,.79f,.23f,a);
                subtitle.text="Los tres guardianes han caído.\nTu determinación permanece.";subtitle.color=new Color(.75f,.77f,.83f,a);
                outcomeRect.anchoredPosition=new Vector2(0,Mathf.SmoothStep(0,1,Mathf.Clamp01((t-4.5f)/3.2f))*1250);
                if(t>=7.7f && !transitioning){transitioning=true;owner.CreditsAfterVictory();}
            }
            else if(Current==Screen.Credits)
            {
                creditCrest.Render(victorySheet,t,2.4f,true);
                // Pause and speed controls keep a long roll accessible on touch and keyboard.
                roll.anchoredPosition=new Vector2(0,Mathf.Min(creditsTime*55-720,1975));
                creditHint.text=paused?"PAUSA  |  Disfruta la música":"BATTLETIME  /  LOS BRAWHALLAS";
                for(int i=0;i<cast.Length;i++)if(castBlend[i]!=null)
                {
                    int frame=(int)(t*5)%8,next=(frame+1)%8;float blend=t*5-Mathf.Floor(t*5);
                    if(i>0)castBlend[i].SetFrames(BattleStageVisuals.Cell(frame),BattleStageVisuals.Cell(next),blend);
                }
            }
        }
        private void BuildCredits()
        {
            credits=BattleUI.Node("Animated Credits",root.transform,Vector2.zero,Vector2.zero);
            var viewport=BattleUI.Node("Credits Viewport",credits.transform,new Vector2(0,20),new Vector2(1600,830));viewport.AddComponent<RectMask2D>();
            roll=(RectTransform)BattleUI.Node("Credits Roll",viewport.transform,Vector2.zero,new Vector2(1450,2500)).transform;
            roll.anchorMin=roll.anchorMax=new Vector2(.5f,1);roll.pivot=new Vector2(.5f,1);
            creditCrest=BattleUI.Node("Credits Crest",roll,new Vector2(0,-120),new Vector2(300,300)).AddComponent<RawImage>().gameObject.AddComponent<PresentationSheetPlayer>();
            BattleUI.Label("Game","BATTLETIME",roll,new Vector2(0,-290),new Vector2(1300,110),82,BattleUI.Gold);
            BattleUI.Label("Team","LOS BRAWHALLAS",roll,new Vector2(0,-385),new Vector2(1300,60),27,Color.white);
            string[] resources={null,"Jheremy","Marco","Steven"};
            for(int i=0;i<4;i++)
            {
                cast[i]=BattleUI.Node("Cast "+i,roll,new Vector2((i-1.5f)*230,-610),new Vector2(240,280)).AddComponent<RawImage>();cast[i].raycastTarget=false;
                if(i==0)
                {
                    var intro=owner.GetComponent<BattleIntroSequence>();cast[i].texture=intro.alessandro;
                    if(intro.portraitUV!=null && intro.portraitUV.Length>0)cast[i].uvRect=intro.portraitUV[0];
                    float aspect=cast[i].texture!=null?cast[i].texture.width*cast[i].uvRect.width/(cast[i].texture.height*cast[i].uvRect.height):.5f;
                    cast[i].rectTransform.sizeDelta=new Vector2(255*aspect,255);
                }
                else{cast[i].texture=Resources.Load<Texture2D>("Battle/"+resources[i]+"_Idle_v1");castBlend[i]=new AtlasFrameBlender(cast[i]);}
            }
            CreditBlock("DESARROLLO","Marco Arturo Cabrera Escobar\nAlan Steven Torrez Lopez\nJheremy Jhostin Ramirez Arcani",850);
            CreditBlock("PERSONAJES","Alessandro  |  Jheremy  |  Marco  |  Steven",1105);
            CreditBlock("REFERENCIAS E INSPIRACIÓN","UNDERTALE y DELTARUNE — Toby Fox\nCombate por turnos  |  Almas  |  Runa Delta\nWaterfall  |  Last Corridor  |  Sala del trono de Asgore",1310);
            CreditBlock("MÚSICA Y EFECTOS","SILVER LINING — Skie\nFinal Save — ALL OR NOTHING\nShop 3  |  Last Goodbye — Toby Fox\nDaño del jugador y jefes: efectos de UNDERTALE",1580);
            CreditBlock("SONIDO Y ARTE","gaster-vanish  |  undertale  |  yellow-undertale  |  savepoint\nundertale-heavy-hit  |  undertale-riser  |  undertale-game-over\nTítulo, botones, fondos y efectos animados de BattleTime\nPersonajes, proyectiles y animaciones de combate",1840);
            CreditBlock("CREADO CON UNITY","Proyecto académico de aficionados.\nLas obras y recursos de terceros pertenecen a sus autores.",2100);
            BattleUI.Label("Thanks","GRACIAS POR JUGAR",roll,new Vector2(0,-2390),new Vector2(1350,100),55,BattleUI.Gold);
            // The roll is top-anchored. Its entries use distances from its top,
            // rather than the centre of the 2500-unit content rectangle.
            foreach(RectTransform entry in roll)
            {Vector2 position=entry.anchoredPosition;entry.anchorMin=entry.anchorMax=new Vector2(.5f,1);entry.anchoredPosition=position;}
            BattleUI.Image("Top Rule",credits.transform,new Vector2(0,463),new Vector2(1500,2),new Color(.4f,.32f,.15f));
            creditHint=BattleUI.Label("Credits Label","",credits.transform,new Vector2(0,495),new Vector2(1300,35),20,BattleUI.Muted);
            BattleUI.Button("PAUSA / SEGUIR",credits.transform,new Vector2(-430,-465),new Vector2(340,64),()=>paused=!paused);
            BattleUI.Button("AVANZAR",credits.transform,new Vector2(0,-465),new Vector2(340,64),()=>creditsTime=Mathf.Min(49,creditsTime+8));
            BattleUI.Button("VOLVER AL MENÚ",credits.transform,new Vector2(430,-465),new Vector2(340,64),()=>owner.ReturnToMenu());
        }
        private void CreditBlock(string title,string body,float y)
        {
            BattleUI.Label(title,title,roll,new Vector2(0,-y),new Vector2(1390,50),25,BattleUI.Gold);
            BattleUI.Label(title+" Body",body,roll,new Vector2(0,-y-100),new Vector2(1390,145),30,new Color(.87f,.88f,.92f));
        }
        private void OnDestroy(){foreach(var b in castBlend)b?.Dispose();}
    }
}
