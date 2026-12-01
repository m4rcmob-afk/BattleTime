using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BattleTime.UI
{
    public sealed class MainMenuSequence : MonoBehaviour
    {
        public Texture2D titleSheet;
        public Texture2D[] buttonSheets;
        public Texture2D[] backgroundSheets;
        public AudioClip titleSound;
        public AudioClip menuMusic;
        [Tooltip("Pelear, Opciones, Créditos, in that order.")]
        public AudioClip[] buttonSounds = new AudioClip[3];
        [Tooltip("Optional destination music: battle, options, credits. Empty entries remain silent.")]
        public AudioClip[] sectionMusic = new AudioClip[3];
        [Range(0, 1)] public float musicVolume = 0.45f;
        [Range(0, 1)] public float buttonSoundVolume = 0.8f;
        [Min(0.01f)] public float musicFadeOutSeconds = 0.3f;
        [Min(0.01f)] public float musicFadeInSeconds = 0.45f;
        public float blackSeconds = 0.65f;
        public float titleSlideSeconds = 0.85f;
        [Range(0, 0.5f)] public float flashOpacity = 0.22f;
        public UnityEvent onFight = new UnityEvent();
        public string Phase { get; private set; } = "Black";
        public AudioSource MusicSource { get; private set; }
        public double DefeatMusicStartDsp {get;private set;}
        private AudioClip defeatMusic;
        private RectTransform titleRect;
        private RawImage titleImage;
        private Image black;
        private Image flash;
        private CanvasGroup[] buttonGroups;
        private Button[] buttons;
        private CanvasGroup backgroundGroup;
        private GameObject backgrounds;
        private AudioSource effectSource;
        private Transform ui;
        private GameObject modal;
        private bool titleDone;
        private int menuResumeSample;
        private int selectedSection;
        private Text menuFooter;
        private BattlePresentation presentation;
        public BattlePresentation Presentation => presentation;

        private void Awake()
        {
            BuildView();
            effectSource = gameObject.AddComponent<AudioSource>();
            effectSource.playOnAwake = false;
            effectSource.loop = false;
            effectSource.spatialBlend = 0;
            MusicSource = gameObject.AddComponent<AudioSource>();
            MusicSource.playOnAwake = false;
            MusicSource.loop = true;
            MusicSource.clip = menuMusic;
            MusicSource.volume = 0;
            defeatMusic=Resources.Load<AudioClip>("Audio/GameOver");
            if(defeatMusic!=null&&defeatMusic.loadState==AudioDataLoadState.Unloaded)defeatMusic.LoadAudioData();
        }

        private IEnumerator Start() { yield return OpeningRoutine(true); }

        private IEnumerator OpeningRoutine(bool unlockWeb)
        {
            Phase="Black";titleDone=false;MusicSource.Stop();MusicSource.clip=menuMusic;MusicSource.volume=0;
            backgrounds.SetActive(false);backgroundGroup.alpha=0;
            black.gameObject.SetActive(true);black.color=Color.black;flash.gameObject.SetActive(true);flash.color=Color.clear;
            titleRect.anchoredPosition=Vector2.zero;titleRect.sizeDelta=new Vector2(1700,425);titleImage.enabled=false;
            menuFooter.gameObject.SetActive(false);
            foreach(var b in buttons)b.gameObject.SetActive(false);
            foreach(var group in buttonGroups){group.alpha=0;group.interactable=false;group.blocksRaycasts=false;}
            if (titleSheet == null || titleSound == null || menuMusic == null ||
                buttonSheets == null || buttonSheets.Length != 3 || backgroundSheets == null || backgroundSheets.Length != 3)
            { Debug.LogError("Main menu assets are incomplete.", this); yield break; }
#if UNITY_WEBGL && !UNITY_EDITOR
            // Browsers require a gesture before sound can start. Desktop/editor
            // starts automatically; web waits on a black screen with a start button.
            bool started = !unlockWeb;
            var gate = TextButton("TOCA O HAZ CLIC PARA COMENZAR", ui, Vector2.zero, () => started = true);
            while (!started) yield return null;
            Destroy(gate.gameObject);
#endif
            // Load sound before starting the visual timeline.
            foreach (var clip in new[] { titleSound, menuMusic })
            {
                if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
                while (clip.loadState == AudioDataLoadState.Loading) yield return null;
                if (clip.loadState != AudioDataLoadState.Loaded)
                { Debug.LogError("Could not load menu audio: " + clip.name, this); yield break; }
            }
            // Preload confirmations so the response to a button is immediate.
            if (buttonSounds != null)
                foreach (var clip in buttonSounds)
                    if (clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            yield return new WaitForSecondsRealtime(Mathf.Max(0, blackSeconds));
            Phase = "Title";
            var intro = titleImage.GetComponent<TitleIntroPlayer>();
            intro.onFinished.RemoveListener(TitleFinished);
            intro.onFinished.AddListener(TitleFinished);
            intro.Play();
            while (!titleDone) yield return null;
            yield return new WaitForSecondsRealtime(0.18f);

            Phase = "Reveal";
            backgrounds.SetActive(true);
            yield return Tween(titleSlideSeconds, t =>
            {
                float ease = 1 - Mathf.Pow(1 - t, 3);
                titleRect.anchoredPosition = Vector2.Lerp(Vector2.zero, new Vector2(0, 335), ease);
                titleRect.sizeDelta = Vector2.Lerp(new Vector2(1700, 425), new Vector2(1380, 345), ease);
                black.color = new Color(0, 0, 0, 1 - ease);
                backgroundGroup.alpha = ease;
                flash.color = new Color(1, 1, 1, flashOpacity * Mathf.Sin(t * Mathf.PI));
            });
            black.gameObject.SetActive(false);
            flash.gameObject.SetActive(false);

            Phase = "Buttons";
            // Start the soundtrack on the same update as the first button reveal.
            MusicSource.Play();
            StartCoroutine(Tween(0.75f, t => MusicSource.volume = musicVolume * t));
            for (int i = 0; i < buttons.Length; i++)
            {
                var group = buttonGroups[i];
                var rect = buttons[i].GetComponent<RectTransform>();
                Vector2 target = new Vector2(0, 80 - i * 215);
                buttons[i].gameObject.SetActive(true);
                yield return Tween(0.3f, t =>
                {
                    group.alpha = t;
                    rect.anchoredPosition = Vector2.Lerp(target + Vector2.down * 45, target,
                        1 - Mathf.Pow(1 - t, 3));
                });
                yield return new WaitForSecondsRealtime(0.07f);
            }
            foreach (var group in buttonGroups) { group.interactable = true; group.blocksRaycasts = true; }
            Phase = "Menu";
            menuFooter.gameObject.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);
        }
        private void TitleFinished(){titleDone=true;}

        private void BuildView()
        {
            backgrounds = new GameObject("Animated Backgrounds");
            backgrounds.SetActive(false);
            backgrounds.transform.SetParent(transform, false);
            var cycle = backgrounds.AddComponent<MenuBackgroundCycle>();
            cycle.backgrounds = backgroundSheets;
            cycle.gridColumns = 2; cycle.gridRows = 3;
            backgroundGroup = backgrounds.AddComponent<CanvasGroup>();
            backgroundGroup.alpha = 0;

            var canvas = new GameObject("Menu Interface", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 10;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            ui = canvas.transform;
            menuFooter=BattleUI.Label("Menu Footer","LOS BRAWHALLAS   /   FLECHAS PARA ELEGIR  |  ENTER PARA CONFIRMAR",ui,new Vector2(0,-510),new Vector2(1550,30),20,BattleUI.Muted);
            menuFooter.gameObject.SetActive(false);
            black = FullImage("Black Screen", Color.black);
            flash = FullImage("Soft White Flash", new Color(1, 1, 1, 0));
            titleImage = RectObject("BattleTime Title", ui, new Vector2(1700, 425)).AddComponent<RawImage>();
            titleImage.texture = titleSheet;
            titleImage.enabled = false;
            titleImage.raycastTarget = false;
            titleRect = titleImage.rectTransform;
            titleImage.gameObject.SetActive(false);
            var intro = titleImage.gameObject.AddComponent<TitleIntroPlayer>();
            intro.playOnEnable = false;
            intro.sheet = titleSheet;
            intro.appearanceSound = titleSound;
            titleImage.gameObject.SetActive(true);

            buttons = new Button[3]; buttonGroups = new CanvasGroup[3];
            string[] labels = { "Pelear", "Opciones", "Créditos" };
            for (int i = 0; i < 3; i++)
            {
                var go = RectObject(labels[i], ui, new Vector2(820, 214));
                var image = go.AddComponent<RawImage>();
                if (buttonSheets != null && i < buttonSheets.Length) image.texture = buttonSheets[i];
                var button = go.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.None;
                int choice = i;
                button.onClick.AddListener(() => SelectSection(choice));
                go.AddComponent<MenuButtonLoop>().buttonIndex = i;
                var group = go.AddComponent<CanvasGroup>();
                group.alpha = 0; group.interactable = false; group.blocksRaycasts = false;
                buttons[i] = button; buttonGroups[i] = group;
                go.SetActive(false);
            }
            for (int i = 0; i < 3; i++)
            {
                var navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = buttons[(i + 2) % 3], selectOnDown = buttons[(i + 1) % 3] };
                buttons[i].navigation = navigation;
            }
        }

        public void SelectSection(int choice)
        {
            if (choice < 0 || choice >= 3 || Phase != "Menu" || modal != null) return;
            Phase = "Transition";
            selectedSection = choice;
            SetMenuInput(false);
            StartCoroutine(EnterSection(choice));
        }

        private IEnumerator EnterSection(int choice)
        {
            var battleIntro = choice == 0 ? GetComponent<BattleIntroSequence>() : null;
            if (battleIntro != null) battleIntro.Prepare(this);
            var sound = buttonSounds != null && choice < buttonSounds.Length ? buttonSounds[choice] : null;
            if (sound != null)
            {
                if (sound.loadState == AudioDataLoadState.Unloaded) sound.LoadAudioData();
                while (sound.loadState == AudioDataLoadState.Loading) yield return null;
            }
            double soundEnd = AudioSettings.dspTime;
            if (sound != null && sound.loadState == AudioDataLoadState.Loaded)
            {
                effectSource.clip = sound;
                effectSource.volume = buttonSoundVolume;
                effectSource.Play();
                soundEnd += (double)sound.samples / sound.frequency;
            }
            float initialVolume = MusicSource.volume;
            yield return Tween(musicFadeOutSeconds, t => MusicSource.volume = initialVolume * (1 - t));
            menuResumeSample = MusicSource.timeSamples;
            MusicSource.Pause();
            while (AudioSettings.dspTime < soundEnd) yield return null;
            // Finish the visual fade and hold a fully black frame before the
            // shared DSP start for Final Save and the 13-second cinematic.
            if(battleIntro!=null) yield return battleIntro.WaitForBlack();

            var destination = sectionMusic != null && choice < sectionMusic.Length ? sectionMusic[choice] : null;
            if (destination != null)
            {
                if (destination.loadState == AudioDataLoadState.Unloaded) destination.LoadAudioData();
                while (destination.loadState == AudioDataLoadState.Loading) yield return null;
                if (destination.loadState == AudioDataLoadState.Loaded)
                {
                    MusicSource.clip = destination;
                    if (battleIntro != null)
                    {
                        double musicStart = AudioSettings.dspTime + 0.12;
                        MusicSource.volume = musicVolume;
                        MusicSource.PlayScheduled(musicStart);
                        Phase = "Cinematic";
                        yield return battleIntro.Play(musicStart);
                        Phase = "Battle";
                        onFight.Invoke();
                        yield break;
                    }
                    MusicSource.Play();
                    yield return Tween(musicFadeInSeconds, t => MusicSource.volume = musicVolume * t);
                }
            }
            Phase = "Section";
            if (choice == 0)
            {
                if (battleIntro != null)
                {
                    // Keep the presentation available even if a music clip fails.
                    Phase = "Cinematic";
                    yield return battleIntro.Play(AudioSettings.dspTime);
                    Phase = "Battle";
                    onFight.Invoke();
                }
                else if (onFight.GetPersistentEventCount() > 0) onFight.Invoke();
                else ShowPanel("PELEAR", "La batalla estará disponible en el siguiente hito.");
            }
            else if (choice == 1) ShowOptions();
            else ShowCredits();
        }

        private BattlePresentation EnsurePresentation()
        {
            if(presentation==null){presentation=gameObject.AddComponent<BattlePresentation>();presentation.Initialize(this);}
            return presentation;
        }
        private void ShowCredits(){EnsurePresentation().ShowCredits();}
        public void ShowBattleOutcome(bool won)
        {
            if(Phase!="Battle")return;
            if(won){Phase="VictoryTransition";SetMenuInput(false);StartCoroutine(VictoryOutcomeRoutine());return;}
            Phase="Outcome";SetMenuInput(false);EnsurePresentation().ShowOutcome(won);
            DefeatMusicStartDsp=AudioSettings.dspTime+BattlePresentation.SoulFractureDelay;
            StartCoroutine(PlayDefeatMusic());
        }
        private AudioSource victoryTransitionAudio;
        private IEnumerator VictoryOutcomeRoutine()
        {
            var clip=Resources.Load<AudioClip>("Audio/VictoryRiser");
            if(clip!=null)
            {
                if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
                while(clip.loadState==AudioDataLoadState.Loading)yield return null;
            }
            float duration=clip!=null?clip.length:1.2f;
            if(victoryTransitionAudio==null)
            {victoryTransitionAudio=gameObject.AddComponent<AudioSource>();victoryTransitionAudio.playOnAwake=false;victoryTransitionAudio.loop=false;victoryTransitionAudio.spatialBlend=0;victoryTransitionAudio.volume=.9f;}
            victoryTransitionAudio.clip=clip;if(clip!=null)victoryTransitionAudio.Play();
            EnsurePresentation().ShowVictoryTransition(duration);
            float initial=MusicSource.volume;
            yield return Tween(duration,t=>MusicSource.volume=initial*(1-Mathf.Clamp01(t*duration/.4f)));
            MusicSource.Stop();effectSource.Stop();
            Phase="Outcome";EnsurePresentation().ShowOutcome(true);
        }
        private IEnumerator PlayDefeatMusic()
        {
            float initial=MusicSource.volume;
            yield return Tween(.22f,t=>MusicSource.volume=initial*(1-t));
            MusicSource.Stop();effectSource.Stop();
            if(defeatMusic==null)yield break;
            if(defeatMusic.loadState==AudioDataLoadState.Unloaded)defeatMusic.LoadAudioData();
            while(defeatMusic.loadState==AudioDataLoadState.Loading)yield return null;
            if(defeatMusic.loadState!=AudioDataLoadState.Loaded)yield break;
            MusicSource.clip=defeatMusic;MusicSource.loop=true;MusicSource.volume=musicVolume;
            DefeatMusicStartDsp=System.Math.Max(DefeatMusicStartDsp,AudioSettings.dspTime+.01);
            MusicSource.PlayScheduled(DefeatMusicStartDsp);
        }
        public void CreditsAfterVictory()
        {
            if(Phase!="Outcome")return;
            Phase="Section";selectedSection=2;EnsurePresentation().ShowCredits();
            StartCoroutine(StartCreditsMusic());
        }
        private IEnumerator StartCreditsMusic()
        {
            var clip=sectionMusic!=null && sectionMusic.Length>2?sectionMusic[2]:null;
            if(clip==null)yield break;
            if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
            while(clip.loadState==AudioDataLoadState.Loading)yield return null;
            MusicSource.clip=clip;MusicSource.loop=true;MusicSource.volume=0;MusicSource.Play();
            yield return Tween(.8f,t=>MusicSource.volume=musicVolume*t);
        }
        public void RestartFight()
        {
            if(Phase!="Outcome")return;
            Phase="Transition";StopAllCoroutines();StartCoroutine(RestartFightRoutine());
        }
        private IEnumerator RestartFightRoutine()
        {
            float initial=MusicSource.volume;
            yield return Tween(.3f,t=>{EnsurePresentation().SetFade(t);MusicSource.volume=initial*(1-t);});
            MusicSource.Stop();
            var battle=GetComponent<BattleIntroSequence>();battle.Prepare(this);
            yield return battle.WaitForBlack();EnsurePresentation().Hide();
            var clip=sectionMusic!=null && sectionMusic.Length>0?sectionMusic[0]:null;
            MusicSource.Stop();MusicSource.clip=clip;MusicSource.loop=true;MusicSource.volume=musicVolume;
            if(clip!=null)
            {
                if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
                while(clip.loadState==AudioDataLoadState.Loading)yield return null;
                MusicSource.Play();
            }
            battle.BeginPlayableBattle();Phase="Battle";
        }
        public void ReplayOpening()
        {
            if(Phase!="Outcome")return;
            Phase="Transition";StopAllCoroutines();StartCoroutine(ReplayOpeningRoutine());
        }
        private IEnumerator ReplayOpeningRoutine()
        {
            float initial=MusicSource.volume;
            yield return Tween(.35f,t=>{EnsurePresentation().SetFade(t);MusicSource.volume=initial*(1-t);});
            MusicSource.Stop();
            GetComponent<BattleIntroSequence>().Hide();EnsurePresentation().Hide();
            if(modal!=null)Destroy(modal);modal=null;effectSource.Stop();
            yield return OpeningRoutine(false);
        }
        private void SetMenuInput(bool enabled)
        {
            menuFooter.gameObject.SetActive(enabled);
            foreach (var group in buttonGroups)
            { group.interactable = enabled; group.blocksRaycasts = enabled; }
        }

        public void ReturnToMenu()
        {
            if (Phase != "Section" && Phase != "Battle") return;
            Phase = "Transition";
            if (modal != null)
            {
                var group = modal.AddComponent<CanvasGroup>();
                group.interactable = false; group.blocksRaycasts = false;
            }
            StartCoroutine(ReturnToMenuRoutine());
        }

        private IEnumerator ReturnToMenuRoutine()
        {
            float initialVolume = MusicSource.volume;
            yield return Tween(musicFadeOutSeconds, t => MusicSource.volume = initialVolume * (1 - t));
            MusicSource.Stop();
            effectSource.Stop();
            MusicSource.clip = menuMusic;
            MusicSource.timeSamples = Mathf.Clamp(menuResumeSample, 0, menuMusic.samples - 1);
            MusicSource.Play();
            var battleIntro = GetComponent<BattleIntroSequence>();
            if (battleIntro != null) battleIntro.Hide();
            if(presentation!=null)presentation.Hide();
            if (modal != null) Destroy(modal);
            modal = null;
            yield return Tween(musicFadeInSeconds, t => MusicSource.volume = musicVolume * t);
            Phase = "Menu";
            SetMenuInput(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(buttons[selectedSection].gameObject);
        }

        private void ShowOptions()
        {
            ShowPanel("OPCIONES", "VOLUMEN DE MÚSICA");
            var sliderObject = RectObject("Music Volume", modal.transform, new Vector2(600, 50));
            sliderObject.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -70);
            var slider = sliderObject.AddComponent<Slider>();
            var track = RectObject("Track", sliderObject.transform, new Vector2(600, 12)).AddComponent<Image>();
            track.color = new Color(0.3f, 0.25f, 0.1f);
            var handle = RectObject("Handle", sliderObject.transform, new Vector2(26, 45)).AddComponent<Image>();
            handle.color = new Color(1, 0.8f, 0.2f);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0; slider.maxValue = 1; slider.value = musicVolume;
            slider.onValueChanged.AddListener(value =>
            {
                musicVolume = value;
                if (MusicSource.isPlaying) MusicSource.volume = value;
            });
        }

        private void ShowPanel(string heading, string content, bool scrollable = false)
        {
            modal = RectObject("Menu Panel", ui, new Vector2(1100, 780));
            var panel = modal.AddComponent<Image>(); panel.color = new Color(0.025f, 0.025f, 0.04f, 0.98f);
            var outline = modal.AddComponent<Outline>(); outline.effectColor = new Color(1, 0.75f, 0.1f);
            outline.effectDistance = new Vector2(3, -3);
            var header = Label(heading, modal.transform, new Vector2(990, 70), 38);
            header.rectTransform.anchoredPosition = new Vector2(0, 325);
            if (scrollable) AddCreditsScroll(content);
            else
            {
                var text = Label(content, modal.transform, new Vector2(990, 460), 32);
                text.rectTransform.anchoredPosition = new Vector2(0, 40);
            }
            var close = TextButton("VOLVER", modal.transform, new Vector2(0, -310), ReturnToMenu);
            SetMenuInput(false);
            EventSystem.current.SetSelectedGameObject(close.gameObject);
        }

        private void AddCreditsScroll(string content)
        {
            var scrollObject = RectObject("Credits Scroll", modal.transform, new Vector2(1000, 500));
            scrollObject.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 30);
            var scroll = scrollObject.AddComponent<ScrollRect>();
            var viewportObject = RectObject("Viewport", scrollObject.transform, new Vector2(960, 500));
            var viewport = viewportObject.GetComponent<RectTransform>();
            viewportObject.AddComponent<RectMask2D>();
            var surface = viewportObject.AddComponent<Image>();
            surface.color = new Color(0, 0, 0, 0.01f);
            var text = Label(content, viewport, new Vector2(950, 0), 27);
            text.alignment = TextAnchor.UpperCenter;
            text.supportRichText = true;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = new Vector2(-20, 0);
            rect.anchoredPosition = Vector2.zero;
            text.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = rect;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35;
            var barObject = RectObject("Credits Scrollbar", scrollObject.transform, new Vector2(12, 500));
            barObject.GetComponent<RectTransform>().anchoredPosition = new Vector2(492, 0);
            barObject.AddComponent<Image>().color = new Color(0.2f, 0.17f, 0.08f);
            var bar = barObject.AddComponent<Scrollbar>();
            var handleObject = RectObject("Handle", barObject.transform, new Vector2(12, 30));
            var handle = handleObject.AddComponent<Image>(); handle.color = new Color(1, 0.8f, 0.2f);
            bar.handleRect = handle.rectTransform; bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = bar;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            scroll.verticalNormalizedPosition = 1;
        }

        private Image FullImage(string name, Color color)
        {
            var go = RectObject(name, ui, Vector2.zero);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
            return image;
        }
        private static GameObject RectObject(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); rect.sizeDelta = size;
            return go;
        }
        private static Text Label(string value, Transform parent, Vector2 size, int fontSize)
        {
            var text = RectObject("Label", parent, size).AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize; text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1, 0.9f, 0.65f); text.text = value; text.raycastTarget = false;
            return text;
        }
        private static Button TextButton(string value, Transform parent, Vector2 position, UnityAction action)
        {
            var go = RectObject(value, parent, new Vector2(850, 95));
            go.GetComponent<RectTransform>().anchoredPosition = position;
            var image = go.AddComponent<Image>(); image.color = new Color(0.15f, 0.12f, 0.05f);
            var button = go.AddComponent<Button>(); button.targetGraphic = image;
            Label(value, go.transform, new Vector2(830, 85), 28);
            button.onClick.AddListener(action); return button;
        }
        private static IEnumerator Tween(float seconds, System.Action<float> apply)
        {
            float elapsed = 0; apply(0);
            while (elapsed < seconds)
            { elapsed += Time.unscaledDeltaTime; apply(Mathf.Clamp01(elapsed / Mathf.Max(0.01f, seconds))); yield return null; }
            apply(1);
        }
    }
}

