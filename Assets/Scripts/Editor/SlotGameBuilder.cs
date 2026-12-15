using System;
using System.IO;
using SlotGame.Audio;
using SlotGame.Core;
using SlotGame.Gameplay;
using SlotGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// One-click project setup (menu: Slot Game > Build Everything).
    /// Prepares the art, creates the data assets and prefabs, and assembles the whole game scene,
    /// so nobody has to drag hundreds of references by hand. It is safe to run more than once.
    /// </summary>
    public static class SlotGameBuilder
    {
        // ----- Project paths -----
        private const string UiRoot = "Assets/UI";
        private const string DataRoot = "Assets/Data";
        private const string PrefabRoot = "Assets/Prefabs";
        private const string AnimationRoot = "Assets/Animations";
        private const string SoundRoot = "Assets/Sounds";
        private const string ScenePath = "Assets/Scenes/Main.unity";

        // ----- Layout numbers (in the machine art's own pixel space, 816 x 624) -----
        private const float MachineWidth = 816f;
        private const float MachineHeight = 624f;
        private const float MachineScale = 1.4f;
        private static readonly Vector2 ReelSize = new Vector2(108f, 210f);
        private static readonly float[] ReelCentresX = { 283f, 413f, 543f }; // from the left edge of the art
        private const float ReelCentreY = 351f;                              // from the top edge of the art

        private static readonly Vector2 BoxSize = new Vector2(395f, 166f);
        private static readonly Vector2 SmallBoxSize = new Vector2(192f, 82f);

        // ----- Colours -----
        private static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        private static readonly Color Ice = new Color(0.75f, 0.87f, 1f);

        [MenuItem("Slot Game/Build Everything")]
        public static void BuildEverything()
        {
            PrepareTextures();
            SlotMachineConfig config = CreateData();
            GameObject symbolSlotPrefab = CreateSymbolSlotPrefab();
            GameObject paytableRowPrefab = CreatePaytableRowPrefab();
            AnimationClip pulseClip = CreateWinPulseClip();

            BuildScene(config, symbolSlotPrefab, paytableRowPrefab, pulseClip);

            PlayerSettings.productName = "Jackpot Slots";
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            AssetDatabase.SaveAssets();
            Debug.Log("Slot Game: everything built. Open Assets/Scenes/Main.unity and press Play!");
        }

        // =====================================================================
        //  Step 1: turn every PNG in Assets/UI into a Sprite
        // =====================================================================
        private static void PrepareTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { UiRoot });

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }

        // =====================================================================
        //  Step 2: symbol + config assets
        // =====================================================================
        private static SlotMachineConfig CreateData()
        {
            EnsureFolder(DataRoot);

            // Weight = how common, payout = bet x multiplier.  Rare symbols pay more.
            SymbolData seven = CreateSymbol("Seven", "symbol_seven", weight: 1, payout: 100);
            SymbolData bar = CreateSymbol("Bar", "symbol_bar", weight: 2, payout: 25);
            SymbolData bell = CreateSymbol("Bell", "symbol_bell", weight: 3, payout: 10);
            SymbolData cherry = CreateSymbol("Cherry", "symbol_cherry", weight: 6, payout: 3);

            SlotMachineConfig config = CreateOrLoad<SlotMachineConfig>(DataRoot + "/SlotMachineConfig.asset");
            SetArray(config, "symbols", new Object[] { seven, bar, bell, cherry });
            SetReference(config, "jackpotSymbol", seven);
            SetReference(config, "consolationSymbol", cherry);
            return config;
        }

        private static SymbolData CreateSymbol(string displayName, string spriteName, int weight, int payout)
        {
            SymbolData symbol = CreateOrLoad<SymbolData>($"{DataRoot}/Symbol_{displayName}.asset");
            SerializedObject so = new SerializedObject(symbol);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("sprite").objectReferenceValue = LoadSprite($"{UiRoot}/Symbols/{spriteName}.png");
            so.FindProperty("weight").intValue = weight;
            so.FindProperty("payoutMultiplier").intValue = payout;
            so.ApplyModifiedPropertiesWithoutUndo();
            return symbol;
        }

        // =====================================================================
        //  Step 3: prefabs
        // =====================================================================
        private static GameObject CreateSymbolSlotPrefab()
        {
            EnsureFolder(PrefabRoot);

            GameObject go = new GameObject("SymbolSlot", typeof(RectTransform), typeof(Image));
            RectTransform rt = go.GetComponent<RectTransform>();
            SetRect(rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f));

            Image image = go.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabRoot + "/SymbolSlot.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreatePaytableRowPrefab()
        {
            GameObject go = new GameObject("PaytableRow", typeof(RectTransform), typeof(HorizontalLayoutGroup),
                typeof(LayoutElement), typeof(PaytableRow));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(900f, 64f);

            HorizontalLayoutGroup layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 14f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            LayoutElement element = go.GetComponent<LayoutElement>();
            element.minHeight = 64f;
            element.preferredHeight = 64f;

            Image[] icons = new Image[3];
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i] = CreateImage("Icon_" + i, go.transform, null, Vector2.zero, Vector2.zero, new Vector2(60f, 60f));
                icons[i].preserveAspect = true;
            }

            Text label = CreateText("Label", go.transform, "x0", 40, Gold, TextAnchor.MiddleLeft,
                Vector2.zero, new Vector2(420f, 60f));

            PaytableRow row = go.GetComponent<PaytableRow>();
            SetArray(row, "icons", icons);
            SetReference(row, "label", label);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabRoot + "/PaytableRow.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        // =====================================================================
        //  Step 4: a small legacy animation clip that pulses the win number
        // =====================================================================
        private static AnimationClip CreateWinPulseClip()
        {
            EnsureFolder(AnimationRoot);
            string path = AnimationRoot + "/WinPulse.anim";
            AssetDatabase.DeleteAsset(path);

            AnimationClip clip = new AnimationClip { legacy = true, wrapMode = WrapMode.Loop, name = "WinPulse" };
            AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.25f, 1.25f), new Keyframe(0.5f, 1f));

            clip.SetCurve("", typeof(Transform), "localScale.x", curve);
            clip.SetCurve("", typeof(Transform), "localScale.y", curve);
            clip.SetCurve("", typeof(Transform), "localScale.z", curve);

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        // =====================================================================
        //  Step 5: the scene
        // =====================================================================
        private static void BuildScene(SlotMachineConfig config, GameObject symbolSlotPrefab,
            GameObject paytableRowPrefab, AnimationClip pulseClip)
        {
            EnsureFolder("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Opening a new scene can unload assets that were only held in memory, which turns the
            // references passed in above into "null". Re-load everything from disk by path to be safe.
            config = AssetDatabase.LoadAssetAtPath<SlotMachineConfig>(DataRoot + "/SlotMachineConfig.asset");
            symbolSlotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/SymbolSlot.prefab");
            paytableRowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/PaytableRow.prefab");
            pulseClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimationRoot + "/WinPulse.anim");

            if (config == null || symbolSlotPrefab == null || paytableRowPrefab == null || pulseClip == null)
            {
                Debug.LogError("Slot Game: a required asset is missing (config, SymbolSlot prefab, PaytableRow prefab or WinPulse clip). Scene not built.");
                return;
            }

            CreateCamera();
            CreateEventSystem();
            Canvas canvas = CreateCanvas();
            Transform root = canvas.transform;

            // Background
            Image background = CreateImage("Background", root, LoadSprite(UiRoot + "/Panels/background.png"),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(background.rectTransform);

            // The machine (reels + frame + lever)
            MachineParts machine = BuildMachine(root, symbolSlotPrefab);

            // Left column: balance / win / jackpot
            HudBox balanceBox = CreateHudBox(root, "BalanceBox", "BALANCE", new Vector2(-745f, 230f));
            HudBox winBox = CreateHudBox(root, "WinBox", "WIN", new Vector2(-745f, 30f));
            HudBox jackpotBox = CreateHudBox(root, "JackpotBox", "JACKPOT POOL", new Vector2(-745f, -170f));

            // Right column: bet selector / spin / paytable
            HudBox betBox = CreateHudBox(root, "BetBox", "BET", new Vector2(745f, 230f));
            Button betDown = CreateSpriteButton("BetDownButton", betBox.Root, "arrow_left", false,
                new Vector2(-135f, -12f), new Vector2(76f, 76f));
            Button betUp = CreateSpriteButton("BetUpButton", betBox.Root, "arrow_right", false,
                new Vector2(135f, -12f), new Vector2(76f, 76f));
            Button spinButton = CreateBoxButton("SpinButton", root, "SPIN", 72, new Vector2(745f, 30f), BoxSize);
            Button paytableButton = CreateBoxButton("PaytableButton", root, "PAYTABLE", 48, new Vector2(745f, -170f), BoxSize);

            // Bonus controls: best win display, auto-spin and music toggles
            HudBox bestWinBox = CreateHudBox(root, "BestWinBox", "BEST WIN", new Vector2(-745f, -370f));
            Button autoSpinButton = CreateBoxButton("AutoSpinButton", root, "AUTO: OFF", 28, new Vector2(646f, -370f), SmallBoxSize);
            Button musicButton = CreateBoxButton("MusicButton", root, "MUSIC: ON", 28, new Vector2(844f, -370f), SmallBoxSize);

            // HUD component
            HudView hud = new GameObject("Hud").AddComponent<HudView>();
            hud.transform.SetParent(root, false);
            Animation pulse = winBox.Value.gameObject.AddComponent<Animation>();
            pulse.playAutomatically = false;
            pulse.clip = pulseClip;
            SetReference(hud, "balanceText", balanceBox.Value);
            SetReference(hud, "betText", betBox.Value);
            SetReference(hud, "jackpotText", jackpotBox.Value);
            SetReference(hud, "winTitleText", winBox.Title);
            SetReference(hud, "winText", winBox.Value);
            SetReference(hud, "winPulse", pulse);
            SetReference(hud, "winPulseClip", pulseClip);
            SetReference(hud, "bestWinText", bestWinBox.Value);
            SetReference(hud, "autoSpinLabel", autoSpinButton.GetComponentInChildren<Text>());
            SetReference(hud, "musicLabel", musicButton.GetComponentInChildren<Text>());

            // Popups (built last so they draw on top)
            PaytablePopup paytable = BuildPaytablePopup(root, paytableRowPrefab);
            GameOverPopup gameOver = BuildGameOverPopup(root);

            // Controller + audio
            GameObject controllerObject = new GameObject("GameController");
            SlotAudio audio = controllerObject.AddComponent<SlotAudio>();
            ConfigureAudio(controllerObject, audio);
            SlotMachineController controller = controllerObject.AddComponent<SlotMachineController>();

            SetReference(controller, "config", config);
            SetArray(controller, "reels", machine.Reels);
            SetReference(controller, "lever", machine.Lever);
            SetReference(controller, "hud", hud);
            SetReference(controller, "paytablePopup", paytable);
            SetReference(controller, "gameOverPopup", gameOver);
            SetReference(controller, "slotAudio", audio);
            SetReference(controller, "spinButton", spinButton);
            SetReference(controller, "betUpButton", betUp);
            SetReference(controller, "betDownButton", betDown);
            SetReference(controller, "paytableButton", paytableButton);
            SetReference(controller, "autoSpinButton", autoSpinButton);
            SetReference(controller, "musicButton", musicButton);
            SetReference(controller, "winHighlight", machine.Highlight);
            SetReference(controller, "machineShake", machine.Shake);

            // Popups start hidden.
            paytable.gameObject.SetActive(false);
            gameOver.gameObject.SetActive(false);

            ValidateSceneReferences();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private struct MachineParts
        {
            public Reel[] Reels;
            public LeverView Lever;
            public WinHighlight Highlight;
            public ShakeEffect Shake;
        }

        private struct HudBox
        {
            public RectTransform Root;
            public Text Title;
            public Text Value;
        }

        private static MachineParts BuildMachine(Transform canvasRoot, GameObject symbolSlotPrefab)
        {
            // MachineRoot sits on the bottom edge, pivot at bottom-centre. Children use "art pixel" coordinates.
            RectTransform machineRoot = CreateRect("MachineRoot", canvasRoot);
            machineRoot.anchorMin = machineRoot.anchorMax = new Vector2(0.5f, 0f);
            machineRoot.pivot = new Vector2(0.5f, 0f);
            machineRoot.sizeDelta = new Vector2(MachineWidth, MachineHeight);
            machineRoot.localScale = Vector3.one * MachineScale;
            machineRoot.anchoredPosition = new Vector2(-50f, 0f); // The art is slightly right-heavy; nudge to centre it.

            Vector2 fullArt = new Vector2(MachineWidth, MachineHeight);
            Vector2 artCentre = new Vector2(0f, MachineHeight / 2f);

            CreateMachineLayer("ReelBackgrounds", machineRoot, "machine_reel_background", fullArt, artCentre);

            Reel[] reels = new Reel[ReelCentresX.Length];
            for (int i = 0; i < reels.Length; i++)
            {
                RectTransform reelRect = CreateRect("Reel_" + (i + 1), machineRoot);
                Vector2 position = new Vector2(ReelCentresX[i] - MachineWidth / 2f, MachineHeight - ReelCentreY);
                SetRect(reelRect, new Vector2(0.5f, 0f), position, ReelSize);
                reelRect.gameObject.AddComponent<RectMask2D>();

                Reel reel = reelRect.gameObject.AddComponent<Reel>();
                SetReference(reel, "symbolSlotPrefab", symbolSlotPrefab);
                reels[i] = reel;
            }

            // Glowing bar over the middle row (the payline). Sits above the reels, below the frame.
            RectTransform highlightRect = CreateRect("WinHighlight", machineRoot);
            SetRect(highlightRect, new Vector2(0.5f, 0f),
                new Vector2((ReelCentresX[1] - MachineWidth / 2f), MachineHeight - ReelCentreY),
                new Vector2(ReelCentresX[2] - ReelCentresX[0] + ReelSize.x, 104f));
            Image highlightImage = highlightRect.gameObject.AddComponent<Image>();
            highlightImage.color = new Color(1f, 0.85f, 0.3f, 0f);
            highlightImage.raycastTarget = false;
            WinHighlight winHighlight = highlightRect.gameObject.AddComponent<WinHighlight>();
            SetReference(winHighlight, "highlight", highlightImage);

            CreateMachineLayer("Frame", machineRoot, "machine_frame", fullArt, artCentre);

            // Lever sits on top of the frame.
            Image leverImage = CreateMachineLayer("Lever", machineRoot, "lever_up", fullArt, artCentre);
            RectTransform hitRect = CreateRect("LeverHitArea", leverImage.transform);
            // Position is relative to the lever layer's centre: x = artX - 408, y = 312 - artY.
            SetRect(hitRect, new Vector2(0.5f, 0.5f), new Vector2(719f - MachineWidth / 2f, MachineHeight / 2f - 431f),
                new Vector2(120f, 300f));

            Image hitImage = hitRect.gameObject.AddComponent<Image>();
            hitImage.color = new Color(0f, 0f, 0f, 0f); // invisible but clickable
            Button hitButton = hitRect.gameObject.AddComponent<Button>();
            hitButton.transition = Selectable.Transition.None;
            hitButton.navigation = new Navigation { mode = Navigation.Mode.None };

            LeverView lever = leverImage.gameObject.AddComponent<LeverView>();
            SetReference(lever, "leverImage", leverImage);
            SetReference(lever, "hitArea", hitButton);
            SetReference(lever, "leverUp", LoadSprite(UiRoot + "/Machine/lever_up.png"));
            SetReference(lever, "leverDown", LoadSprite(UiRoot + "/Machine/lever_down.png"));

            ShakeEffect shake = machineRoot.gameObject.AddComponent<ShakeEffect>();

            return new MachineParts { Reels = reels, Lever = lever, Highlight = winHighlight, Shake = shake };
        }

        private static Image CreateMachineLayer(string name, Transform parent, string spriteName, Vector2 size, Vector2 position)
        {
            Image image = CreateImage(name, parent, LoadSprite($"{UiRoot}/Machine/{spriteName}.png"),
                new Vector2(0.5f, 0f), position, size);
            image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            image.rectTransform.anchoredPosition = position;
            return image;
        }

        private static HudBox CreateHudBox(Transform parent, string name, string title, Vector2 position)
        {
            Image box = CreateImage(name, parent, LoadSprite(UiRoot + "/Panels/hud_box.png"),
                new Vector2(0.5f, 0.5f), position, new Vector2(395f, 166f));

            Text titleText = CreateText("Title", box.transform, title, 26, Ice, TextAnchor.MiddleCenter,
                new Vector2(0f, 40f), new Vector2(340f, 34f));
            Text valueText = CreateText("Value", box.transform, "0", 54, Gold, TextAnchor.MiddleCenter,
                new Vector2(0f, -12f), new Vector2(240f, 70f));

            return new HudBox { Root = box.rectTransform, Title = titleText, Value = valueText };
        }

        private static Button CreateBoxButton(string name, Transform parent, string label, int fontSize,
            Vector2 position, Vector2 size)
        {
            Image image = CreateImage(name, parent, LoadSprite(UiRoot + "/Panels/hud_box.png"),
                new Vector2(0.5f, 0.5f), position, size);
            image.raycastTarget = true;

            Button button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1f, 0.92f, 0.75f),
                pressedColor = new Color(0.7f, 0.7f, 0.7f),
                selectedColor = Color.white,
                disabledColor = new Color(0.45f, 0.45f, 0.45f, 1f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };

            CreateText("Label", image.transform, label, fontSize, Gold, TextAnchor.MiddleCenter,
                Vector2.zero, new Vector2(size.x - 40f, size.y - 20f));
            return button;
        }

        private static PaytablePopup BuildPaytablePopup(Transform parent, GameObject rowPrefab)
        {
            RectTransform root = CreateRect("PaytablePopup", parent);
            Stretch(root);
            CreateDim(root);

            Image panel = CreateImage("Panel", root, LoadSprite(UiRoot + "/Panels/popup_panel.png"),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 606f));

            CreateText("Title", panel.transform, "PAYTABLE", 56, Gold, TextAnchor.MiddleCenter,
                new Vector2(0f, 215f), new Vector2(700f, 70f));

            RectTransform rows = CreateRect("Rows", panel.transform);
            SetRect(rows, new Vector2(0.5f, 0.5f), new Vector2(0f, -35f), new Vector2(900f, 380f));
            VerticalLayoutGroup layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            CreateText("Note", panel.transform, "Match all three reels on the middle line to win!", 28, Ice,
                TextAnchor.MiddleCenter, new Vector2(0f, -250f), new Vector2(900f, 40f));

            Button close = CreateSpriteButton("CloseButton", panel.transform, "close", false,
                new Vector2(515f, 245f), new Vector2(96f, 96f));

            PaytablePopup popup = root.gameObject.AddComponent<PaytablePopup>();
            SetReference(popup, "rowContainer", rows);
            SetReference(popup, "rowPrefab", rowPrefab);
            SetReference(popup, "closeButton", close);
            return popup;
        }

        private static GameOverPopup BuildGameOverPopup(Transform parent)
        {
            RectTransform root = CreateRect("GameOverPopup", parent);
            Stretch(root);
            CreateDim(root);

            Image panel = CreateImage("Panel", root, LoadSprite(UiRoot + "/Panels/popup_panel.png"),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 505f));

            Text message = CreateText("Message", panel.transform, "OUT OF CREDITS\nPlay again?", 60, Gold,
                TextAnchor.MiddleCenter, new Vector2(0f, 60f), new Vector2(850f, 220f));

            Button yes = CreateSpriteButton("YesButton", panel.transform, "yes", true, new Vector2(-190f, -135f), new Vector2(290f, 127f));
            Button no = CreateSpriteButton("NoButton", panel.transform, "no", true, new Vector2(190f, -135f), new Vector2(290f, 127f));

            GameOverPopup popup = root.gameObject.AddComponent<GameOverPopup>();
            SetReference(popup, "messageText", message);
            SetReference(popup, "yesButton", yes);
            SetReference(popup, "noButton", no);
            return popup;
        }

        private static void CreateDim(Transform parent)
        {
            Image dim = CreateImage("Dim", parent, null, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(dim.rectTransform);
            dim.color = new Color(0f, 0f, 0f, 0.7f);
            dim.raycastTarget = true; // blocks clicks on everything behind the popup
        }

        private static void ConfigureAudio(GameObject host, SlotAudio audio)
        {
            AudioSource effects = host.GetComponent<AudioSource>();
            AudioSource loop = host.AddComponent<AudioSource>();
            AudioSource music = host.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            loop.playOnAwake = false;
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0.35f; // keep the music under the sound effects

            SetReference(audio, "effectsSource", effects);
            SetReference(audio, "loopSource", loop);
            SetReference(audio, "musicSource", music);
            SetReference(audio, "musicClip", LoadClip("music_loop"));
            SetReference(audio, "leverClip", LoadClip("lever"));
            SetReference(audio, "spinLoopClip", LoadClip("spin_loop"));
            SetReference(audio, "reelStopClip", LoadClip("reel_stop"));
            SetReference(audio, "winClip", LoadClip("win"));
            SetReference(audio, "jackpotClip", LoadClip("jackpot"));
            SetReference(audio, "clickClip", LoadClip("click"));
        }

        // =====================================================================
        //  Scene plumbing
        // =====================================================================
        /// <summary>
        /// Safety net: after wiring, report every empty reference slot on our components,
        /// so a missing link shows up as a clear message here instead of an error at runtime.
        /// </summary>
        private static void ValidateSceneReferences()
        {
            MonoBehaviour[] behaviours = Object.FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            int problems = 0;

            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (behaviour == null)
                    continue;

                string typeNamespace = behaviour.GetType().Namespace;
                if (typeNamespace == null || !typeNamespace.StartsWith("SlotGame"))
                    continue;

                SerializedProperty property = new SerializedObject(behaviour).GetIterator();
                bool enterChildren = true;

                while (property.NextVisible(enterChildren))
                {
                    enterChildren = false;
                    bool isEmptyReference = property.propertyType == SerializedPropertyType.ObjectReference
                                            && property.objectReferenceValue == null
                                            && property.name != "m_Script";

                    if (!isEmptyReference)
                        continue;

                    problems++;
                    Debug.LogError($"Slot Game: '{behaviour.name}' ({behaviour.GetType().Name}) has an empty reference: {property.propertyPath}", behaviour);
                }
            }

            Debug.Log(problems == 0
                ? "Slot Game: every reference in the scene is wired."
                : $"Slot Game: {problems} empty reference(s) found, see the errors above.");
        }

        private static void CreateCamera()
        {
            GameObject go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            Camera camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;
        }

        private static void CreateEventSystem()
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem));

            // Unity 6 projects use the new Input System by default; fall back to the old module if it is absent.
            Type newInputModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            Component module = go.AddComponent(newInputModule ?? typeof(StandaloneInputModule));

            // A module added from code has no input actions yet, so clicks would silently do nothing.
            // The Input System module can assign its default actions; call it if it exists.
            module.GetType().GetMethod("AssignDefaultActions")?.Invoke(module, null);
        }

        private static Canvas CreateCanvas()
        {
            GameObject go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        // =====================================================================
        //  Tiny UI helpers
        // =====================================================================
        private static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void SetRect(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rt = CreateRect(name, parent);
            SetRect(rt, anchor, position, size);

            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateText(string name, Transform parent, string content, int fontSize, Color color,
            TextAnchor alignment, Vector2 position, Vector2 size)
        {
            RectTransform rt = CreateRect(name, parent);
            SetRect(rt, new Vector2(0.5f, 0.5f), position, size);

            Text text = rt.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            Outline outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        /// <summary>Makes a button that swaps sprites: normal / highlighted / pressed / disabled.</summary>
        private static Button CreateSpriteButton(string name, Transform parent, string spriteBase, bool threeStates,
            Vector2 position, Vector2 size)
        {
            Sprite normal = LoadSprite($"{UiRoot}/Buttons/{spriteBase}_normal.png");
            Sprite highlight = LoadSprite($"{UiRoot}/Buttons/{spriteBase}_highlight.png");
            Sprite pressed = LoadSprite($"{UiRoot}/Buttons/{spriteBase}_pressed.png");
            Sprite disabled = threeStates ? normal : LoadSprite($"{UiRoot}/Buttons/{spriteBase}_disabled.png");

            Image image = CreateImage(name, parent, normal, new Vector2(0.5f, 0.5f), position, size);
            image.raycastTarget = true;

            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.spriteState = new SpriteState
            {
                highlightedSprite = highlight,
                pressedSprite = pressed,
                selectedSprite = normal,
                disabledSprite = disabled
            };
            return button;
        }

        // =====================================================================
        //  Asset + serialization helpers
        // =====================================================================
        private static Sprite LoadSprite(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                Debug.LogError($"Slot Game: missing sprite at '{path}'. Did you copy the Assets/UI folder into your project?");
            return sprite;
        }

        private static AudioClip LoadClip(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{SoundRoot}/{fileName}.wav");
        }

        private static T CreateOrLoad<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
                return existing;

            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            AssetDatabase.Refresh();
        }

        private static void SetReference(Object target, string field, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);

            if (property == null)
            {
                Debug.LogError($"Slot Game: '{target.GetType().Name}' has no serialized field '{field}'.");
                return;
            }

            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, Object[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            property.arraySize = values.Length;

            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];

            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
