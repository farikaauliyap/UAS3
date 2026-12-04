using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Networking;
using UnityEngine.UI;

// Public S3 / R2 / Supabase manifest JSON format:
// { "photos": [ { "owner": "Nama", "laptop": "Model Laptop", "caption": "Catatan", "imageUrl": "https://.../foto.jpg" } ] }
public class ShowYourLaptopBoard : MonoBehaviour, IInteractable
{
    [Serializable]
    private class PhotoManifest
    {
        public PhotoEntry[] photos;
    }

    [Serializable]
    private class PhotoEntry
    {
        public string owner;
        public string laptop;
        public string caption;
        public string imageUrl;
    }

    private class LoadedPhoto
    {
        public string owner;
        public string laptop;
        public string caption;
        public Texture2D texture;
        public bool ownsTexture;
    }

    [Header("S3 / Cloud Storage (Public Read)")]
    [Tooltip("URL public manifest.json di AWS S3 / Cloudflare R2 / Supabase Storage. Kosongkan untuk mode offline/demo lokal.")]
    [SerializeField] private string s3ManifestUrl = "";
    [SerializeField] private int requestTimeoutSeconds = 8;

    [Header("World-Space Wall Grid")]
    [SerializeField] private Transform wallGridContainer;
    [SerializeField] private Vector2 wallGridAreaSize = new Vector2(1080f, 340f);

    private readonly List<LoadedPhoto> photos = new List<LoadedPhoto>();
    private bool isCarouselOpen;
    private bool isLoading;
    private int currentIndex;
    private string sourceStatus = "Galeri lokal";

    private FirstPersonController fps;
    private GameObject carouselCanvasObj;
    private RawImage carouselImage;
    private AspectRatioFitter carouselAspect;
    private Text carouselOwnerText;
    private Text carouselCaptionText;
    private Text carouselCounterText;
    private Text carouselStatusText;

    private void Awake()
    {
        EnsureEventSystem();
        BuildCarouselUI();
        carouselCanvasObj.SetActive(false);
    }

    private void Start()
    {
        fps = FindAnyObjectByType<FirstPersonController>();
        RefreshGallery();
    }

    private void OnDestroy()
    {
        ClearLoadedTextures();
    }

    private void Update()
    {
        if (!isCarouselOpen) return;

        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.escapeKey.wasPressedThisFrame) { CloseCarousel(); return; }
        if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) NextPhoto();
        if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) PrevPhoto();
    }

    public string GetPromptText()
    {
        if (isCarouselOpen) return null;
        string countLabel = isLoading ? "memuat..." : $"{photos.Count} foto";
        return $"Tekan E atau klik untuk buka Show Your Laptop ({countLabel})";
    }

    public void Interact()
    {
        if (isCarouselOpen) return;
        OpenCarousel();
    }

    public void RefreshGallery()
    {
        if (isLoading) return;
        StartCoroutine(LoadGalleryRoutine());
    }

    private IEnumerator LoadGalleryRoutine()
    {
        isLoading = true;
        UpdateStatusLabel("Memuat galeri...");
        ClearLoadedTextures();

        bool loadedFromCloud = false;

        // 1) Try Cloud S3 / S3-compatible public manifest first
        if (!string.IsNullOrWhiteSpace(s3ManifestUrl))
        {
            using (UnityWebRequest req = UnityWebRequest.Get(s3ManifestUrl.Trim()))
            {
                req.timeout = requestTimeoutSeconds;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    PhotoManifest manifest = null;
                    try { manifest = JsonUtility.FromJson<PhotoManifest>(req.downloadHandler.text); }
                    catch (Exception e) { Debug.LogWarning("ShowYourLaptop: JSON S3 invalid: " + e.Message); }

                    if (manifest != null && manifest.photos != null && manifest.photos.Length > 0)
                    {
                        foreach (PhotoEntry entry in manifest.photos)
                        {
                            if (string.IsNullOrWhiteSpace(entry.imageUrl)) continue;
                            using (UnityWebRequest texReq = UnityWebRequestTexture.GetTexture(entry.imageUrl.Trim()))
                            {
                                texReq.timeout = requestTimeoutSeconds;
                                yield return texReq.SendWebRequest();
                                if (texReq.result == UnityWebRequest.Result.Success)
                                {
                                    Texture2D tex = DownloadHandlerTexture.GetContent(texReq);
                                    photos.Add(new LoadedPhoto
                                    {
                                        owner = string.IsNullOrEmpty(entry.owner) ? "Pengunjung" : entry.owner,
                                        laptop = entry.laptop ?? "",
                                        caption = entry.caption ?? "",
                                        texture = tex,
                                        ownsTexture = true
                                    });
                                }
                            }
                        }
                        if (photos.Count > 0)
                        {
                            loadedFromCloud = true;
                            sourceStatus = "Cloud S3 aktif";
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"ShowYourLaptop: Gagal akses S3 ({req.error}), beralih ke foto lokal.");
                }
            }
        }

        // 2) Load real local photos from Assets/StreamingAssets/ShowYourLaptop
        if (!loadedFromCloud)
        {
            LoadLocalStreamingAssetsFallback();
        }

        if (photos.Count == 0)
            sourceStatus = "Belum ada foto";

        currentIndex = 0;
        RebuildWallGrid();
        UpdateStatusLabel(sourceStatus);
        if (isCarouselOpen) ShowPhotoAt(currentIndex);
        isLoading = false;
    }

    private void LoadLocalStreamingAssetsFallback()
    {
        string folder = Path.Combine(Application.streamingAssetsPath, "ShowYourLaptop");
        if (!Directory.Exists(folder)) return;

        string[] files = Directory.GetFiles(folder);
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        foreach (string file in files)
        {
            string ext = Path.GetExtension(file).ToLowerInvariant();
            if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") continue;

            byte[] data = File.ReadAllBytes(file);
            Texture2D tex = new Texture2D(2, 2);
            if (tex.LoadImage(data))
            {
                string ownerName = Path.GetFileNameWithoutExtension(file);
                photos.Add(new LoadedPhoto
                {
                    owner = ownerName,
                    laptop = "",
                    caption = "",
                    texture = tex,
                    ownsTexture = true
                });
            }
            else
            {
                Destroy(tex);
            }
        }

        if (photos.Count > 0)
            sourceStatus = "Galeri lokal";
    }

    // Auto-scales tile sizes on the 3D wall: more uploaded photos => smaller, denser mosaic tiles
    private void RebuildWallGrid()
    {
        if (wallGridContainer == null) return;

        for (int i = wallGridContainer.childCount - 1; i >= 0; i--)
            Destroy(wallGridContainer.GetChild(i).gameObject);

        int n = photos.Count;
        if (n == 0) return;

        GridLayoutGroup grid = wallGridContainer.GetComponent<GridLayoutGroup>();
        if (grid == null) grid = wallGridContainer.gameObject.AddComponent<GridLayoutGroup>();

        float aspect = wallGridAreaSize.x / Mathf.Max(1f, wallGridAreaSize.y);
        int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(n * aspect)));
        int rows = Mathf.Max(1, Mathf.CeilToInt(n / (float)cols));

        float spacing = Mathf.Clamp(18f - n * 0.5f, 4f, 16f);
        float cellW = (wallGridAreaSize.x - spacing * (cols - 1)) / cols;
        float cellH = (wallGridAreaSize.y - spacing * (rows - 1)) / rows;

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cols;
        grid.spacing = new Vector2(spacing, spacing);
        grid.cellSize = new Vector2(cellW, cellH);
        grid.childAlignment = TextAnchor.MiddleCenter;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        for (int i = 0; i < n; i++)
        {
            GameObject card = new GameObject("PhotoTile_" + i);
            card.transform.SetParent(wallGridContainer, false);
            card.AddComponent<Image>().color = new Color(0.95f, 0.97f, 1f, 0.96f);

            // Clipped frame preserves original photo aspect ratio so portrait photos never stretch
            GameObject maskObj = new GameObject("ThumbMask");
            maskObj.transform.SetParent(card.transform, false);
            RectTransform maskRt = maskObj.AddComponent<RectTransform>();
            maskRt.anchorMin = Vector2.zero;
            maskRt.anchorMax = Vector2.one;
            float border = Mathf.Clamp(cellH * 0.04f, 2f, 7f);
            float labelBand = Mathf.Clamp(cellH * 0.16f, 12f, 26f);
            maskRt.offsetMin = new Vector2(border, border + labelBand);
            maskRt.offsetMax = new Vector2(-border, -border);
            maskObj.AddComponent<RectMask2D>();
            maskObj.AddComponent<Image>().color = new Color(0.08f, 0.11f, 0.16f, 1f);

            GameObject imgObj = new GameObject("Thumb");
            imgObj.transform.SetParent(maskObj.transform, false);
            RectTransform imgRt = imgObj.AddComponent<RectTransform>();
            imgRt.anchorMin = Vector2.zero;
            imgRt.anchorMax = Vector2.one;
            imgRt.offsetMin = Vector2.zero;
            imgRt.offsetMax = Vector2.zero;

            RawImage raw = imgObj.AddComponent<RawImage>();
            raw.texture = photos[i].texture;
            AspectRatioFitter arf = imgObj.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            if (photos[i].texture != null && photos[i].texture.height > 0)
                arf.aspectRatio = (float)photos[i].texture.width / photos[i].texture.height;

            GameObject lblObj = new GameObject("Caption");
            lblObj.transform.SetParent(card.transform, false);
            RectTransform lblRt = lblObj.AddComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = new Vector2(1f, 0f);
            lblRt.offsetMin = new Vector2(border, 2f);
            lblRt.offsetMax = new Vector2(-border, labelBand);

            Text lbl = lblObj.AddComponent<Text>();
            lbl.font = font;
            lbl.fontSize = Mathf.Clamp(Mathf.RoundToInt(cellH * 0.085f), 8, 18);
            lbl.fontStyle = FontStyle.Bold;
            lbl.color = new Color(0.08f, 0.15f, 0.24f, 1f);
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.text = photos[i].owner;
        }
    }

    private void OpenCarousel()
    {
        if (fps == null) fps = FindAnyObjectByType<FirstPersonController>();
        isCarouselOpen = true;
        carouselCanvasObj.SetActive(true);
        ShowPhotoAt(currentIndex);
        if (fps != null) fps.SetMovementEnabled(false);
    }

    public void CloseCarousel()
    {
        if (!isCarouselOpen) return;
        isCarouselOpen = false;
        carouselCanvasObj.SetActive(false);
        if (fps != null) fps.SetMovementEnabled(true);
    }

    public void NextPhoto()
    {
        if (photos.Count == 0) return;
        currentIndex = (currentIndex + 1) % photos.Count;
        ShowPhotoAt(currentIndex);
    }

    public void PrevPhoto()
    {
        if (photos.Count == 0) return;
        currentIndex = (currentIndex - 1 + photos.Count) % photos.Count;
        ShowPhotoAt(currentIndex);
    }

    private void ShowPhotoAt(int idx)
    {
        if (photos.Count == 0)
        {
            carouselImage.texture = null;
            carouselOwnerText.text = "Belum ada foto";
            carouselCaptionText.text = "Tambahkan foto ke folder StreamingAssets/ShowYourLaptop atau hubungkan URL S3.";
            carouselCounterText.text = "0 dari 0";
            UpdateStatusLabel(sourceStatus);
            return;
        }

        idx = Mathf.Clamp(idx, 0, photos.Count - 1);
        LoadedPhoto p = photos[idx];

        carouselImage.texture = p.texture;
        if (p.texture != null && p.texture.height > 0)
            carouselAspect.aspectRatio = (float)p.texture.width / p.texture.height;

        carouselOwnerText.text = string.IsNullOrEmpty(p.laptop) ? p.owner : $"{p.owner} ({p.laptop})";
        carouselCaptionText.text = p.caption;
        carouselCounterText.text = $"Foto {idx + 1} dari {photos.Count}";
        UpdateStatusLabel(sourceStatus);
    }

    private void UpdateStatusLabel(string label)
    {
        if (carouselStatusText != null) carouselStatusText.text = label;
    }

    private void ClearLoadedTextures()
    {
        foreach (LoadedPhoto p in photos)
            if (p.ownsTexture && p.texture != null) Destroy(p.texture);
        photos.Clear();
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    private void BuildCarouselUI()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        carouselCanvasObj = new GameObject("ShowYourLaptopCarouselCanvas");
        carouselCanvasObj.transform.SetParent(transform, false);

        Canvas canvas = carouselCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;

        CanvasScaler scaler = carouselCanvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        carouselCanvasObj.AddComponent<GraphicRaycaster>();

        // Fullscreen dim backdrop
        RectTransform bg = CreateRect("Backdrop", carouselCanvasObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        bg.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.06f, 0.11f, 0.82f);

        // Main Carousel Frame with one subtle perimeter outline
        RectTransform frame = CreateRect("CarouselFrame", carouselCanvasObj.transform, new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.92f), Vector2.zero, Vector2.zero);
        frame.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.11f, 0.18f, 0.95f);
        Outline frameOutline = frame.gameObject.AddComponent<Outline>();
        frameOutline.effectColor = new Color(0.28f, 0.78f, 0.94f, 0.55f);
        frameOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Text header = CreateText("Header", frame, font, 28, FontStyle.Bold, Color.white,
            new Vector2(0f, 0.90f), new Vector2(0.58f, 0.98f), new Vector2(36f, 0f), Vector2.zero, TextAnchor.MiddleLeft);
        header.text = "Galeri Show Your Laptop";

        carouselStatusText = CreateText("Status", frame, font, 17, FontStyle.Normal, new Color(0.55f, 0.88f, 0.96f, 1f),
            new Vector2(0.58f, 0.90f), new Vector2(0.80f, 0.98f), Vector2.zero, Vector2.zero, TextAnchor.MiddleRight);

        CreateButton("RefreshBtn", frame, font, "Muat ulang", new Color(0.08f, 0.42f, 0.62f, 1f),
            new Vector2(0.82f, 0.91f), new Vector2(0.96f, 0.97f), RefreshGallery);

        // Photo viewport area
        RectTransform photoArea = CreateRect("PhotoViewport", frame, new Vector2(0.09f, 0.22f), new Vector2(0.91f, 0.88f), Vector2.zero, Vector2.zero);
        photoArea.gameObject.AddComponent<Image>().color = new Color(0.01f, 0.04f, 0.08f, 0.90f);

        RectTransform imgHolder = CreateRect("PhotoRaw", photoArea, Vector2.zero, Vector2.one, new Vector2(16f, 16f), new Vector2(-16f, -16f));
        carouselImage = imgHolder.gameObject.AddComponent<RawImage>();
        carouselAspect = imgHolder.gameObject.AddComponent<AspectRatioFitter>();
        carouselAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        carouselAspect.aspectRatio = 1.6f;

        // Prev / Next buttons
        CreateButton("PrevBtn", frame, font, "<", new Color(0.08f, 0.50f, 0.72f, 0.92f),
            new Vector2(0.02f, 0.48f), new Vector2(0.075f, 0.62f), PrevPhoto);
        CreateButton("NextBtn", frame, font, ">", new Color(0.08f, 0.50f, 0.72f, 0.92f),
            new Vector2(0.925f, 0.48f), new Vector2(0.98f, 0.62f), NextPhoto);

        // Caption & counter footer
        carouselOwnerText = CreateText("OwnerText", frame, font, 26, FontStyle.Bold, new Color(0.55f, 0.95f, 1f, 1f),
            new Vector2(0.04f, 0.13f), new Vector2(0.75f, 0.20f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);
        carouselCaptionText = CreateText("CaptionText", frame, font, 20, FontStyle.Normal, new Color(0.90f, 0.94f, 0.98f, 1f),
            new Vector2(0.04f, 0.04f), new Vector2(0.75f, 0.13f), Vector2.zero, Vector2.zero, TextAnchor.UpperLeft);

        carouselCounterText = CreateText("Counter", frame, font, 22, FontStyle.Bold, Color.white,
            new Vector2(0.76f, 0.13f), new Vector2(0.96f, 0.20f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);

        CreateButton("CloseBtn", frame, font, "Tutup (Esc)", new Color(0.10f, 0.55f, 0.75f, 1f),
            new Vector2(0.78f, 0.04f), new Vector2(0.96f, 0.11f), CloseCarousel);
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = oMin; rt.offsetMax = oMax;
        return rt;
    }

    private static Text CreateText(string name, Transform parent, Font font, int size, FontStyle style, Color col,
        Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, TextAnchor align)
    {
        RectTransform rt = CreateRect(name, parent, aMin, aMax, oMin, oMax);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font; t.fontSize = size; t.fontStyle = style; t.color = col;
        t.alignment = align; t.horizontalOverflow = HorizontalWrapMode.Wrap;
        return t;
    }

    private static void CreateButton(string name, Transform parent, Font font, string label, Color bgCol,
        Vector2 aMin, Vector2 aMax, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rt = CreateRect(name, parent, aMin, aMax, Vector2.zero, Vector2.zero);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = bgCol;
        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        Text t = CreateText("Label", rt, font, 20, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
        t.text = label;
    }
}
