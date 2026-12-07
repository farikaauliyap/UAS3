using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class InspectManager : MonoBehaviour
{
    public static InspectManager Instance { get; private set; }

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    [Header("Inspect Stage")]
    [SerializeField] private float inspectDistance = 1.15f;
    [SerializeField] private float minZoomDistance = 0.45f;
    [SerializeField] private float maxZoomDistance = 2.05f;
    [SerializeField] private float leftViewportRatio = 0.46f;
    [SerializeField] private float zoomStepPerNotch = 0.14f;
    [SerializeField] private float targetModelSize = 0.46f;
    [SerializeField] private float rotateSpeed = 0.35f;

    private FirstPersonController fps;
    private Camera cam;

    private InspectableComponent activeSource;
    private Transform highlightedShowcase;
    private MaterialPropertyBlock showcaseGlow;
    private GameObject inspectPivot;
    private Light inspectLight;
    private float currentZoom;
    private float targetZoom;
    private float flyProgress;
    private Vector3 flyStartWorldPos;

    // Right-side Hologram UI
    private GameObject holoCanvasObj;
    private Text categoryText;
    private Text titleText;
    private Text specText;
    private Text descText;

    public bool IsInspecting => activeSource != null;

    private void Awake()
    {
        Instance = this;
        EnsureEventSystem();
        BuildHologramUI();
        holoCanvasObj.SetActive(false);
    }

    private void Start()
    {
        fps = FindAnyObjectByType<FirstPersonController>();
        cam = Camera.main;
    }

    private void Update()
    {
        if (!IsInspecting) return;

        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null || mouse == null) return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            EndInspect();
            return;
        }

        // Normalize scroll wheel per notch so zoom feels crisp on both 1.0 and 120.0 scroll drivers
        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
            targetZoom = Mathf.Clamp(targetZoom - Mathf.Sign(scroll) * zoomStepPerNotch, minZoomDistance, maxZoomDistance);
        currentZoom = Mathf.Lerp(currentZoom, targetZoom, Time.deltaTime * 12f);

        // Smooth fly-in to left-center stage in front of camera
        flyProgress = Mathf.Min(1f, flyProgress + Time.deltaTime * 4.5f);
        float eased = 1f - Mathf.Pow(1f - flyProgress, 3f);
        Vector3 stagePos = GetStageWorldPosition();
        inspectPivot.transform.position = Vector3.Lerp(flyStartWorldPos, stagePos, eased);

        if (inspectLight != null && cam != null)
            inspectLight.transform.position = cam.transform.position + cam.transform.forward * 0.45f + cam.transform.up * 0.35f - cam.transform.right * 0.2f;

        // Drag mouse rotates the inspected model 360 deg in place (character does not move)
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (mouse.leftButton.isPressed && !overUI && cam != null)
        {
            Vector2 delta = mouse.delta.ReadValue() * rotateSpeed;
            inspectPivot.transform.Rotate(cam.transform.up, -delta.x, Space.World);
            inspectPivot.transform.Rotate(cam.transform.right, delta.y, Space.World);
        }
    }

    public void BeginInspect(InspectableComponent target)
    {
        if (target == null || IsInspecting) return;
        if (cam == null) cam = Camera.main;
        if (fps == null) fps = FindAnyObjectByType<FirstPersonController>();
        if (cam == null) return;

        activeSource = target;
        currentZoom = inspectDistance;
        targetZoom = inspectDistance;
        flyProgress = 0f;

        // Clone the component for clean inspection without ever corrupting original scene transforms
        inspectPivot = new GameObject("InspectPivot_" + target.componentName);
        GameObject clone = Instantiate(target.gameObject);
        foreach (Collider col in clone.GetComponentsInChildren<Collider>(true)) Destroy(col);
        foreach (MonoBehaviour mb in clone.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);

        clone.SetActive(true);
        clone.transform.SetParent(inspectPivot.transform, false);
        clone.transform.localPosition = Vector3.zero;
        clone.transform.localRotation = target.transform.rotation;
        clone.transform.localScale = target.transform.lossyScale;

        // Normalize visual bounds so every part (tiny Wi-Fi card or big Display) frames cleanly
        if (TryGetBounds(clone, out Bounds b))
        {
            flyStartWorldPos = target.transform.position;
            float maxDim = Mathf.Max(b.size.x, b.size.y, b.size.z);
            float scale = maxDim > 1e-5f ? targetModelSize / maxDim : 1f;
            clone.transform.localScale *= scale;

            if (TryGetBounds(clone, out Bounds scaledBounds))
                clone.transform.position += inspectPivot.transform.position - scaledBounds.center;
        }
        else
        {
            flyStartWorldPos = target.transform.position;
        }

        inspectPivot.transform.position = flyStartWorldPos;
        // Present top face clearly toward viewer when Inspect opens
        inspectPivot.transform.rotation = Quaternion.LookRotation(-cam.transform.forward, Vector3.up) * Quaternion.Euler(48f, -16f, 0f);

        // Temporarily hide original while inspecting clone
        activeSource.gameObject.SetActive(false);

        if (inspectLight == null)
        {
            GameObject lightObj = new GameObject("InspectLight");
            inspectLight = lightObj.AddComponent<Light>();
            inspectLight.type = LightType.Point;
            inspectLight.color = new Color(0.95f, 0.98f, 1f);
            inspectLight.intensity = 4.5f;
            inspectLight.range = 4.5f;
            inspectLight.shadows = LightShadows.None;
        }
        inspectLight.enabled = true;

        // Populate info panel on the right side without bracket/all-caps styling
        categoryText.text = target.category;
        titleText.text = target.componentName;
        specText.text = target.shortSpec;
        descText.text = target.description;
        holoCanvasObj.SetActive(true);

        HighlightShowcase(target.LinkedShowcase);

        if (fps != null) fps.SetMovementEnabled(false);
    }

    private void HighlightShowcase(Transform showcase)
    {
        if (showcase == null || showcase == highlightedShowcase) return;

        if (showcaseGlow == null)
        {
            Color amber = new Color(1f, 0.50f, 0.08f);
            showcaseGlow = new MaterialPropertyBlock();
            showcaseGlow.SetColor(BaseColor, amber);
            showcaseGlow.SetColor(EmissionColor, amber * 2.2f);
        }

        SetShowcaseGlow(highlightedShowcase, null);
        highlightedShowcase = showcase;
        SetShowcaseGlow(highlightedShowcase, showcaseGlow);
    }

    private static void SetShowcaseGlow(Transform showcase, MaterialPropertyBlock glow)
    {
        if (showcase == null) return;
        showcase.Find("FloorPad_GlowRing")?.GetComponent<Renderer>()?.SetPropertyBlock(glow);
        showcase.Find("Sign_TopGlow")?.GetComponent<Renderer>()?.SetPropertyBlock(glow);
        showcase.Find("Sign_BottomGlow")?.GetComponent<Renderer>()?.SetPropertyBlock(glow);
    }

    private void OnDestroy()
    {
        SetShowcaseGlow(highlightedShowcase, null);
        if (Instance == this) Instance = null;
    }

    public void EndInspect()
    {
        if (!IsInspecting) return;

        if (inspectPivot != null) Destroy(inspectPivot);
        if (inspectLight != null) inspectLight.enabled = false;
        if (activeSource != null) activeSource.gameObject.SetActive(true);

        activeSource = null;
        holoCanvasObj.SetActive(false);

        if (fps != null) fps.SetMovementEnabled(true);
    }

    private Vector3 GetStageWorldPosition()
    {
        // Keep model centered inside the open left area regardless of screen aspect ratio or zoom distance
        float halfHeight = currentZoom * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfWidth = halfHeight * cam.aspect;
        float horizontalOffset = halfWidth * leftViewportRatio;

        return cam.transform.position
            + cam.transform.forward * currentZoom
            - cam.transform.right * horizontalOffset;
    }

    private static bool TryGetBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { bounds = default; return false; }
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    private void BuildHologramUI()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        holoCanvasObj = new GameObject("HologramInspectCanvas");
        holoCanvasObj.transform.SetParent(transform, false);

        Canvas canvas = holoCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = holoCanvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        holoCanvasObj.AddComponent<GraphicRaycaster>();

        // Right-side translucent Hologram Panel with one clean perimeter outline
        RectTransform panel = CreateRect("HologramPanel", holoCanvasObj.transform,
            new Vector2(0.58f, 0.14f), new Vector2(0.95f, 0.86f), Vector2.zero, Vector2.zero);
        Image panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.color = new Color(0.04f, 0.11f, 0.18f, 0.88f);
        Outline panelOutline = panel.gameObject.AddComponent<Outline>();
        panelOutline.effectColor = new Color(0.28f, 0.78f, 0.94f, 0.55f);
        panelOutline.effectDistance = new Vector2(1.5f, -1.5f);

        categoryText = CreateText("CategoryText", panel, font, 20, FontStyle.Bold, new Color(0.42f, 0.88f, 0.98f, 1f),
            new Vector2(0f, 0.88f), new Vector2(0.88f, 0.95f), new Vector2(36f, 0f), new Vector2(-12f, 0f));

        titleText = CreateText("TitleText", panel, font, 33, FontStyle.Bold, Color.white,
            new Vector2(0f, 0.75f), new Vector2(1f, 0.88f), new Vector2(36f, 0f), new Vector2(-36f, 0f));

        // Spec highlight container
        RectTransform specBox = CreateRect("SpecBox", panel, new Vector2(0f, 0.62f), new Vector2(1f, 0.73f), new Vector2(36f, 0f), new Vector2(-36f, 0f));
        specBox.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.22f, 0.34f, 0.82f);
        specText = CreateText("SpecText", specBox, font, 20, FontStyle.Normal, new Color(0.76f, 0.95f, 1f, 1f),
            Vector2.zero, Vector2.one, new Vector2(16f, 8f), new Vector2(-16f, -8f));

        descText = CreateText("DescText", panel, font, 22, FontStyle.Normal, new Color(0.90f, 0.94f, 0.98f, 1f),
            new Vector2(0f, 0.18f), new Vector2(1f, 0.58f), new Vector2(36f, 0f), new Vector2(-36f, 0f));
        descText.lineSpacing = 1.28f;

        // Footer controls hint
        Text hintText = CreateText("HintText", panel, font, 16, FontStyle.Normal, new Color(0.68f, 0.84f, 0.92f, 0.92f),
            new Vector2(0f, 0.03f), new Vector2(0.74f, 0.13f), new Vector2(36f, 0f), new Vector2(-8f, 0f));
        hintText.text = "Tahan klik kiri lalu geser untuk memutar. Scroll untuk zoom, tekan Esc untuk keluar.";

        // Close button
        RectTransform btnRect = CreateRect("CloseButton", panel, new Vector2(0.76f, 0.04f), new Vector2(0.95f, 0.115f), Vector2.zero, Vector2.zero);
        Image btnImg = btnRect.gameObject.AddComponent<Image>();
        btnImg.color = new Color(0.10f, 0.48f, 0.66f, 0.95f);
        Button closeBtn = btnRect.gameObject.AddComponent<Button>();
        closeBtn.targetGraphic = btnImg;
        closeBtn.onClick.AddListener(EndInspect);

        Text btnLabel = CreateText("CloseLabel", btnRect, font, 20, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        btnLabel.alignment = TextAnchor.MiddleCenter;
        btnLabel.text = "Tutup (Esc)";
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return rt;
    }

    private static Text CreateText(string name, Transform parent, Font font, int size, FontStyle style, Color color,
        Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        RectTransform rt = CreateRect(name, parent, aMin, aMax, oMin, oMax);
        Text txt = rt.gameObject.AddComponent<Text>();
        txt.font = font;
        txt.fontSize = size;
        txt.fontStyle = style;
        txt.color = color;
        txt.alignment = TextAnchor.UpperLeft;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        return txt;
    }
}
