using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LabInteractionSetupTool
{
    private readonly struct ComponentInfo
    {
        public readonly string key;
        public readonly string assetPath;
        public readonly string displayName;
        public readonly string category;
        public readonly string spec;
        public readonly string description;
        public readonly float laptopScale;
        public readonly Vector3 assembledPos;
        public readonly Vector3 explodedPos;

        public ComponentInfo(string key, string assetPath, string displayName, string category, string spec, string description,
            float laptopScale, Vector3 assembledPos, Vector3 explodedPos)
        {
            this.key = key;
            this.assetPath = assetPath;
            this.displayName = displayName;
            this.category = category;
            this.spec = spec;
            this.description = description;
            this.laptopScale = laptopScale;
            this.assembledPos = assembledPos;
            this.explodedPos = explodedPos;
        }
    }

    private static readonly ComponentInfo[] InternalParts =
    {
        new ComponentInfo(
            "CPU",
            "Assets/Models/AMD_CPU/source/9800x3dlowpoly.glb",
            "CPU (Processor)",
            "Pemrosesan utama",
            "Prosesor x86-64 dengan memori cache internal",
            "Bagian ini menjalankan instruksi dari sistem operasi dan setiap program yang sedang kamu buka. Mulai dari membuka browser sampai mengompilasi kode, semua perhitungan dasarnya diproses di sini.",
            0.16f,
            new Vector3(-0.12f, 0.035f, 0.06f),
            new Vector3(-0.49f, -0.27f, 0.17f)
        ),
        new ComponentInfo(
            "GPU",
            "Assets/Models/tu106-410-a1.glb",
            "GPU (NVIDIA TU106)",
            "Pengolah grafis",
            "Chip grafis khusus untuk pemrosesan paralel",
            "Kalau CPU mengurus instruksi umum secara berurutan, GPU membagi pekerjaan visual menjadi banyak proses paralel sekaligus. Hasilnya terasa saat kamu merender tampilan 3D, mengedit video, atau bermain game.",
            0.16f,
            new Vector3(0.12f, 0.035f, 0.06f),
            new Vector3(0.49f, -0.27f, 0.17f)
        ),
        new ComponentInfo(
            "Motherboard",
            "Assets/Models/lowpoly_ps2_motherboard_textured_model.glb",
            "Motherboard",
            "Papan sirkuit utama",
            "PCB berlapis untuk jalur data dan distribusi daya",
            "Hampir semua komponen laptop bertemu di papan ini. Jalur tembaga halusnya mengalirkan listrik dari baterai sekaligus menjadi jembatan komunikasi antara prosesor, memori, penyimpanan, dan port samping.",
            0.64f,
            new Vector3(0f, 0.030f, 0.04f),
            new Vector3(0f, -0.21f, 0.11f)
        ),
        new ComponentInfo(
            "CoolingFan",
            "Assets/Models/laptop_cooling_fan.glb",
            "Cooling Fan",
            "Pendingin aktif",
            "Kipas blower pipih dengan pengaturan kecepatan otomatis",
            "Kipas tipis ini menyedot udara dingin dari celah bawah laptop, lalu meniupkannya melewati sirip pendingin. Kecepatan putarnya naik otomatis ketika beban kerja CPU atau GPU meningkat.",
            0.22f,
            new Vector3(-0.26f, 0.035f, 0.14f),
            new Vector3(-0.65f, -0.27f, 0.42f)
        ),
        new ComponentInfo(
            "CopperHeatpipe",
            "Assets/Models/copper_heatpipe.glb",
            "Copper Heatpipe",
            "Penghantar panas",
            "Pipa tembaga dan sirip radiator pembuang panas",
            "Panas dari permukaan CPU dan GPU langsung diserap oleh pelat tembaga, lalu mengalir lewat pipa menuju deretan sirip di dekat kipas. Tanpa jalur ini, suhu prosesor akan cepat naik dan performanya langsung diturunkan sistem.",
            0.44f,
            new Vector3(0f, 0.042f, 0.10f),
            new Vector3(0f, -0.22f, 0.46f)
        ),
        new ComponentInfo(
            "Battery",
            "Assets/Models/mac_laptop_battery.glb",
            "Baterai Laptop",
            "Sumber daya",
            "Sel baterai lithium-ion dengan sirkuit pengaman daya",
            "Komponen ini yang membedakan laptop dari komputer meja karena menyimpan daya agar perangkat bisa dipakai di mana saja. Di dalamnya juga ada rangkaian pengatur arus supaya pengisian tetap stabil.",
            0.48f,
            new Vector3(0f, 0.028f, -0.14f),
            new Vector3(-0.79f, -0.24f, -0.50f)
        ),
        new ComponentInfo(
            "RAM",
            "Assets/Models/8_gb_ram_sodimm_ddr4.glb",
            "RAM DDR4 SO-DIMM",
            "Memori sementara",
            "Samsung 8 GB DDR4-3200, ukuran ringkas khusus laptop",
            "Program yang sedang berjalan menyimpan data aktifnya di RAM supaya CPU bisa mengambilnya jauh lebih cepat dibanding membaca dari SSD. Sifatnya sementara, jadi seluruh isinya langsung bersih begitu laptop dimatikan.",
            0.24f,
            new Vector3(0.18f, 0.035f, -0.02f),
            new Vector3(0.65f, -0.27f, -0.11f)
        ),
        new ComponentInfo(
            "SSD",
            "Assets/Models/samsung_980_pro_nvme_1tb.glb",
            "SSD NVMe M.2",
            "Penyimpanan data",
            "Samsung 980 PRO 1 TB, antarmuka PCIe NVMe",
            "Sistem operasi, aplikasi, dan seluruh dokumen tersimpan permanen di sini dalam bentuk memori flash. Karena tidak memakai piringan berputar seperti hard disk lama, proses menyalakan laptop dan membuka file terasa jauh lebih cepat.",
            0.24f,
            new Vector3(-0.18f, 0.035f, -0.04f),
            new Vector3(-0.65f, -0.27f, -0.11f)
        ),
        new ComponentInfo(
            "WiFiCard",
            "Assets/Models/Intel AX210 NGW WiFi 6 & BT NVMe.glb",
            "Kartu Wi-Fi 6E (Intel AX210)",
            "Jaringan nirkabel",
            "Modul M.2 2230 untuk Wi-Fi 6E dan Bluetooth",
            "Modul kecil ini menangani seluruh koneksi nirkabel laptop, baik ke router Wi-Fi maupun perangkat Bluetooth. Di sudutnya ada dua titik sambungan antena yang jalurnya ditarik naik ke sekeliling bingkai layar agar sinyal lebih stabil.",
            0.14f,
            new Vector3(0.24f, 0.035f, 0.14f),
            new Vector3(0.65f, -0.27f, 0.42f)
        ),
        new ComponentInfo(
            "Touchpad",
            "Assets/Models/laptop_touchpad.glb",
            "Modul Touchpad",
            "Perangkat input",
            "Permukaan kaca dengan papan sensor kapasitif dan kabel pita",
            "Di balik permukaannya yang rata, papan hijau kecil di bawahnya membaca perubahan muatan listrik dari sentuhan jari. Data posisi dan gestur lalu dikirim ke motherboard lewat kabel pita tipis.",
            0.26f,
            new Vector3(0f, 0.042f, -0.18f),
            new Vector3(-0.13f, -0.27f, -0.30f)
        ),
        new ComponentInfo(
            "Speaker",
            "Assets/Models/laptop_speaker.glb",
            "Speaker Stereo",
            "Output audio",
            "Sepasang ruang akustik kiri dan kanan dengan konektor 4-pin",
            "Sinyal suara dari motherboard diubah menjadi getaran udara oleh sepasang driver kecil di kiri dan kanan bodi. Kotak hitam di sekelilingnya berfungsi sebagai ruang resonansi supaya suara tidak terdengar cempreng meski ruang laptop sempit.",
            0.34f,
            new Vector3(0f, 0.025f, -0.22f),
            new Vector3(0.88f, -0.24f, -0.64f)
        ),
        new ComponentInfo(
            "IOBoard",
            "Assets/Models/laptop_io_board.glb",
            "Papan I/O dan LAN",
            "Konektivitas eksternal",
            "Port RJ-45 Ethernet, HDMI, USB Type-A, USB-C, dan jack audio",
            "Papan tambahan ini menampung colokan yang biasa kamu pakai di sisi laptop. Di sini terdapat port Ethernet RJ-45 untuk koneksi jaringan kabel yang stabil, port HDMI untuk layar tambahan, serta port USB dan audio.",
            0.24f,
            new Vector3(0.32f, 0.032f, -0.06f),
            new Vector3(0.65f, -0.27f, -0.35f)
        )
    };

    [MenuItem("Tools/Wire Lab Interactions")]
    public static void WireAllInteractions()
    {
        EnsureInspectManager();
        EnsureStartAndGraphicsMenu();
        WirePlayerInteractor();
        WireSideShowcases();
        LaptopExplodeController exploder = WireCentralLaptopExplodedView();
        WireControlConsole(exploder);

        if (exploder != null)
            EditorSceneManager.MarkSceneDirty(exploder.gameObject.scene);

        Debug.Log("Interaksi Lab selesai dipasang! Klik Play: atur kualitas & FPS di layar awal, dekati konsol atau tekan X untuk Exploded View, dan klik komponen untuk Focus Inspect.");
    }

    [MenuItem("Tools/Add Start & Quality Menu")]
    public static void AddStartAndQualityMenu()
    {
        StartAndGraphicsMenu menu = EnsureStartAndGraphicsMenu();
        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        Selection.activeGameObject = menu.gameObject;
        Debug.Log("Start Screen + Quality & FPS Selector berhasil dipasang! Klik Play untuk langsung mencoba, atau tekan Tab kapan saja saat di lab.");
    }

    private static void EnsureInspectManager()
    {
        InspectManager mgr = Object.FindAnyObjectByType<InspectManager>();
        if (mgr == null)
        {
            GameObject obj = new GameObject("InspectManager");
            obj.AddComponent<InspectManager>();
        }
    }

    private static StartAndGraphicsMenu EnsureStartAndGraphicsMenu()
    {
        StartAndGraphicsMenu menu = Object.FindAnyObjectByType<StartAndGraphicsMenu>();
        if (menu == null)
        {
            GameObject obj = new GameObject("StartAndGraphicsMenu");
            menu = obj.AddComponent<StartAndGraphicsMenu>();
        }
        return menu;
    }

    private static void WirePlayerInteractor()
    {
        FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
        if (fps == null) return;

        PlayerInteractor interactor = fps.GetComponent<PlayerInteractor>();
        if (interactor == null) interactor = fps.gameObject.AddComponent<PlayerInteractor>();

        Camera cam = fps.GetComponentInChildren<Camera>();
        if (cam != null)
        {
            SerializedObject so = new SerializedObject(interactor);
            so.FindProperty("playerCamera").objectReferenceValue = cam;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void WireSideShowcases()
    {
        GameObject showcasesRoot = GameObject.Find("LabRoom/ComponentShowcases");
        if (showcasesRoot == null) return;

        int idx = 0;
        foreach (ComponentInfo info in InternalParts)
        {
            Transform showcase = FindShowcaseByKey(showcasesRoot.transform, info.key);
            if (showcase == null) continue;

            Transform anchor = showcase.Find("ComponentAnchor");
            if (anchor == null || anchor.childCount == 0) continue;

            // Wrap existing placed model in a clean unit-scale Interactable wrapper if not wrapped yet
            Transform existingChild = anchor.GetChild(0);
            GameObject wrapper = WrapForInteraction(existingChild, "Inspect_" + info.key, anchor);
            InspectableComponent ic = GetOrAdd<InspectableComponent>(wrapper);
            ic.Configure(info.displayName, info.category, info.spec, info.description, needsExplode: false);
            FitPaddedBoxCollider(wrapper, 0.22f, 0.16f);

            // Smooth floating bob & gentle 360 display rotation with staggered phase
            FloatingShowcaseFX floatFx = GetOrAdd<FloatingShowcaseFX>(wrapper);
            floatFx.SetPhaseOffset(idx * 0.65f);
            idx++;
        }
    }

    private static LaptopExplodeController WireCentralLaptopExplodedView()
    {
        GameObject anchorObj = GameObject.Find("LabRoom/Podium/LaptopAnchor");
        if (anchorObj == null) return null;

        Transform anchor = anchorObj.transform;
        LaptopExplodeController exploder = GetOrAdd<LaptopExplodeController>(anchorObj);

        // Clear any previously generated internal exploded clones (keep outer shell wrappers intact)
        for (int i = anchor.childCount - 1; i >= 0; i--)
        {
            Transform child = anchor.GetChild(i);
            if (child.name.StartsWith("ExplodeInternal_"))
                Object.DestroyImmediate(child.gameObject);
        }

        List<LaptopExplodeController.ExplodePart> explodeParts = new List<LaptopExplodeController.ExplodePart>();

        // Park the display behind the hardware so it leaves the top view clear.
        Transform disp = anchor.Find("Laptop_Display") ?? anchor.Find("Explode_Display");
        if (disp != null)
        {
            GameObject wrap = WrapForInteraction(disp, "Explode_Display", anchor);
            InspectableComponent ic = GetOrAdd<InspectableComponent>(wrap);
            ic.Configure(
                "Layar dan Bingkai Atas",
                "Output visual",
                "Panel layar laptop dengan kamera webcam terintegrasi",
                "Bagian atas laptop ini menampung panel tampilan utama beserta kamera webcam di sisi atasnya. Di balik bingkainya biasanya juga tersembunyi kabel layar dan antena Wi-Fi yang melintas lewat engsel.",
                needsExplode: false
            );
            FitPaddedBoxCollider(wrap, 0.14f, 0.08f);
            Vector3 assembled = wrap.transform.localPosition;
            explodeParts.Add(new LaptopExplodeController.ExplodePart
            {
                partTransform = wrap.transform,
                inspectable = ic,
                assembledLocalPos = assembled,
                explodedLocalPos = new Vector3(0f, -0.14f, 0.67f),
                hideWhenAssembled = false
            });
        }

        // 2) Outer Shell: Keyboard & Top Deck
        Transform deck = anchor.Find("Laptop_KeyboardDeck") ?? anchor.Find("Explode_KeyboardDeck");
        if (deck != null)
        {
            GameObject wrap = WrapForInteraction(deck, "Explode_KeyboardDeck", anchor);
            InspectableComponent ic = GetOrAdd<InspectableComponent>(wrap);
            ic.Configure(
                "Bodi Atas dan Keyboard",
                "Rangka dan input utama",
                "Casing aluminium bagian atas dengan deretan tombol keyboard",
                "Selain menjadi tempat mengetik sehari-hari, rangka bagian atas ini menjaga kekakuan bodi laptop dan melindungi papan sirkuit di bawahnya dari debu maupun tekanan tangan saat dipakai.",
                needsExplode: false
            );
            FitPaddedBoxCollider(wrap, 0.14f, 0.08f);
            Vector3 assembled = wrap.transform.localPosition;
            explodeParts.Add(new LaptopExplodeController.ExplodePart
            {
                partTransform = wrap.transform,
                inspectable = ic,
                assembledLocalPos = assembled,
                explodedLocalPos = new Vector3(0f, -0.30f, -0.78f),
                hideWhenAssembled = false
            });
        }

        // The bottom cover stays below the hardware.
        Transform bot = anchor.Find("Laptop_BottomCover") ?? anchor.Find("Explode_BottomCover");
        if (bot != null)
        {
            GameObject wrap = WrapForInteraction(bot, "Explode_BottomCover", anchor);
            InspectableComponent ic = GetOrAdd<InspectableComponent>(wrap);
            ic.Configure(
                "Penutup Bawah",
                "Pelindung bodi",
                "Casing bawah aluminium dengan celah ventilasi udara",
                "Pelat bawah ini menutup seluruh bagian dalam laptop agar komponen sensitif tidak terekspos. Deretan celah di sisi belakangnya menjadi jalur masuk udara segar untuk kipas pendingin.",
                needsExplode: true
            );
            FitPaddedBoxCollider(wrap, 0.14f, 0.08f);
            Vector3 assembled = wrap.transform.localPosition;
            explodeParts.Add(new LaptopExplodeController.ExplodePart
            {
                partTransform = wrap.transform,
                inspectable = ic,
                assembledLocalPos = assembled,
                explodedLocalPos = new Vector3(0f, -0.48f, 0f),
                hideWhenAssembled = false
            });
        }

        GameObject showcasesRoot = GameObject.Find("LabRoom/ComponentShowcases");
        foreach (ComponentInfo info in InternalParts)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(info.assetPath);
            if (prefab == null) continue;

            GameObject wrap = new GameObject("ExplodeInternal_" + info.key);
            wrap.transform.SetParent(anchor, false);
            wrap.transform.localPosition = info.assembledPos;
            wrap.transform.localRotation = Quaternion.identity;
            wrap.transform.localScale = Vector3.one;

            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, wrap.transform) as GameObject;
            if (inst == null) inst = Object.Instantiate(prefab, wrap.transform);
            inst.name = Path.GetFileNameWithoutExtension(info.assetPath);
            inst.transform.localPosition = Vector3.zero;
            // The imported battery is tilted. Turn its broad face up for the view from the steps.
            inst.transform.localRotation = info.key == "Battery"
                ? Quaternion.FromToRotation(new Vector3(-0.503234148f, 0.8319368f, -0.233744651f), Vector3.up)
                : Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            NormalizeAndCenterInParent(inst, wrap.transform, info.laptopScale);

            InspectableComponent ic = wrap.AddComponent<InspectableComponent>();
            Transform showcase = showcasesRoot != null ? FindShowcaseByKey(showcasesRoot.transform, info.key) : null;
            ic.Configure(info.displayName, info.category, info.spec, info.description, needsExplode: true, showcase: showcase);
            bool isSpeaker = info.key == "Speaker";
            FitPaddedBoxCollider(wrap, isSpeaker ? 0.24f : 0.16f, isSpeaker ? 0.14f : 0.10f);

            explodeParts.Add(new LaptopExplodeController.ExplodePart
            {
                partTransform = wrap.transform,
                inspectable = ic,
                assembledLocalPos = info.assembledPos,
                explodedLocalPos = info.explodedPos,
                hideWhenAssembled = true
            });
        }

        exploder.SetParts(explodeParts);
        EditorUtility.SetDirty(exploder);
        return exploder;
    }

    private static void WireControlConsole(LaptopExplodeController exploder)
    {
        GameObject console = GameObject.Find("LabRoom/ControlConsole");
        if (console == null) return;

        LaptopConsoleTrigger trigger = GetOrAdd<LaptopConsoleTrigger>(console);
        trigger.SetController(exploder);
        EditorUtility.SetDirty(trigger);
    }

    private static Transform FindShowcaseByKey(Transform root, string key)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            Transform c = root.GetChild(i);
            if (c.name.EndsWith("_" + key)) return c;
        }
        return null;
    }

    // Wraps a target transform around its visual mesh center so off-center CAD pivots spin in place
    private static GameObject WrapForInteraction(Transform target, string wrapperName, Transform parent)
    {
        if (target.name == wrapperName) return target.gameObject;

        Vector3 pivotPos = TryGetBounds(target.gameObject, out Bounds wb) ? wb.center : target.position;

        GameObject wrapper = new GameObject(wrapperName);
        wrapper.transform.SetParent(parent, false);
        wrapper.transform.position = pivotPos;
        wrapper.transform.rotation = parent.rotation;
        wrapper.transform.localScale = Vector3.one;

        target.SetParent(wrapper.transform, true);
        return wrapper;
    }

    private static void NormalizeAndCenterInParent(GameObject inst, Transform parent, float targetSize)
    {
        if (!TryGetBounds(inst, out Bounds b)) return;

        Vector3 localSize = Quaternion.Inverse(parent.rotation) * b.size;
        float sx = Mathf.Abs(localSize.x), sy = Mathf.Abs(localSize.y), sz = Mathf.Abs(localSize.z);
        if (sx < sy * 0.45f && sx < sz * 0.45f)
            inst.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
        else if (sz < sy * 0.45f && sz < sx * 0.45f)
            inst.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        TryGetBounds(inst, out b);
        float maxDim = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (maxDim > 1e-5f)
            inst.transform.localScale = Vector3.one * (targetSize / maxDim);

        TryGetBounds(inst, out b);
        inst.transform.position += parent.position - b.center;
    }

    // Fits a generously padded BoxCollider in wrapper local space so thin cards are easy to click
    private static void FitPaddedBoxCollider(GameObject wrapper, float minHorizSize, float minVertSize)
    {
        foreach (Collider old in wrapper.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(old);

        if (!TryGetBounds(wrapper, out Bounds wb)) return;

        Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
        Vector3 e = wb.extents;
        Vector3 c = wb.center;

        for (int ix = -1; ix <= 1; ix += 2)
        for (int iy = -1; iy <= 1; iy += 2)
        for (int iz = -1; iz <= 1; iz += 2)
        {
            Vector3 worldCorner = c + new Vector3(e.x * ix, e.y * iy, e.z * iz);
            Vector3 localCorner = wrapper.transform.InverseTransformPoint(worldCorner);
            min = Vector3.Min(min, localCorner);
            max = Vector3.Max(max, localCorner);
        }

        Vector3 size = max - min;
        size.x = Mathf.Max(size.x + 0.04f, minHorizSize);
        size.y = Mathf.Max(size.y + 0.04f, minVertSize);
        size.z = Mathf.Max(size.z + 0.04f, minHorizSize);

        BoxCollider box = wrapper.AddComponent<BoxCollider>();
        box.center = (min + max) * 0.5f;
        box.size = size;
    }

    private static bool TryGetBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) { bounds = default; return false; }
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    private static T GetOrAdd<T>(GameObject obj) where T : Component
    {
        T comp = obj.GetComponent<T>();
        return comp != null ? comp : obj.AddComponent<T>();
    }
}
