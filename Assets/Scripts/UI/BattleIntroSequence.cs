using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BattleTime.UI
{
    public sealed class BattleIntroSequence : MonoBehaviour
    {
        // Texture order is explicit; battle placement is always Jheremy/Marco/Steven.
        public Texture2D alessandro;
        public Texture2D jheremy;
        public Texture2D marco;
        public Texture2D steven;
        public Texture2D soulAtlas;
        public Rect[] portraitUV = { new Rect(0, 0, 1, 1), new Rect(0, 0, 1, 1), new Rect(0, 0, 1, 1), new Rect(0, 0, 1, 1) };
        public const double Duration = 13.0;
        public bool IsBattleReady { get; private set; }
        public double ScheduledStart { get; private set; }
        public double CompletedAt { get; private set; }
        public double CompletionOvershoot { get; private set; }
        public double BlackReadyAt { get; private set; }
        public const double BlackHoldSeconds = 0.25;
        public bool IsBlackReady => rootGroup != null && rootGroup.alpha >= 1 && AudioSettings.dspTime >= BlackReadyAt;
        public RectTransform SoulRect => soul != null ? soul.rectTransform : null;
        public RawImage[] BossPortraits => IsBattleReady && battleStage != null ? battleStage.Bosses : portraits == null ? null : new[] { portraits[1], portraits[2], portraits[3] };
        public bool PlayerPortraitVisible => cinematic != null && cinematic.PlayerVisible;

        private GameObject root;
        private CanvasGroup rootGroup;
        private CanvasGroup artGroup;
        private CanvasGroup hudGroup;
        private RawImage[] portraits;
        private Text[] names;
        private Text heading;
        private Text subheading;
        private Text hint;
        private Image flash;
        private Image[] sparks;
        private SoulSpriteGraphic soul;
        private RectTransform arena;
        private MainMenuSequence owner;
        private BattleStageVisuals battleStage;
        private ThroneCinematic cinematic;
        private FirstBattleTurn turn;
        private Text healthLabel;
        private Image healthFill;
        private Button attackButton,itemButton;
        public FirstBattleTurn Combat => turn;
        private bool dragging;
        private readonly Color gold = new Color(1, 0.83f, 0.18f);
        private readonly Color[] accents = { new Color(1, 0.83f, 0.18f), new Color(0.25f, 0.85f, 1), new Color(0.75f, 0.45f, 1), new Color(1, 0.36f, 0.24f) };

        public void Prepare(MainMenuSequence menu)
        {
            owner = menu;
            if (root == null) Build();
            turn.Stop();
            StopAllCoroutines();
            BlackReadyAt=double.PositiveInfinity;
            ScheduledStart=-1;
            root.SetActive(true);
            rootGroup.alpha = 0;
            artGroup.alpha = 0;
            hudGroup.alpha = 0; hudGroup.interactable = false;
            IsBattleReady = false;
            battleStage.SetReveal(0);
            cinematic.HideVisuals();
            flash.color=Color.clear;
            soul.gameObject.SetActive(false);
            StartCoroutine(FadeToBlack(Mathf.Max(0.1f, menu.musicFadeOutSeconds)));
        }

        private IEnumerator FadeToBlack(float seconds)
        {
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < seconds)
            { rootGroup.alpha = Mathf.Clamp01((Time.unscaledTime - start) / seconds); yield return null; }
            rootGroup.alpha = 1;
            BlackReadyAt=AudioSettings.dspTime+BlackHoldSeconds;
        }

        public IEnumerator WaitForBlack()
        { while(!IsBlackReady)yield return null; }

        public IEnumerator Play(double musicStart)
        {
            ScheduledStart = musicStart;
            rootGroup.alpha = 1;
            artGroup.alpha = 0;
            while (AudioSettings.dspTime < musicStart) yield return null;
            // All shots share one absolute audio clock. No accumulated WaitForSeconds drift.
            while (AudioSettings.dspTime < musicStart + Duration)
            {
                RenderAt(AudioSettings.dspTime - musicStart);
                yield return null;
            }
            RenderAt(Duration);
            for (int i = 1; i <= 3; i++) portraits[i].gameObject.SetActive(false);
            battleStage.SetReveal(1);
            CompletedAt = musicStart + Duration;
            CompletionOvershoot = AudioSettings.dspTime - CompletedAt;
            IsBattleReady = true;
            hudGroup.interactable = true;
            hint.text = "Flechas / WASD para mover el alma  |  Arrastra en pantalla táctil";
            EventSystem.current?.SetSelectedGameObject(null);
            turn.Begin();
            Debug.Log($"BATTLETIME_CINEMATIC_COMPLETE timeline={Duration:F3}s renderOvershoot={CompletionOvershoot:F4}s order=Jheremy,Marco,Steven");
        }

        public void Hide()
        {
            StopAllCoroutines(); IsBattleReady = false;
            if(turn!=null)turn.Stop();
            if (root != null) root.SetActive(false);
        }

        // A retry starts a fresh encounter at the point following the introduction.
        public void BeginPlayableBattle()
        {
            root.SetActive(true);rootGroup.alpha=1;artGroup.alpha=0;hudGroup.alpha=1;hudGroup.interactable=true;
            cinematic.HideVisuals();battleStage.SetReveal(1);flash.color=Color.clear;
            IsBattleReady=true;dragging=false;
            soul.rectTransform.sizeDelta=new Vector2(36,32);soul.color=Color.white;
            EventSystem.current?.SetSelectedGameObject(null);turn.Begin();
        }
        public void PresentOutcome(bool won)
        {hudGroup.interactable=false;if(owner!=null)owner.ShowBattleOutcome(won);}

        private void RenderAt(double seconds)
        {
            float t = (float)seconds;
            cinematic.Evaluate(t);
            artGroup.alpha = 0;
            // Cut between already aligned formations; overlapping sheets would
            // briefly show two different weapons. A gentle light pulse hides it.
            battleStage.SetReveal(t >= 12 ? 1 : 0);
            flash.color = new Color(1,1,1,t >= 12 ? .16f * (1 - Smooth((t-12)/.2f)) : 0);
            hudGroup.alpha = Smooth(t - 12);
            soul.gameObject.SetActive(t >= 11.1f);
            if (t >= 11.1f)
            {
                float p = Smooth((t - 11.1f) / 1.9f);
                soul.SetState(t < 12 ? SoulSpriteGraphic.SoulState.Charge : SoulSpriteGraphic.SoulState.Idle);
                soul.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(-530,-100),new Vector2(0,-160),p);
                soul.rectTransform.sizeDelta = Vector2.Lerp(new Vector2(72,64),new Vector2(36,32),p);
                soul.color = WithAlpha(Color.white, Smooth((t - 11.1f) / .4f));
            }
        }

        private void ShowPortrait(int index, Vector2 position, float height, float alpha, float brightness)
        {
            var image = portraits[index];
            image.gameObject.SetActive(image.texture != null);
            image.rectTransform.anchoredPosition = position;
            if (image.texture != null)
            {
                Rect uv = image.uvRect;
                image.rectTransform.sizeDelta = new Vector2(height * image.texture.width * uv.width / (image.texture.height * uv.height), height);
            }
            image.color = new Color(brightness, brightness, brightness, alpha);
        }

        private void Update()
        {
            if (!IsBattleReady || turn==null || !turn.CanMove){dragging=false;return;}
            Vector2 move = Vector2.zero;
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.leftArrowKey.isPressed || keys.aKey.isPressed) move.x--;
                if (keys.rightArrowKey.isPressed || keys.dKey.isPressed) move.x++;
                if (keys.upArrowKey.isPressed || keys.wKey.isPressed) move.y++;
                if (keys.downArrowKey.isPressed || keys.sKey.isPressed) move.y--;
            }
            float speed=keys!=null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed)?150:300;
            MoveSoul(move,Time.unscaledDeltaTime,speed<300);
            Vector2 position = soul.rectTransform.anchoredPosition;
            bool touch=Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;
            if (touch || (Mouse.current!=null && Mouse.current.leftButton.isPressed))
            {
                Vector2 screen = touch?Touchscreen.current.primaryTouch.position.ReadValue():Mouse.current.position.ReadValue();
                RectTransformUtility.ScreenPointToLocalPointInRectangle(arena, screen, null, out Vector2 point);
                if (!dragging) dragging = arena.rect.Contains(point);
                if (dragging) position = Vector2.MoveTowards(position,point + arena.anchoredPosition,speed*Time.unscaledDeltaTime);
            }
            else dragging = false;
            SetSoulPosition(position);
        }
        public void ResetMovementInput(){dragging=false;}
        public bool MoveSoul(Vector2 direction,float dt,bool precise=false)
        {
            if(!IsBattleReady||turn==null||!turn.CanMove)return false;
            Vector2 before=soul.rectTransform.anchoredPosition;
            SetSoulPosition(before+Vector2.ClampMagnitude(direction,1)*(Mathf.Max(0,dt)*(precise?150:300)));
            return Vector2.Distance(before,soul.rectTransform.anchoredPosition)>.001f;
        }
        private void SetSoulPosition(Vector2 position)
        {
            Vector2 local=position-arena.anchoredPosition;
            local.x=Mathf.Clamp(local.x,arena.rect.xMin+25,arena.rect.xMax-25);
            local.y=Mathf.Clamp(local.y,arena.rect.yMin+30,arena.rect.yMax-30);
            soul.rectTransform.anchoredPosition=arena.anchoredPosition+local;
        }

        private void Build()
        {
            root = new GameObject("Battle Introduction", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder = 30;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            rootGroup = root.GetComponent<CanvasGroup>();
            var black = Image("Black Transition", root.transform, Vector2.zero, Vector2.zero, Color.black);
            black.rectTransform.anchorMin = Vector2.zero; black.rectTransform.anchorMax = Vector2.one;
            black.rectTransform.offsetMin = black.rectTransform.offsetMax = Vector2.zero;
            black.raycastTarget = true;
            battleStage = Rect("Ruined Throne Battle Stage", root.transform, Vector2.zero, Vector2.zero).AddComponent<BattleStageVisuals>();
            battleStage.Initialize(new[] { jheremy, marco, steven });
            cinematic = Rect("Throne Action Cinematic", root.transform, Vector2.zero, Vector2.zero).AddComponent<ThroneCinematic>();
            cinematic.Initialize();
            artGroup = Rect("Cinematic Art", root.transform, Vector2.zero, Vector2.zero).AddComponent<CanvasGroup>();
            portraits = new RawImage[4]; names = new Text[4];
            string[] labels = { "ALESSANDRO", "JHEREMY", "MARCO", "STEVEN" };
            Texture2D[] textures = { alessandro, jheremy, marco, steven };
            sparks = new Image[24];
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = Image("Ambient Spark " + i, artGroup.transform, Vector2.zero, new Vector2(3 + i % 3, 3 + i % 3), gold);
                sparks[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }
            for (int i = 1; i <= 4; i++)
            {
                int index = i % 4; // Alessandro in front during the soul reveal.
                portraits[index] = Rect(labels[index], artGroup.transform, Vector2.zero, new Vector2(400, 800)).AddComponent<RawImage>();
                portraits[index].texture = textures[index]; portraits[index].raycastTarget = false;
                if (portraitUV != null && index < portraitUV.Length && portraitUV[index].width > 0)
                    portraits[index].uvRect = portraitUV[index];
                names[index] = Text(labels[index] + " Name", labels[index], artGroup.transform, Vector2.zero, new Vector2(520, 85), 48, accents[index]);
            }
            heading = Text("Intro Heading", "", artGroup.transform, Vector2.zero, new Vector2(850, 95), 64, gold);
            subheading = Text("Intro Subtitle", "", artGroup.transform, Vector2.zero, new Vector2(900, 70), 28, Color.white);
            hudGroup = Rect("Battle HUD", root.transform, Vector2.zero, Vector2.zero).AddComponent<CanvasGroup>();
            BattleUI.Panel("Arena Frame",hudGroup.transform,new Vector2(0,-160),new Vector2(800,370),new Color(.63f,.53f,.31f));
            BattleUI.Panel("Phase Plaque",hudGroup.transform,new Vector2(0,35),new Vector2(800,48),new Color(.3f,.29f,.4f));
            arena = Rect("Soul Arena", hudGroup.transform, new Vector2(0, -160), new Vector2(780, 350)).GetComponent<RectTransform>();
            var border = arena.gameObject.AddComponent<Image>(); border.color = Color.white;
            Image("Arena Interior", arena, Vector2.zero, new Vector2(770, 340), Color.black);
            BattleUI.Panel("Vitals Card",hudGroup.transform,new Vector2(0,-387),new Vector2(1000,75),new Color(.3f,.29f,.4f));
            healthLabel=Text("Player Health", "ALESSANDRO     HP 20 / 20", hudGroup.transform, new Vector2(-150, -387), new Vector2(650, 65), 29, Color.white);
            Text("HP Caption","VITALIDAD",hudGroup.transform,new Vector2(330,-371),new Vector2(190,24),14,BattleUI.Muted);
            Image("HP Empty", hudGroup.transform, new Vector2(330, -398), new Vector2(200, 12), new Color(.4f,.06f,.05f));
            healthFill=Image("HP Bar", hudGroup.transform, new Vector2(330, -398), new Vector2(200, 12), gold);
            Command("ATACAR", new Vector2(-250, -470)); Command("OBJETOS", new Vector2(250, -470));
            hint = Text("Battle Hint", "", hudGroup.transform, new Vector2(0, -520), new Vector2(1450, 30), 20, BattleUI.Muted);
            var back = Rect("Return To Menu", hudGroup.transform, new Vector2(790, 470), new Vector2(250, 65));
            back.AddComponent<Image>().color = new Color(0.07f, 0.07f, 0.09f);
            var button = back.AddComponent<Button>();
            button.onClick.AddListener(() => owner.ReturnToMenu());
            Text("Return Label", "VOLVER AL MENÚ", back.transform, Vector2.zero, new Vector2(245, 60), 20, gold);
            // Soul is above the arena and cannot reveal the player's full sprite in battle.
            soul = Rect("Golden Soul", root.transform, Vector2.zero, new Vector2(36, 32)).AddComponent<SoulSpriteGraphic>();
            soul.texture = soulAtlas;
            soul.color = Color.white; soul.raycastTarget = false;
            turn=root.AddComponent<FirstBattleTurn>();
            turn.Initialize(this,battleStage,arena,soul);
            flash = Image("Cinematic Soft Flash", root.transform, Vector2.zero, Vector2.zero, Color.clear);
            flash.rectTransform.anchorMin = Vector2.zero; flash.rectTransform.anchorMax = Vector2.one;
            flash.rectTransform.offsetMin = flash.rectTransform.offsetMax = Vector2.zero;
        }

        private void Command(string label, Vector2 position)
        {
            var command=BattleUI.Button(label=="ATACAR"?"[ Z ]  ATACAR":"[ C ]  OBJETOS",hudGroup.transform,position,new Vector2(380,64),()=>{});
            if(label=="ATACAR"){attackButton=command;command.onClick.AddListener(()=>turn.RequestAttack());}
            else{itemButton=command;command.onClick.AddListener(()=>turn.RequestHeal());}
        }
        public void SetCombatHud(int hp,bool commands,string text)
        {
            healthLabel.text="ALESSANDRO     HP "+hp+" / 20";
            healthFill.rectTransform.sizeDelta=new Vector2(200*hp/20f,12);
            healthFill.rectTransform.anchoredPosition=new Vector2(230+100*hp/20f,-398);
            healthFill.color=hp<=6?new Color(1,.28f,.18f):gold;
            attackButton.interactable=commands;itemButton.interactable=commands;hint.text=text;
        }
        private static float Smooth(float value) { return Mathf.SmoothStep(0, 1, Mathf.Clamp01(value)); }
        private static Color WithAlpha(Color color, float alpha) { color.a = alpha; return color; }
        private static GameObject Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            return go;
        }
        private static Image Image(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(name, parent, position, size).AddComponent<Image>(); image.color = color; image.raycastTarget = false; return image;
        }
        private static Text Text(string name, string value, Transform parent, Vector2 position, Vector2 size, int fontSize, Color color)
        {
            var text = Rect(name, parent, position, size).AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = fontSize;
            text.text = value; text.color = color; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            return text;
        }
    }
}
