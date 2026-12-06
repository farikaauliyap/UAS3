using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class InternalLaptopAssemblyTool
{
    private const string PrefabFolder = "Assets/Prefabs";
    private const string PrefabPath = PrefabFolder + "/LaptopInternalAssembly.prefab";
    private const string ShowcaseObjName = "InternalLaptop_Showcase";

    [MenuItem("Tools/Build Internal Laptop Assembly")]
    public static void BuildInternalLaptopAssembly()
    {
        EnsureFolder(PrefabFolder);

        GameObject assemblyPrefab = BuildAndSaveAssemblyPrefab();
        if (assemblyPrefab == null)
        {
            Debug.LogError("InternalLaptopAssemblyTool: gagal membuat prefab LaptopInternalAssembly.");
            return;
        }

        GameObject showcase = PlaceOpenChassisShowcase(assemblyPrefab);

        // Make sure InspectManager exists in case the user runs this tool standalone
        if (Object.FindAnyObjectByType<InspectManager>() == null)
        {
            GameObject mgr = new GameObject("InspectManager");
            mgr.AddComponent<InspectManager>();
        }

        EditorSceneManager.MarkSceneDirty(showcase.scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = showcase;

        Debug.Log("Internal Laptop Assembly selesai dibuat di " + PrefabPath + " dan dipasang di lab (sebelah kanan Control Console). Tekan Ctrl+S untuk save scene.");
    }

    private static GameObject BuildAndSaveAssemblyPrefab()
    {
        GameObject root = new GameObject("LaptopInternalAssembly");
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        // 1) Base Aluminum Chassis Tray (HP EliteBook 0.938m x 0.608m, inner floor at Y ~ 0.003m)
        GameObject bottomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/laptop_bottom_cover.glb");
        if (bottomPrefab != null)
        {
            GameObject chassis = InstantiateClean(bottomPrefab, root.transform, "Chassis_BottomCover");
            chassis.transform.localPosition = Vector3.zero;
            chassis.transform.localRotation = Quaternion.identity;
            chassis.transform.localScale = Vector3.one;
        }

        const float trayFloorY = 0.004f;
        const float mbHeight = 0.017f;
        const float mbTopY = trayFloorY + mbHeight;

        // 2) Upper Rear Bay: Mainboard + CPU + GPU + Copper Heatpipe + Dual Cooling Fans + RAM + SSD + Wi-Fi + Side I/O
        PlacePartInSlot(root.transform, "Slot_Motherboard",
            "Assets/Models/lowpoly_ps2_motherboard_textured_model.glb",
            new Vector3(0f, trayFloorY, 0.122f), new Vector3(0.480f, mbHeight, 0.295f),
            yawDeg: 0f, alignLongAlongX: true);

        PlacePartInSlot(root.transform, "Slot_CPU",
            "Assets/Models/AMD_CPU/source/9800x3dlowpoly.glb",
            new Vector3(-0.105f, mbTopY, 0.136f), new Vector3(0.095f, 0.008f, 0.095f),
            yawDeg: 0f, alignLongAlongX: true);

        PlacePartInSlot(root.transform, "Slot_GPU",
            "Assets/Models/tu106-410-a1.glb",
            new Vector3(0.094f, mbTopY, 0.109f), new Vector3(0.098f, 0.007f, 0.095f),
            yawDeg: 0f, alignLongAlongX: true);

        // Copper Heatpipe coldplates align directly over CPU (-0.105, 0.136) and GPU (+0.094, 0.109)
        PlacePartInSlot(root.transform, "Slot_CopperHeatpipe",
            "Assets/Models/copper_heatpipe.glb",
            new Vector3(0f, mbTopY + 0.006f, 0.120f), new Vector3(0.600f, 0.026f, 0.205f),
            yawDeg: 0f, alignLongAlongX: true);

        // Twin rear blower fans nestled beside left and right heatpipe radiator fin stacks
        PlacePartInSlot(root.transform, "Slot_CoolingFan_L",
            "Assets/Models/laptop_cooling_fan.glb",
            new Vector3(-0.352f, trayFloorY, 0.210f), new Vector3(0.180f, 0.028f, 0.130f),
            yawDeg: 0f, alignLongAlongX: true);

        PlacePartInSlot(root.transform, "Slot_CoolingFan_R",
            "Assets/Models/laptop_cooling_fan.glb",
            new Vector3(0.352f, trayFloorY, 0.210f), new Vector3(0.180f, 0.028f, 0.130f),
            yawDeg: 180f, alignLongAlongX: true);

        // Storage & Dual-Channel SO-DIMM RAM mounted along front strip of Motherboard
        PlacePartInSlot(root.transform, "Slot_SSD_NVMe",
            "Assets/Models/samsung_980_pro_nvme_1tb.glb",
            new Vector3(-0.118f, mbTopY, 0.015f), new Vector3(0.195f, 0.005f, 0.056f),
            yawDeg: 0f, alignLongAlongX: true);

        PlacePartInSlot(root.transform, "Slot_RAM_1",
            "Assets/Models/8_gb_ram_sodimm_ddr4.glb",
            new Vector3(0.118f, mbTopY, 0.022f), new Vector3(0.175f, 0.005f, 0.064f),
            yawDeg: 0f, alignLongAlongX: true);

        PlacePartInSlot(root.transform, "Slot_RAM_2",
            "Assets/Models/8_gb_ram_sodimm_ddr4.glb",
            new Vector3(0.118f, mbTopY + 0.007f, -0.004f), new Vector3(0.175f, 0.005f, 0.064f),
            yawDeg: 0f, alignLongAlongX: true);

        // Wireless M.2 module on left-mid flank + Side I/O daughterboard with ports flush to right edge (+X)
        PlacePartInSlot(root.transform, "Slot_WiFi6E",
            "Assets/Models/Intel AX210 NGW WiFi 6 & BT NVMe.glb",
            new Vector3(-0.352f, trayFloorY, 0.055f), new Vector3(0.125f, 0.010f, 0.095f),
            yawDeg: 0f, alignLongAlongX: true);

        PlacePartInSlot(root.transform, "Slot_IOBoard",
            "Assets/Models/laptop_io_board.glb",
            new Vector3(0.382f, trayFloorY, 0.025f), new Vector3(0.128f, 0.026f, 0.215f),
            yawDeg: -90f, alignLongAlongX: true);

        // 3) Lower Front Palmrest Bay: Battery Pack + Center Touchpad + Left/Right Stereo Speakers
        PlacePartInSlot(root.transform, "Slot_Battery",
            "Assets/Models/mac_laptop_battery.glb",
            new Vector3(0f, trayFloorY, -0.102f), new Vector3(0.520f, 0.020f, 0.122f),
            yawDeg: 0f, alignLongAlongX: true);

        PlacePartInSlot(root.transform, "Slot_Touchpad",
            "Assets/Models/laptop_touchpad.glb",
            new Vector3(0f, trayFloorY, -0.220f), new Vector3(0.195f, 0.010f, 0.128f),
            yawDeg: 0f, alignLongAlongX: true);

        // Speaker pods flank the touchpad on left & right while its 4-pin JST harness reaches back to mainboard
        PlacePartInSlot(root.transform, "Slot_Speaker",
            "Assets/Models/laptop_speaker.glb",
            new Vector3(0f, trayFloorY, -0.160f), new Vector3(0.800f, 0.024f, 0.245f),
            yawDeg: 0f, alignLongAlongX: true);

        // 4) Lightweight internal cabling (ribbon bridges, battery harness, Wi-Fi antenna leads)
        AddInternalCabling(root.transform, trayFloorY, mbTopY);

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return savedPrefab;
    }

    private static void AddInternalCabling(Transform parent, float floorY, float mbTopY)
    {
        Transform cables = new GameObject("InternalCabling").transform;
        cables.SetParent(parent, false);

        Material matRibbon = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab/Mat_BenchWhite.mat");
        Material matDarkWire = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab/Mat_DisplayPad.mat");
        Material matAccentTab = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab/Mat_TechBlueGlow.mat");

        // Battery power cable harness bridging battery (-0.041) into front edge of motherboard (-0.026)
        CreateStrip("Cable_BatteryPower", cables, new Vector3(-0.02f, floorY + 0.008f, -0.034f), new Vector3(0.032f, 0.004f, 0.036f), matDarkWire);
        CreateStrip("Connector_BatteryJST", cables, new Vector3(-0.02f, floorY + 0.011f, -0.022f), new Vector3(0.038f, 0.007f, 0.014f), matRibbon);

        // Flat FFC ribbon bridging Right I/O board (+0.32) to Motherboard (+0.23)
        CreateStrip("Ribbon_IOToMainboard", cables, new Vector3(0.280f, floorY + 0.009f, 0.025f), new Vector3(0.115f, 0.0018f, 0.032f), matRibbon);
        CreateStrip("Ribbon_IOTab", cables, new Vector3(0.232f, floorY + 0.010f, 0.025f), new Vector3(0.014f, 0.0022f, 0.032f), matAccentTab);

        // Wi-Fi 6E twin coaxial antenna wires routing neatly toward rear hinge edge (+Z)
        CreateStrip("Antenna_MainBlack", cables, new Vector3(-0.422f, floorY + 0.007f, 0.165f), new Vector3(0.003f, 0.003f, 0.220f), matDarkWire);
        CreateStrip("Antenna_AuxWhite", cables, new Vector3(-0.414f, floorY + 0.007f, 0.165f), new Vector3(0.003f, 0.003f, 0.220f), matRibbon);
        CreateStrip("Ribbon_WiFiBridge", cables, new Vector3(-0.270f, floorY + 0.008f, 0.055f), new Vector3(0.068f, 0.002f, 0.030f), matDarkWire);

        // Touchpad FFC ribbon bridge passing smoothly into mainboard front connector
        CreateStrip("Ribbon_TouchpadBridge", cables, new Vector3(0.028f, mbTopY - 0.009f, -0.088f), new Vector3(0.024f, 0.0016f, 0.135f), matRibbon);
    }

    private static GameObject PlaceOpenChassisShowcase(GameObject assemblyPrefab)
    {
        GameObject existing = GameObject.Find(ShowcaseObjName);
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        Material whiteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab/Mat_BenchWhite.mat");
        Material metalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab/Mat_Aluminum.mat");
        Material padMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab/Mat_DisplayPad.mat");
        Material glowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab/Mat_TechBlueGlow.mat");

        GameObject root = new GameObject(ShowcaseObjName);
        Undo.RegisterCreatedObjectUndo(root, "Create Internal Laptop Showcase");
        // Placed on right side of Control Console with generous walkway clearance on all sides
        root.transform.position = new Vector3(2.25f, 0f, -2.65f);
        root.transform.rotation = Quaternion.Euler(0f, -22f, 0f);

        // Sleek waist-height cleanroom inspection table matching ControlConsole language
        CreatePart(PrimitiveType.Cube, "Bench_Base", root.transform, new Vector3(0f, 0.04f, 0f), new Vector3(1.12f, 0.08f, 0.78f), metalMat, true);
        CreatePart(PrimitiveType.Cube, "Bench_BaseGlow", root.transform, new Vector3(0f, 0.085f, 0f), new Vector3(1.06f, 0.012f, 0.72f), glowMat, false);
        CreatePart(PrimitiveType.Cube, "Bench_Column", root.transform, new Vector3(0f, 0.47f, 0f), new Vector3(0.34f, 0.78f, 0.28f), whiteMat, true);

        // Angled display cradle tilted 28 deg toward viewer so entire open chassis is readable while standing
        GameObject cradle = new GameObject("Bench_Cradle");
        cradle.transform.SetParent(root.transform, false);
        cradle.transform.localPosition = new Vector3(0f, 0.96f, 0f);
        cradle.transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);

        CreatePart(PrimitiveType.Cube, "Cradle_Frame", cradle.transform, new Vector3(0f, -0.028f, 0f), new Vector3(1.16f, 0.045f, 0.86f), metalMat, true);
        CreatePart(PrimitiveType.Cube, "Cradle_Pad", cradle.transform, new Vector3(0f, -0.002f, 0f), new Vector3(1.06f, 0.012f, 0.78f), padMat, false);
        CreatePart(PrimitiveType.Cube, "Cradle_AccentFront", cradle.transform, new Vector3(0f, 0.004f, -0.405f), new Vector3(1.06f, 0.010f, 0.018f), glowMat, false);

        // Inspectable wrapper holding ONLY the assembled open laptop (bench stays stationary during 360 Inspect)
        GameObject inspectWrapper = new GameObject("Inspect_InternalLaptop");
        inspectWrapper.transform.SetParent(cradle.transform, false);
        inspectWrapper.transform.localPosition = new Vector3(0f, 0.025f, 0.045f);
        inspectWrapper.transform.localRotation = Quaternion.identity;
        inspectWrapper.transform.localScale = Vector3.one;

        GameObject inst = PrefabUtility.InstantiatePrefab(assemblyPrefab, inspectWrapper.transform) as GameObject;
        if (inst == null) inst = Object.Instantiate(assemblyPrefab, inspectWrapper.transform);
        inst.name = "LaptopInternalAssembly";
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;

        BoxCollider box = inspectWrapper.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.02f, 0f);
        box.size = new Vector3(0.98f, 0.14f, 0.66f);

        InspectableComponent ic = inspectWrapper.AddComponent<InspectableComponent>();
        ic.Configure(
            "Susunan Internal Laptop (Terbuka)",
            "Arsitektur bodi bawah keyboard",
            "Mainboard, CPU, GPU, heatpipe, dual fan, RAM, SSD, Wi-Fi 6E, I/O, baterai, touchpad, speaker",
            "Tampilan ini menunjukkan bagaimana seluruh komponen laptop tersusun rapat di balik papan keyboard. Bagian belakang diisi mainboard, CPU, GPU, pipa tembaga, dan kipas dekat lubang ventilasi, sedangkan setengah bagian depan dipakai baterai, touchpad, dan sepasang speaker stereo.",
            needsExplode: false
        );

        // Clean compact front label plaque on the cradle edge
        AddBenchLabel(cradle.transform, "Susunan Internal Laptop", "Dekati dan klik untuk inspeksi 360 derajat");

        return root;
    }

    private static void AddBenchLabel(Transform parent, string title, string subtitle)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject plaque = new GameObject("Bench_LabelCanvas");
        plaque.transform.SetParent(parent, false);
        plaque.transform.localPosition = new Vector3(0f, 0.015f, -0.335f);
        plaque.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        plaque.transform.localScale = Vector3.one * 0.0016f;

        Canvas canvas = plaque.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rt = plaque.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(620f, 70f);

        CreateWorldText("Title", plaque.transform, font, 28, FontStyle.Bold, Color.white,
            new Vector2(0f, 0.42f), new Vector2(1f, 1f), title);
        CreateWorldText("Subtitle", plaque.transform, font, 17, FontStyle.Normal, new Color(0.45f, 0.90f, 1f, 1f),
            new Vector2(0f, 0f), new Vector2(1f, 0.44f), subtitle);
    }

    private static void CreateWorldText(string name, Transform parent, Font font, int size, FontStyle style, Color col,
        Vector2 aMin, Vector2 aMax, string text)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        UnityEngine.UI.Text t = obj.AddComponent<UnityEngine.UI.Text>();
        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = col;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = text;
    }

    private static void PlacePartInSlot(Transform parent, string slotName, string assetPath,
        Vector3 slotBaseCenter, Vector3 maxBoxSize, float yawDeg, bool alignLongAlongX)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning("InternalLaptopAssemblyTool: model tidak ditemukan di " + assetPath);
            return;
        }

        GameObject slot = new GameObject(slotName);
        slot.transform.SetParent(parent, false);
        slot.transform.localPosition = Vector3.zero;
        slot.transform.localRotation = Quaternion.identity;
        slot.transform.localScale = Vector3.one;

        GameObject inst = InstantiateClean(prefab, slot.transform, Path.GetFileNameWithoutExtension(assetPath));
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;

        if (!TryGetBounds(inst, out Bounds b)) return;

        // Lay flat right-side-up using verified glTF orientation mapping
        if (b.size.x < b.size.y * 0.45f && b.size.x < b.size.z * 0.45f)
            inst.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
        else if (b.size.z < b.size.y * 0.45f && b.size.z < b.size.x * 0.45f)
            inst.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        TryGetBounds(inst, out b);
        if (alignLongAlongX && b.size.z > b.size.x * 1.12f)
            inst.transform.Rotate(Vector3.up, 90f, Space.World);

        if (Mathf.Abs(yawDeg) > 0.01f)
            inst.transform.Rotate(Vector3.up, yawDeg, Space.World);

        // Fit cleanly inside target (X, Z) bay without overflowing chassis walls
        TryGetBounds(inst, out b);
        float scaleX = b.size.x > 1e-5f ? maxBoxSize.x / b.size.x : 1f;
        float scaleZ = b.size.z > 1e-5f ? maxBoxSize.z / b.size.z : 1f;
        float uniformScale = Mathf.Min(scaleX, scaleZ);
        inst.transform.localScale *= uniformScale;

        // Clamp vertical profile strictly along world Y if an imported mesh is taller than laptop bay
        TryGetBounds(slot, out b);
        if (b.size.y > maxBoxSize.y && b.size.y > 1e-5f)
            slot.transform.localScale = new Vector3(1f, maxBoxSize.y / b.size.y, 1f);

        // Seat bottom face flush on slotBaseCenter.y and center horizontally at (x, z)
        TryGetBounds(slot, out b);
        slot.transform.position += new Vector3(
            slotBaseCenter.x - b.center.x,
            slotBaseCenter.y - b.min.y,
            slotBaseCenter.z - b.center.z
        );
    }

    private static GameObject InstantiateClean(GameObject prefab, Transform parent, string name)
    {
        GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        if (inst == null) inst = Object.Instantiate(prefab, parent);
        inst.name = name;
        foreach (Collider col in inst.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(col);
        return inst;
    }

    private static void CreateStrip(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = localScale;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private static void CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = localScale;
        if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(obj.GetComponent<Collider>());
    }

    private static bool TryGetBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) { bounds = default; return false; }
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    private static void EnsureFolder(string assetPath)
    {
        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
