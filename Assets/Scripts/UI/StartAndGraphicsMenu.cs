using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class StartAndGraphicsMenu : MonoBehaviour
{
    private readonly struct QualityPreset
    {
        public readonly string label;
        public readonly string detail;
        public readonly float renderScale;
        public readonly int textureMipLimit;
        public readonly float shadowDistance;
        public readonly int msaaSamples;
        public readonly bool postProcessing;
        public readonly bool enableLightShadows;

        public QualityPreset(string label, string detail, float renderScale, int textureMipLimit,
            float shadowDistance, int msaaSamples, bool postProcessing, bool enableLightShadows)
        {
            this.label = label;
            this.detail = detail;
            this.renderScale = renderScale;
            this.textureMipLimit = textureMipLimit;
            this.shadowDistance = shadowDistance;
            this.msaaSamples = msaaSamples;
            this.postProcessing = postProcessing;
            this.enableLightShadows = enableLightShadows;
        }
    }

    private readonly struct FpsOption
    {
        public readonly string label;
        public readonly string detail;
        public readonly int targetFps;

        public FpsOption(string label, string detail, int targetFps)
        {
            this.label = label;
            this.detail = detail;
            this.targetFps = targetFps;
        }
    }

    private enum MenuView
    {
        Main,
        QualityPicker,
        FpsPicker
    }

    private const string PrefQualityKey = "UAS3_QualityPreset";
    private const string PrefFpsKey = "UAS3_FpsOption";
    private const string PrefDebugHudKey = "UAS3_DebugHud";

    private static readonly QualityPreset[] QualityPresets =
    {
        new QualityPreset(
            "360p (Hemat RAM)",
            "Skala render 50%, tekstur 1/4, bayangan dan efek dimatikan",
            0.50f, 2, 0f, 1, false, false),
        new QualityPreset(
            "720p (Standar)",
            "Skala render 75%, tekstur 1/2, bayangan jarak dekat",
            0.75f, 1, 18f, 1, true, true),
        new QualityPreset(
            "1080p (Tinggi)",
            "Skala render 100%, tekstur penuh, bayangan tajam, MSAA 2x",
            1.00f, 0, 40f, 2, true, true),
        new QualityPreset(
            "Asli (Ultra)",
            "Skala render 100%, tekstur penuh, bayangan penuh, MSAA 4x",
            1.00f, 0, 50f, 4, true, true)
    };

    private static readonly FpsOption[] FpsOptions =
    {
        new FpsOption("30 FPS", "Paling ringan untuk laptop RAM 8 GB", 30),
        new FpsOption("60 FPS", "Halus dan stabil di kebanyakan layar", 60),
        new FpsOption("120 FPS", "Untuk layar dengan refresh rate tinggi", 120),
        new FpsOption("Tanpa batas", "Mengikuti kecepatan maksimum perangkat", -1)
    };

    // Palette aligned with the lab UI (all text pairs verified >= 7:1 WCAG AA)
    private static readonly Color BackdropCol = new Color(0.02f, 0.055f, 0.095f, 0.68f);
    private static readonly Color CardBgCol = new Color(0.039f, 0.110f, 0.180f, 0.95f);
    private static readonly Color RowBgCol = new Color(0.071f, 0.169f, 0.259f, 0.96f);
    private static readonly Color RowHoverCol = new Color(0.110f, 0.245f, 0.365f, 1f);
    private static readonly Color RowActiveBgCol = new Color(0.078f, 0.235f, 0.355f, 1f);
    private static readonly Color RowBorderCol = new Color(0.325f, 0.545f, 0.659f, 0.92f);
    private static readonly Color ActiveBorderCol = new Color(0.361f, 0.882f, 1.000f, 1f);
    private static readonly Color PrimaryBtnCol = new Color(0.043f, 0.369f, 0.502f, 1f);
    private static readonly Color PrimaryHoverCol = new Color(0.065f, 0.465f, 0.620f, 1f);
    private static readonly Color SubTextCol = new Color(0.780f, 0.886f, 0.941f, 1f);
    private static readonly Color AccentTextCol = new Color(0.361f, 0.882f, 1.000f, 1f);
    private static readonly Color DarkOnAccentCol = new Color(0.027f, 0.094f, 0.149f, 1f);

    [SerializeField] private bool openOnStart = true;

    private FirstPersonController fps;
    private Camera mainCamera;
    private Light mainDirectionalLight;
    private LightShadows origMainLightShadows = LightShadows.Soft;
    private bool hasOrigMainLight;

    // Cached URP & quality defaults so Play mode does not dirty PC_RPAsset.asset in Editor
    private UniversalRenderPipelineAsset cachedUrpAsset;
    private float origRenderScale = 1f;
    private float origShadowDistance = 50f;
    private int origMsaaSamples = 1;
    private int origMipLimit;
    private int origVSyncCount;
    private int origTargetFps;
    private bool hasCachedDefaults;

    private int qualityIndex;
    private int fpsIndex;
    private bool debugHudEnabled = true;
    private bool hasEnteredLab;
    private bool isMenuOpen;
    private MenuView currentView = MenuView.Main;

    // Menu UI refs
    private GameObject menuCanvasObj;
    private GameObject mainViewObj;
    private GameObject qualityViewObj;
    private GameObject fpsViewObj;
    private Text mainTitleText;
    private Text mainSubtitleText;
    private Text hardwareHintText;
    private Text qualityValueText;
    private Text fpsValueText;
    private Text debugValueText;
    private Text primaryActionLabel;
    private Button primaryActionButton;

    private Button[] qualityRowBtns;
    private Outline[] qualityRowOutlines;
    private GameObject[] qualityActiveChips;
    private Button[] fpsRowBtns;
    private Outline[] fpsRowOutlines;
    private GameObject[] fpsActiveChips;

    // Corner HUD refs
    private GameObject hudCanvasObj;
    private GameObject debugPanelObj;
    private GameObject hintChipObj;
    private Text debugStatsText;

    private float fpsTimer;
    private int fpsFrames;
    private float smoothedFps;
    private float smoothedMs;

    public bool IsMenuOpen => isMenuOpen;

    private void Awake()
    {
        CacheOriginalSettings();
        LoadSavedOrRecommendedSettings();
        EnsureEventSystem();
        BuildMenuUI();
        BuildHudUI();

        fps = FindAnyObjectByType<FirstPersonController>();
        mainCamera = Camera.main;
        FindMainDirectionalLight();

        ApplyQuality(qualityIndex, savePref: false);
        ApplyFps(fpsIndex, savePref: false);

        if (openOnStart)
        {
            OpenMenu(MenuView.Main);
        }
        else
        {
            hasEnteredLab = true;
            menuCanvasObj.SetActive(false);
            RefreshHudVisibility();
        }
    }

    private void Start()
    {
        if (fps == null) fps = FindAnyObjectByType<FirstPersonController>();
        if (mainCamera == null) mainCamera = Camera.main;
        if (!hasOrigMainLight) FindMainDirectionalLight();

        ApplyQuality(qualityIndex, savePref: false);
        if (isMenuOpen && fps != null)
            fps.SetMovementEnabled(false);
    }

    private void OnDestroy()
    {
#if UNITY_EDITOR
        RestoreOriginalSettings();
#endif
    }

    private void Update()
    {
        UpdatePerfCounters();
        RefreshHudVisibility();

        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.f3Key.wasPressedThisFrame)
            ToggleDebugHud();

        if (isMenuOpen)
        {
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (currentView != MenuView.Main)
                    ShowView(MenuView.Main);
                else if (hasEnteredLab)
                    CloseMenu();
                return;
            }

            if (hasEnteredLab && kb.tabKey.wasPressedThisFrame)
            {
                CloseMenu();
                return;
            }

            return;
        }

        // Open settings anytime during normal lab exploration (never on top of Inspect or Gallery modals)
        if (kb.tabKey.wasPressedThisFrame)
        {
            if (fps == null) fps = FindAnyObjectByType<FirstPersonController>();
            if (fps == null || fps.IsMovementEnabled)
                OpenMenu(MenuView.Main);
        }
    }

    private void OpenMenu(MenuView view)
    {
        if (fps == null) fps = FindAnyObjectByType<FirstPersonController>();
        isMenuOpen = true;
        menuCanvasObj.SetActive(true);
        ShowView(view);
        RefreshMainLabels();
        if (fps != null) fps.SetMovementEnabled(false);
        RefreshHudVisibility();
        SelectPrimaryControl();
    }

    private void CloseMenu()
    {
        hasEnteredLab = true;
        isMenuOpen = false;
        menuCanvasObj.SetActive(false);
        if (fps == null) fps = FindAnyObjectByType<FirstPersonController>();
        if (fps != null) fps.SetMovementEnabled(true);
        RefreshHudVisibility();
    }

    private void ShowView(MenuView view)
    {
        currentView = view;
        mainViewObj.SetActive(view == MenuView.Main);
        qualityViewObj.SetActive(view == MenuView.QualityPicker);
        fpsViewObj.SetActive(view == MenuView.FpsPicker);

        if (view == MenuView.Main)
            SelectPrimaryControl();
        else if (view == MenuView.QualityPicker && qualityRowBtns != null && qualityIndex < qualityRowBtns.Length)
            SelectObject(qualityRowBtns[qualityIndex].gameObject);
        else if (view == MenuView.FpsPicker && fpsRowBtns != null && fpsIndex < fpsRowBtns.Length)
            SelectObject(fpsRowBtns[fpsIndex].gameObject);
    }

    private void SelectPrimaryControl()
    {
        if (primaryActionButton != null && mainViewObj.activeInHierarchy)
            SelectObject(primaryActionButton.gameObject);
    }

    private static void SelectObject(GameObject target)
    {
        if (EventSystem.current != null && target != null)
            EventSystem.current.SetSelectedGameObject(target);
    }

    private void ApplyQuality(int index, bool savePref)
    {
        qualityIndex = Mathf.Clamp(index, 0, QualityPresets.Length - 1);
        QualityPreset preset = QualityPresets[qualityIndex];

        UniversalRenderPipelineAsset urp = GetActiveUrpAsset();
        if (urp != null)
        {
            urp.renderScale = preset.renderScale;
            urp.shadowDistance = preset.shadowDistance;
            urp.msaaSampleCount = preset.msaaSamples;
        }

        QualitySettings.globalTextureMipmapLimit = preset.textureMipLimit;

        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera != null)
        {
            UniversalAdditionalCameraData camData = mainCamera.GetUniversalAdditionalCameraData();
            if (camData != null)
                camData.renderPostProcessing = preset.postProcessing;
        }

        if (mainDirectionalLight != null)
            mainDirectionalLight.shadows = preset.enableLightShadows ? origMainLightShadows : LightShadows.None;

        if (savePref)
        {
            PlayerPrefs.SetInt(PrefQualityKey, qualityIndex);
            PlayerPrefs.Save();
        }

        RefreshMainLabels();
        RefreshPickerStates();
    }

    private void ApplyFps(int index, bool savePref)
    {
        fpsIndex = Mathf.Clamp(index, 0, FpsOptions.Length - 1);
        FpsOption opt = FpsOptions[fpsIndex];

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = opt.targetFps;

        if (savePref)
        {
            PlayerPrefs.SetInt(PrefFpsKey, fpsIndex);
            PlayerPrefs.Save();
        }

        RefreshMainLabels();
        RefreshPickerStates();
    }

    private void ToggleDebugHud()
    {
        debugHudEnabled = !debugHudEnabled;
        PlayerPrefs.SetInt(PrefDebugHudKey, debugHudEnabled ? 1 : 0);
        PlayerPrefs.Save();
        RefreshMainLabels();
        RefreshHudVisibility();
    }

    private void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LoadSavedOrRecommendedSettings()
    {
        int ramMb = SystemInfo.systemMemorySize;
        int defaultQuality = (ramMb > 0 && ramMb <= 9000) ? 1 : 2; // 720p for <=8GB RAM, 1080p for >8GB
        int defaultFps = 1; // 60 FPS

        qualityIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefQualityKey, defaultQuality), 0, QualityPresets.Length - 1);
        fpsIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefFpsKey, defaultFps), 0, FpsOptions.Length - 1);
        debugHudEnabled = PlayerPrefs.GetInt(PrefDebugHudKey, 1) == 1;
    }

    private void CacheOriginalSettings()
    {
        if (hasCachedDefaults) return;
        cachedUrpAsset = GetActiveUrpAsset();
        if (cachedUrpAsset != null)
        {
            origRenderScale = cachedUrpAsset.renderScale;
            origShadowDistance = cachedUrpAsset.shadowDistance;
            origMsaaSamples = cachedUrpAsset.msaaSampleCount;
        }
        origMipLimit = QualitySettings.globalTextureMipmapLimit;
        origVSyncCount = QualitySettings.vSyncCount;
        origTargetFps = Application.targetFrameRate;
        hasCachedDefaults = true;
    }

#if UNITY_EDITOR
    private void RestoreOriginalSettings()
    {
        if (!hasCachedDefaults) return;
        if (cachedUrpAsset != null)
        {
            cachedUrpAsset.renderScale = origRenderScale;
            cachedUrpAsset.shadowDistance = origShadowDistance;
            cachedUrpAsset.msaaSampleCount = origMsaaSamples;
        }
        QualitySettings.globalTextureMipmapLimit = origMipLimit;
        QualitySettings.vSyncCount = origVSyncCount;
        Application.targetFrameRate = origTargetFps;
    }
#endif

    private static UniversalRenderPipelineAsset GetActiveUrpAsset()
    {
        if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset qUrp)
            return qUrp;
        return GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
    }

    private void FindMainDirectionalLight()
    {
        Light[] lights = FindObjectsByType<Light>();
        foreach (Light l in lights)
        {
            if (l.type == LightType.Directional)
            {
                mainDirectionalLight = l;
                origMainLightShadows = l.shadows == LightShadows.None ? LightShadows.Soft : l.shadows;
                hasOrigMainLight = true;
                return;
            }
        }
    }

    private void UpdatePerfCounters()
    {
        fpsFrames++;
        fpsTimer += Time.unscaledDeltaTime;
        if (fpsTimer < 0.25f) return;

        smoothedFps = fpsFrames / fpsTimer;
        smoothedMs = (fpsTimer / Mathf.Max(1, fpsFrames)) * 1000f;
        fpsFrames = 0;
        fpsTimer = 0f;

        if (debugStatsText != null && debugHudEnabled)
        {
            long allocBytes = Profiler.GetTotalAllocatedMemoryLong();
            if (allocBytes <= 0) allocBytes = GC.GetTotalMemory(false);
            int allocMb = Mathf.RoundToInt(allocBytes / (1024f * 1024f));
            int ramGb = Mathf.Max(1, Mathf.RoundToInt(SystemInfo.systemMemorySize / 1024f));
            QualityPreset q = QualityPresets[qualityIndex];
            FpsOption f = FpsOptions[fpsIndex];

            debugStatsText.text =
                $"FPS: {Mathf.RoundToInt(smoothedFps)} ({smoothedMs:0.0} ms)  |  Target: {f.label}\n" +
                $"Kualitas: {q.label}  |  Render: {Mathf.RoundToInt(q.renderScale * 100f)}%\n" +
                $"Memori Unity: {allocMb} MB  |  RAM: {ramGb} GB\n" +
                "Tekan Tab untuk ubah grafis, F3 untuk sembunyikan";
        }
    }

    private void RefreshHudVisibility()
    {
        if (hudCanvasObj == null) return;
        bool inFreeRoam = !isMenuOpen && (fps == null || fps.IsMovementEnabled);
        bool showDebug = debugHudEnabled && !isMenuOpen;
        bool showHint = !debugHudEnabled && inFreeRoam;

        hudCanvasObj.SetActive(showDebug || showHint);
        if (debugPanelObj != null) debugPanelObj.SetActive(showDebug);
        if (hintChipObj != null) hintChipObj.SetActive(showHint);
    }

    private void RefreshMainLabels()
    {
        if (mainTitleText != null)
            mainTitleText.text = hasEnteredLab ? "Pengaturan Grafis dan FPS" : "Wall of Laptop";
        if (mainSubtitleText != null)
            mainSubtitleText.text = hasEnteredLab
                ? "Perubahan langsung diterapkan ke tampilan lab di belakang menu ini."
                : "Lab Anatomi Perangkat Keras Laptop 3D";
        if (primaryActionLabel != null)
            primaryActionLabel.text = hasEnteredLab ? "Lanjutkan" : "Masuk ke Lab";

        if (qualityValueText != null)
            qualityValueText.text = QualityPresets[qualityIndex].label + "  >";
        if (fpsValueText != null)
            fpsValueText.text = FpsOptions[fpsIndex].label + "  >";
        if (debugValueText != null)
            debugValueText.text = debugHudEnabled ? "Aktif" : "Mati";

        if (hardwareHintText != null)
        {
            int ramMb = SystemInfo.systemMemorySize;
            int ramGb = Mathf.Max(1, Mathf.RoundToInt(ramMb / 1024f));
            hardwareHintText.text = ramMb > 0 && ramMb <= 9000
                ? $"RAM terdeteksi: {ramGb} GB. Disarankan 360p atau 720p agar tetap lancar."
                : $"RAM terdeteksi: {ramGb} GB. Bebas pilih 720p, 1080p, atau Asli.";
        }
    }

    private void RefreshPickerStates()
    {
        if (qualityRowBtns != null)
        {
            for (int i = 0; i < qualityRowBtns.Length; i++)
            {
                bool active = i == qualityIndex;
                qualityRowBtns[i].colors = MakeButtonColors(active ? RowActiveBgCol : RowBgCol, RowHoverCol);
                qualityRowOutlines[i].effectColor = active ? ActiveBorderCol : RowBorderCol;
                qualityActiveChips[i].SetActive(active);
            }
        }

        if (fpsRowBtns != null)
        {
            for (int i = 0; i < fpsRowBtns.Length; i++)
            {
                bool active = i == fpsIndex;
                fpsRowBtns[i].colors = MakeButtonColors(active ? RowActiveBgCol : RowBgCol, RowHoverCol);
                fpsRowOutlines[i].effectColor = active ? ActiveBorderCol : RowBorderCol;
                fpsActiveChips[i].SetActive(active);
            }
        }
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    private void BuildMenuUI()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        menuCanvasObj = new GameObject("StartAndGraphicsMenuCanvas");
        menuCanvasObj.transform.SetParent(transform, false);

        Canvas canvas = menuCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;

        CanvasScaler scaler = menuCanvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        menuCanvasObj.AddComponent<GraphicRaycaster>();

        // Scrim keeps the 3D lab live behind the card so quality switches preview immediately
        RectTransform backdrop = CreateRect("Backdrop", menuCanvasObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        backdrop.gameObject.AddComponent<Image>().color = BackdropCol;

        // Centered single card with one crisp perimeter border
        RectTransform card = CreateRect("SettingsCard", menuCanvasObj.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-380f, -305f), new Vector2(380f, 305f));
        card.gameObject.AddComponent<Image>().color = CardBgCol;
        Outline cardOutline = card.gameObject.AddComponent<Outline>();
        cardOutline.effectColor = new Color(0.28f, 0.71f, 0.84f, 0.85f);
        cardOutline.effectDistance = new Vector2(1.5f, -1.5f);

        BuildMainView(card, font);
        BuildQualityPickerView(card, font);
        BuildFpsPickerView(card, font);

        RefreshMainLabels();
        RefreshPickerStates();
    }

    private void BuildMainView(RectTransform card, Font font)
    {
        mainViewObj = CreateRect("MainView", card, Vector2.zero, Vector2.one, new Vector2(36f, 30f), new Vector2(-36f, -30f)).gameObject;
        RectTransform root = mainViewObj.GetComponent<RectTransform>();

        mainTitleText = CreateText("Title", root, font, 38, FontStyle.Bold, Color.white,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -52f), Vector2.zero, TextAnchor.MiddleLeft);

        mainSubtitleText = CreateText("Subtitle", root, font, 19, FontStyle.Normal, SubTextCol,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -86f), new Vector2(0f, -54f), TextAnchor.MiddleLeft);

        hardwareHintText = CreateText("HardwareHint", root, font, 17, FontStyle.Normal, AccentTextCol,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -122f), new Vector2(0f, -92f), TextAnchor.MiddleLeft);

        // YouTube-style clickable setting rows
        qualityValueText = CreateSettingsRow(root, font, "Row_Quality", -144f, 76f,
            "Kualitas grafis", "Atur resolusi render, tekstur, dan bayangan", () => ShowView(MenuView.QualityPicker));

        fpsValueText = CreateSettingsRow(root, font, "Row_Fps", -232f, 76f,
            "Batas FPS", "Batasi frame rate agar suhu dan beban tetap ringan", () => ShowView(MenuView.FpsPicker));

        debugValueText = CreateSettingsRow(root, font, "Row_Debug", -320f, 76f,
            "Overlay debug (FPS dan RAM)", "Tampilkan pembacaan performa di pojok kiri atas", ToggleDebugHud);

        // Primary CTA + subtle secondary Quit button
        primaryActionButton = CreateActionButton(root, font, "PrimaryBtn",
            new Vector2(0f, 0f), new Vector2(0.72f, 0f), new Vector2(0f, 44f), new Vector2(-10f, 106f),
            PrimaryBtnCol, PrimaryHoverCol, ActiveBorderCol, "Masuk ke Lab", CloseMenu, out primaryActionLabel);

        CreateActionButton(root, font, "QuitBtn",
            new Vector2(0.72f, 0f), new Vector2(1f, 0f), new Vector2(10f, 44f), new Vector2(0f, 106f),
            RowBgCol, RowHoverCol, RowBorderCol, "Keluar", QuitApplication, out _);

        Text footerHint = CreateText("FooterHint", root, font, 16, FontStyle.Normal, SubTextCol,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 32f), TextAnchor.MiddleLeft);
        footerHint.text = "Tekan Tab kapan saja saat di lab untuk membuka pengaturan ini lagi.";
    }

    private void BuildQualityPickerView(RectTransform card, Font font)
    {
        qualityViewObj = CreateRect("QualityPickerView", card, Vector2.zero, Vector2.one, new Vector2(36f, 30f), new Vector2(-36f, -30f)).gameObject;
        RectTransform root = qualityViewObj.GetComponent<RectTransform>();

        BuildPickerHeader(root, font, "Kualitas grafis", () => ShowView(MenuView.Main));

        qualityRowBtns = new Button[QualityPresets.Length];
        qualityRowOutlines = new Outline[QualityPresets.Length];
        qualityActiveChips = new GameObject[QualityPresets.Length];

        for (int i = 0; i < QualityPresets.Length; i++)
        {
            int idx = i;
            float topOffset = -96f - i * 98f;
            CreatePickerOptionRow(root, font, "QualityOpt_" + i, topOffset, 84f,
                QualityPresets[i].label, QualityPresets[i].detail,
                () =>
                {
                    ApplyQuality(idx, savePref: true);
                    ShowView(MenuView.Main);
                },
                out qualityRowBtns[i], out qualityRowOutlines[i], out qualityActiveChips[i]);
        }

        Text tip = CreateText("QualityTip", root, font, 16, FontStyle.Normal, SubTextCol,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 36f), TextAnchor.MiddleLeft);
        tip.text = "Pilihan langsung berlaku pada tampilan lab tanpa perlu memulai ulang.";
    }

    private void BuildFpsPickerView(RectTransform card, Font font)
    {
        fpsViewObj = CreateRect("FpsPickerView", card, Vector2.zero, Vector2.one, new Vector2(36f, 30f), new Vector2(-36f, -30f)).gameObject;
        RectTransform root = fpsViewObj.GetComponent<RectTransform>();

        BuildPickerHeader(root, font, "Batas FPS", () => ShowView(MenuView.Main));

        fpsRowBtns = new Button[FpsOptions.Length];
        fpsRowOutlines = new Outline[FpsOptions.Length];
        fpsActiveChips = new GameObject[FpsOptions.Length];

        for (int i = 0; i < FpsOptions.Length; i++)
        {
            int idx = i;
            float topOffset = -96f - i * 98f;
            CreatePickerOptionRow(root, font, "FpsOpt_" + i, topOffset, 84f,
                FpsOptions[i].label, FpsOptions[i].detail,
                () =>
                {
                    ApplyFps(idx, savePref: true);
                    ShowView(MenuView.Main);
                },
                out fpsRowBtns[i], out fpsRowOutlines[i], out fpsActiveChips[i]);
        }

        Text tip = CreateText("FpsTip", root, font, 16, FontStyle.Normal, SubTextCol,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 36f), TextAnchor.MiddleLeft);
        tip.text = "VSync dimatikan otomatis agar target FPS mengikuti pilihan ini.";
    }

    private void BuildPickerHeader(RectTransform root, Font font, string heading, UnityEngine.Events.UnityAction onBack)
    {
        CreateActionButton(root, font, "BackBtn",
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -58f), new Vector2(146f, -8f),
            RowBgCol, RowHoverCol, RowBorderCol, "< Kembali", onBack, out _);

        Text title = CreateText("PickerTitle", root, font, 30, FontStyle.Bold, Color.white,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(166f, -60f), new Vector2(0f, -6f), TextAnchor.MiddleLeft);
        title.text = heading;
    }

    private Text CreateSettingsRow(RectTransform parent, Font font, string name, float topY, float height,
        string label, string desc, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rt = CreateRect(name, parent,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, topY - height), new Vector2(0f, topY));
        Image bg = rt.gameObject.AddComponent<Image>();
        bg.color = Color.white;

        Outline ol = rt.gameObject.AddComponent<Outline>();
        ol.effectColor = RowBorderCol;
        ol.effectDistance = new Vector2(1.2f, -1.2f);

        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        btn.colors = MakeButtonColors(RowBgCol, RowHoverCol);
        btn.onClick.AddListener(onClick);

        Text title = CreateText("Label", rt, font, 21, FontStyle.Bold, Color.white,
            new Vector2(0f, 0.48f), new Vector2(0.60f, 0.94f), new Vector2(20f, 0f), Vector2.zero, TextAnchor.MiddleLeft);
        title.text = label;

        Text sub = CreateText("Desc", rt, font, 15, FontStyle.Normal, SubTextCol,
            new Vector2(0f, 0.08f), new Vector2(0.60f, 0.48f), new Vector2(20f, 0f), Vector2.zero, TextAnchor.MiddleLeft);
        sub.text = desc;

        Text val = CreateText("Value", rt, font, 19, FontStyle.Bold, AccentTextCol,
            new Vector2(0.60f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-20f, 0f), TextAnchor.MiddleRight);
        return val;
    }

    private void CreatePickerOptionRow(RectTransform parent, Font font, string name, float topY, float height,
        string label, string detail, UnityEngine.Events.UnityAction onClick,
        out Button btn, out Outline outline, out GameObject activeChip)
    {
        RectTransform rt = CreateRect(name, parent,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, topY - height), new Vector2(0f, topY));
        Image bgImg = rt.gameObject.AddComponent<Image>();
        bgImg.color = Color.white;

        outline = rt.gameObject.AddComponent<Outline>();
        outline.effectColor = RowBorderCol;
        outline.effectDistance = new Vector2(1.4f, -1.4f);

        btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = bgImg;
        btn.colors = MakeButtonColors(RowBgCol, RowHoverCol);
        btn.onClick.AddListener(onClick);

        Text title = CreateText("OptTitle", rt, font, 22, FontStyle.Bold, Color.white,
            new Vector2(0f, 0.48f), new Vector2(0.80f, 0.94f), new Vector2(20f, 0f), Vector2.zero, TextAnchor.MiddleLeft);
        title.text = label;

        Text sub = CreateText("OptDetail", rt, font, 16, FontStyle.Normal, SubTextCol,
            new Vector2(0f, 0.08f), new Vector2(0.80f, 0.48f), new Vector2(20f, 0f), Vector2.zero, TextAnchor.MiddleLeft);
        sub.text = detail;

        // Explicit text-backed state chip so active selection never relies on color alone
        RectTransform chipRt = CreateRect("ActiveChip", rt,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-104f, -17f), new Vector2(-18f, 17f));
        chipRt.gameObject.AddComponent<Image>().color = AccentTextCol;
        Text chipLbl = CreateText("ChipLabel", chipRt, font, 16, FontStyle.Bold, DarkOnAccentCol,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
        chipLbl.text = "Aktif";
        activeChip = chipRt.gameObject;
    }

    private Button CreateActionButton(RectTransform parent, Font font, string name,
        Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
        Color baseCol, Color hoverCol, Color borderCol, string label,
        UnityEngine.Events.UnityAction onClick, out Text labelText)
    {
        RectTransform rt = CreateRect(name, parent, aMin, aMax, oMin, oMax);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = Color.white;

        Outline ol = rt.gameObject.AddComponent<Outline>();
        ol.effectColor = borderCol;
        ol.effectDistance = new Vector2(1.4f, -1.4f);

        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = MakeButtonColors(baseCol, hoverCol);
        btn.onClick.AddListener(onClick);

        labelText = CreateText("Label", rt, font, 21, FontStyle.Bold, Color.white,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
        labelText.text = label;
        return btn;
    }

    private void BuildHudUI()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        hudCanvasObj = new GameObject("GraphicsHudCanvas");
        hudCanvasObj.transform.SetParent(transform, false);

        Canvas canvas = hudCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = hudCanvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Debug readout (top-left)
        RectTransform dbg = CreateRect("DebugPanel", hudCanvasObj.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -138f), new Vector2(465f, -20f));
        dbg.gameObject.AddComponent<Image>().color = new Color(0.039f, 0.110f, 0.180f, 0.88f);
        Outline dbgOl = dbg.gameObject.AddComponent<Outline>();
        dbgOl.effectColor = RowBorderCol;
        dbgOl.effectDistance = new Vector2(1.2f, -1.2f);
        debugPanelObj = dbg.gameObject;

        debugStatsText = CreateText("DebugStats", dbg, font, 16, FontStyle.Normal, Color.white,
            Vector2.zero, Vector2.one, new Vector2(14f, 10f), new Vector2(-14f, -10f), TextAnchor.UpperLeft);
        debugStatsText.lineSpacing = 1.25f;
        debugStatsText.text = "Mengukur performa...";

        // Compact non-intrusive shortcut chip when Debug HUD is turned off
        RectTransform chip = CreateRect("ShortcutHint", hudCanvasObj.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -62f), new Vector2(276f, -20f));
        chip.gameObject.AddComponent<Image>().color = new Color(0.039f, 0.110f, 0.180f, 0.86f);
        Outline chipOl = chip.gameObject.AddComponent<Outline>();
        chipOl.effectColor = RowBorderCol;
        chipOl.effectDistance = new Vector2(1.2f, -1.2f);
        hintChipObj = chip.gameObject;

        Text chipTxt = CreateText("HintText", chip, font, 16, FontStyle.Bold, Color.white,
            Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f), TextAnchor.MiddleLeft);
        chipTxt.text = "Tab: Kualitas dan FPS";
    }

    private static ColorBlock MakeButtonColors(Color normal, Color highlighted)
    {
        ColorBlock cb = ColorBlock.defaultColorBlock;
        cb.normalColor = normal;
        cb.highlightedColor = highlighted;
        cb.pressedColor = Color.Lerp(normal, Color.black, 0.22f);
        cb.selectedColor = highlighted;
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        return cb;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = oMin;
        rt.offsetMax = oMax;
        return rt;
    }

    private static Text CreateText(string name, Transform parent, Font font, int size, FontStyle style, Color col,
        Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, TextAnchor align)
    {
        RectTransform rt = CreateRect(name, parent, aMin, aMax, oMin, oMax);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = col;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
