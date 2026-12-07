using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class LabRoomBuilder
{
    private const string ScenePath = "Assets/Scenes/LabRoom.unity";
    private const string MatFolder = "Assets/Materials/Lab";
    private const string TexFolder = "Assets/Textures/Lab";
    private const string FloorTexPath = TexFolder + "/LabFloorGrid.png";

    private const float RoomW = 20f;
    private const float RoomD = 15f;
    private const float RoomH = 5.0f;

    [MenuItem("Tools/Build Lab Room")]
    public static void BuildLabRoom()
    {
        EnsureFolder("Assets/Scenes");
        EnsureFolder(MatFolder);
        EnsureFolder(TexFolder);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Texture2D floorTileTex = CreateCleanroomTileTexture();

        // Techy White Cleanroom palette (albedo <= 0.90 so shadows & depth stay crisp)
        Material matFloor = CreateLitMaterial("Mat_LabFloor", new Color(0.84f, 0.87f, 0.91f), 0.08f, 0.52f, floorTileTex, new Vector2(RoomW, RoomD));
        Material matWall = CreateLitMaterial("Mat_LabWall", new Color(0.89f, 0.91f, 0.94f), 0.04f, 0.28f);
        Material matWallPanel = CreateLitMaterial("Mat_LabWallPanel", new Color(0.82f, 0.85f, 0.89f), 0.12f, 0.38f);
        Material matCeiling = CreateLitMaterial("Mat_LabCeiling", new Color(0.86f, 0.89f, 0.92f), 0.04f, 0.22f);
        Material matBenchWhite = CreateLitMaterial("Mat_BenchWhite", new Color(0.90f, 0.92f, 0.95f), 0.08f, 0.45f);
        Material matAluminum = CreateLitMaterial("Mat_Aluminum", new Color(0.64f, 0.69f, 0.75f), 0.65f, 0.68f);
        Material matDisplayPad = CreateLitMaterial("Mat_DisplayPad", new Color(0.14f, 0.17f, 0.22f), 0.25f, 0.62f);
        Material matBoardSurface = CreateLitMaterial("Mat_BoardSurface", new Color(0.93f, 0.95f, 0.98f), 0.02f, 0.20f);
        Material matGlassTint = CreateLitMaterial("Mat_GlassTint", new Color(0.58f, 0.72f, 0.82f), 0.15f, 0.90f);
        Material matTechBlueGlow = CreateEmissiveMaterial("Mat_TechBlueGlow", new Color(0.08f, 0.72f, 0.98f), 1.45f);
        Material matCeilingLight = CreateEmissiveMaterial("Mat_CeilingLight", new Color(0.95f, 0.98f, 1.0f), 1.35f);

        GameObject root = new GameObject("LabRoom");

        BuildStructure(root.transform, matFloor, matWall, matWallPanel, matCeiling, matAluminum, matTechBlueGlow);
        BuildCeilingLightingStrips(root.transform, matAluminum, matCeilingLight);
        Transform laptopAnchor = BuildCentralPodium(root.transform, matBenchWhite, matAluminum, matDisplayPad, matTechBlueGlow);
        BuildControlConsole(root.transform, matBenchWhite, matAluminum, matDisplayPad, matTechBlueGlow);
        BuildComponentShowcases33Mid33(root.transform, matBenchWhite, matAluminum, matDisplayPad, matTechBlueGlow, matCeilingLight);
        BuildDisplayBoards(root.transform, matAluminum, matBoardSurface, matDisplayPad, matTechBlueGlow);
        BuildEntranceDoor(root.transform, matAluminum, matGlassTint, matTechBlueGlow);
        BuildLightingAndPostFX(root.transform);
        BuildCameraAndSpawn();

        PopulateCenterLaptop(laptopAnchor);

        // Automatically attach FPS Player, Adam Osborne Hologram, Interactions, and Open Internal Laptop Showcase
        PlayerSetupTool.SetupPlayerInCurrentScene();
        HologramSetupTool.AddHologramToScene();
        LabInteractionSetupTool.WireAllInteractions();
        InternalLaptopAssemblyTool.BuildInternalLaptopAssembly();

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Assert(saved && File.Exists(ScenePath), "LabRoomBuilder: gagal menyimpan LabRoom.unity");
        Debug.Assert(GameObject.Find("LabRoom/Podium/LaptopAnchor") != null, "LabRoomBuilder: LaptopAnchor tidak ditemukan");
        Debug.Assert(GameObject.Find("LabRoom/ComponentShowcases") != null, "LabRoomBuilder: ComponentShowcases tidak ditemukan");
        Debug.Log("Techy White Cleanroom Lab (20m x 15m, layout 3-3-MID-3-3) selesai dibuat di: " + ScenePath);
    }

    private static void BuildStructure(Transform parent, Material floorMat, Material wallMat, Material panelMat, Material ceilingMat, Material metalMat, Material glowMat)
    {
        Transform group = CreateGroup("Structure", parent);
        float halfW = RoomW * 0.5f;
        float halfD = RoomD * 0.5f;

        CreateBox("Floor", group, new Vector3(0f, -0.1f, 0f), new Vector3(RoomW, 0.2f, RoomD), floorMat);
        CreateBox("Ceiling", group, new Vector3(0f, RoomH + 0.1f, 0f), new Vector3(RoomW + 0.4f, 0.2f, RoomD + 0.4f), ceilingMat);

        CreateBox("Wall_North", group, new Vector3(0f, RoomH * 0.5f, halfD + 0.1f), new Vector3(RoomW + 0.4f, RoomH, 0.2f), wallMat);
        CreateBox("Wall_South", group, new Vector3(0f, RoomH * 0.5f, -(halfD + 0.1f)), new Vector3(RoomW + 0.4f, RoomH, 0.2f), wallMat);
        CreateBox("Wall_West", group, new Vector3(-(halfW + 0.1f), RoomH * 0.5f, 0f), new Vector3(0.2f, RoomH, RoomD), wallMat);
        CreateBox("Wall_East", group, new Vector3(halfW + 0.1f, RoomH * 0.5f, 0f), new Vector3(0.2f, RoomH, RoomD), wallMat);

        AddWallTrim(group, "Trim_North", new Vector3(0f, 0f, halfD - 0.03f), RoomW - 1.2f, metalMat, glowMat, false);
        AddWallTrim(group, "Trim_South", new Vector3(0f, 0f, -(halfD - 0.03f)), RoomW - 1.2f, metalMat, glowMat, false);
        AddWallTrim(group, "Trim_West", new Vector3(-(halfW - 0.03f), 0f, 0f), RoomD - 1.2f, metalMat, glowMat, true);
        AddWallTrim(group, "Trim_East", new Vector3(halfW - 0.03f, 0f, 0f), RoomD - 1.2f, metalMat, glowMat, true);

        // Architectural pilasters flanking side wall boards (clear of Z = -2.8..2.8)
        float[] zRibs = { -5.4f, -3.5f, 3.5f, 5.4f };
        foreach (float z in zRibs)
        {
            CreateBox($"Rib_W_{z:0.0}", group, new Vector3(-(halfW - 0.06f), RoomH * 0.5f, z), new Vector3(0.12f, RoomH, 0.22f), panelMat, false);
            CreateBox($"Rib_E_{z:0.0}", group, new Vector3(halfW - 0.06f, RoomH * 0.5f, z), new Vector3(0.12f, RoomH, 0.22f), panelMat, false);
        }

        Vector3[] corners =
        {
            new Vector3(halfW - 0.25f, 0f, halfD - 0.25f),
            new Vector3(-(halfW - 0.25f), 0f, halfD - 0.25f),
            new Vector3(halfW - 0.25f, 0f, -(halfD - 0.25f)),
            new Vector3(-(halfW - 0.25f), 0f, -(halfD - 0.25f))
        };
        string[] cornerNames = { "Column_NE", "Column_NW", "Column_SE", "Column_SW" };
        for (int i = 0; i < corners.Length; i++)
        {
            GameObject col = new GameObject(cornerNames[i]);
            col.transform.SetParent(group);
            col.transform.position = corners[i];
            col.transform.LookAt(Vector3.zero);
            CreateBox("Body", col.transform, new Vector3(0f, RoomH * 0.5f, 0f), new Vector3(0.80f, RoomH, 0.80f), panelMat);
            CreateBox("Accent_Line", col.transform, new Vector3(0f, RoomH * 0.5f, 0.41f), new Vector3(0.04f, RoomH - 0.4f, 0.02f), glowMat, false);
        }
    }

    private static void AddWallTrim(Transform parent, string name, Vector3 pos, float span, Material metalMat, Material glowMat, bool alongZ)
    {
        Vector3 baseScale = alongZ ? new Vector3(0.06f, 0.14f, span) : new Vector3(span, 0.14f, 0.06f);
        Vector3 topRailScale = alongZ ? new Vector3(0.08f, 0.12f, span) : new Vector3(span, 0.12f, 0.08f);
        Vector3 ledScale = alongZ ? new Vector3(0.025f, 0.025f, span) : new Vector3(span, 0.025f, 0.025f);

        CreateBox(name + "_Baseboard", parent, new Vector3(pos.x, 0.07f, pos.z), baseScale, metalMat, false);
        CreateBox(name + "_CeilingCove", parent, new Vector3(pos.x, RoomH - 0.06f, pos.z), topRailScale, metalMat, false);
        CreateBox(name + "_LED_Top", parent, new Vector3(pos.x, RoomH - 0.14f, pos.z), ledScale, glowMat, false);
    }

    private static void BuildCeilingLightingStrips(Transform parent, Material metalMat, Material lightMat)
    {
        Transform group = CreateGroup("CeilingLights", parent);

        CreateBox("CenterPanel_Frame", group, new Vector3(0f, RoomH - 0.05f, 0f), new Vector3(3.4f, 0.08f, 3.4f), metalMat, false);
        CreateBox("CenterPanel_Glow", group, new Vector3(0f, RoomH - 0.08f, 0f), new Vector3(3.1f, 0.04f, 3.1f), lightMat, false);

        // Two overhead linear troffer rows lighting both inner islands and outer wall benches
        float[] xOffsets = { -7.0f, 7.0f };
        float[] zOffsets = { -3.5f, 0f, 3.5f };
        foreach (float x in xOffsets)
        {
            foreach (float z in zOffsets)
            {
                string tag = $"Troffer_{(x < 0 ? "W" : "E")}_{z:0.0}";
                CreateBox(tag + "_Frame", group, new Vector3(x, RoomH - 0.04f, z), new Vector3(0.80f, 0.06f, 2.5f), metalMat, false);
                CreateBox(tag + "_Light", group, new Vector3(x, RoomH - 0.065f, z), new Vector3(0.60f, 0.03f, 2.3f), lightMat, false);
            }
        }
    }

    // Centerpiece: Low floor emitter base + floating Laptop inside a transparent Fresnel Glass Containment Orb
    private static Transform BuildCentralPodium(Transform parent, Material whiteMat, Material metalMat, Material topPadMat, Material glowMat)
    {
        Transform group = CreateGroup("Podium", parent);

        // Low-profile circular floor emitter ring (keeps player outside orb while raycast clicks pass freely through glass)
        GameObject outerBase = CreateCylinder("OrbBase_Outer", group, new Vector3(0f, 0.045f, 0f),
            new Vector3(3.10f, 0.045f, 3.10f), metalMat, false);
        outerBase.AddComponent<MeshCollider>().sharedMesh = outerBase.GetComponent<MeshFilter>().sharedMesh;
        CreateCylinder("OrbBase_GlowRing", group, new Vector3(0f, 0.095f, 0f), new Vector3(2.82f, 0.012f, 2.82f), glowMat, false);
        CreateCylinder("OrbBase_Core", group, new Vector3(0f, 0.105f, 0f), new Vector3(2.55f, 0.015f, 2.55f), topPadMat, false);
        group.gameObject.AddComponent<PodiumSteps>();

        // Bottom & top pole cradle caps anchoring the glass sphere
        CreateCylinder("OrbPole_Bottom", group, new Vector3(0f, 0.20f, 0f), new Vector3(1.15f, 0.09f, 1.15f), whiteMat, false);
        CreateCylinder("OrbPole_BottomGlow", group, new Vector3(0f, 0.295f, 0f), new Vector3(1.02f, 0.012f, 1.02f), glowMat, false);

        float orbCenterY = 1.72f;
        float orbDiameter = 2.88f;

        // Top ceiling anchor pole meeting the top of the glass sphere
        float topPoleY = orbCenterY + orbDiameter * 0.5f;
        CreateCylinder("OrbPole_TopCap", group, new Vector3(0f, topPoleY, 0f), new Vector3(0.95f, 0.06f, 0.95f), metalMat, false);
        CreateCylinder("OrbPole_TopGlow", group, new Vector3(0f, topPoleY - 0.065f, 0f), new Vector3(0.88f, 0.012f, 0.88f), glowMat, false);
        float rodLen = RoomH - topPoleY;
        CreateCylinder("OrbPole_CeilingRod", group, new Vector3(0f, topPoleY + rodLen * 0.5f, 0f), new Vector3(0.10f, rodLen * 0.5f, 0.10f), metalMat, false);

        // Transparent Fresnel Glass Sphere (NO collider so crosshair raycast clicks right through onto laptop parts!)
        Material glassOrbMat = CreateGlassOrbMaterial();
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "GlassContainmentOrb";
        orb.transform.SetParent(group, false);
        orb.transform.localPosition = new Vector3(0f, orbCenterY, 0f);
        orb.transform.localScale = Vector3.one * orbDiameter;
        Object.DestroyImmediate(orb.GetComponent<Collider>());
        orb.GetComponent<Renderer>().sharedMaterial = glassOrbMat;

        // Floating Laptop Anchor centered inside the glass orb at comfortable eye-level height
        GameObject anchor = new GameObject("LaptopAnchor");
        anchor.transform.SetParent(group);
        anchor.transform.position = new Vector3(0f, 1.32f, 0f);
        return anchor.transform;
    }

    private static Material CreateGlassOrbMaterial()
    {
        string path = $"{MatFolder}/Mat_GlassOrb.mat";
        Shader shader = Shader.Find("Custom/URP_SciFiGlassOrb");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void BuildControlConsole(Transform parent, Material whiteMat, Material metalMat, Material screenBgMat, Material glowMat)
    {
        Transform group = CreateGroup("ControlConsole", parent);
        group.position = new Vector3(0f, 0f, -2.65f);

        CreateBox("Console_Base", group, new Vector3(0f, 0.04f, 0f), new Vector3(0.75f, 0.08f, 0.50f), metalMat);
        CreateBox("Console_Stand", group, new Vector3(0f, 0.49f, 0f), new Vector3(0.24f, 0.82f, 0.20f), whiteMat);

        GameObject head = new GameObject("Console_Head");
        head.transform.SetParent(group);
        head.transform.localPosition = new Vector3(0f, 0.95f, -0.02f);
        head.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);

        CreateBox("Frame", head.transform, Vector3.zero, new Vector3(0.80f, 0.06f, 0.44f), metalMat);
        CreateBox("Screen_Bg", head.transform, new Vector3(0f, 0.032f, 0f), new Vector3(0.68f, 0.01f, 0.34f), screenBgMat);
        CreateBox("Screen_Accent", head.transform, new Vector3(0f, 0.038f, 0.14f), new Vector3(0.60f, 0.008f, 0.025f), glowMat, false);
    }

    // 3 - 3 - (MID) - 3 - 3 Floating Gallery Layout (no tables: floor emitter pad + floating part + overhead lamp & nameplate)
    private static void BuildComponentShowcases33Mid33(Transform parent, Material whiteMat, Material metalMat, Material padMat, Material glowMat, Material lampGlowMat)
    {
        Transform group = CreateGroup("ComponentShowcases", parent);

        float outerX = 7.9f;  // 2.1m clear from outer wall (walkable 360 deg around!)
        float innerX = 4.4f;  // 3.5m clear between columns, 2.9m clear to central podium
        float[] zSlots = { -3.0f, 0f, 3.0f };

        (string name, string title, string sub, string asset)[] col1OuterWest =
        {
            ("Showcase_01_CPU", "CPU", "Pemrosesan utama", "Assets/Models/AMD_CPU/source/9800x3dlowpoly.glb"),
            ("Showcase_02_GPU", "GPU (TU106)", "Pengolah grafis", "Assets/Models/tu106-410-a1.glb"),
            ("Showcase_03_Motherboard", "Motherboard", "Papan sirkuit utama", "Assets/Models/lowpoly_ps2_motherboard_textured_model.glb")
        };
        (string name, string title, string sub, string asset)[] col2InnerWest =
        {
            ("Showcase_04_CoolingFan", "Cooling Fan", "Pendingin aktif", "Assets/Models/laptop_cooling_fan.glb"),
            ("Showcase_05_CopperHeatpipe", "Copper Heatpipe", "Penghantar panas", "Assets/Models/copper_heatpipe.glb"),
            ("Showcase_06_Battery", "Baterai Laptop", "Sumber daya", "Assets/Models/mac_laptop_battery.glb")
        };
        (string name, string title, string sub, string asset)[] col3InnerEast =
        {
            ("Showcase_07_RAM", "RAM DDR4", "Memori sementara", "Assets/Models/8_gb_ram_sodimm_ddr4.glb"),
            ("Showcase_08_SSD", "SSD NVMe M.2", "Penyimpanan data", "Assets/Models/samsung_980_pro_nvme_1tb.glb"),
            ("Showcase_09_WiFiCard", "Kartu Wi-Fi 6E", "Jaringan nirkabel", "Assets/Models/Intel AX210 NGW WiFi 6 & BT NVMe.glb")
        };
        (string name, string title, string sub, string asset)[] col4OuterEast =
        {
            ("Showcase_10_Touchpad", "Touchpad", "Input sentuh", "Assets/Models/laptop_touchpad.glb"),
            ("Showcase_11_Speaker", "Speaker Stereo", "Output audio", "Assets/Models/laptop_speaker.glb"),
            ("Showcase_12_IOBoard", "Papan I/O & LAN", "Port dan jaringan kabel", "Assets/Models/laptop_io_board.glb")
        };

        for (int i = 0; i < 3; i++)
        {
            Transform a1 = CreateFloatingStation(col1OuterWest[i].name, col1OuterWest[i].title, col1OuterWest[i].sub, group, new Vector3(-outerX, 0f, zSlots[i]), true, whiteMat, metalMat, padMat, glowMat, lampGlowMat);
            PlaceFloatingModel(col1OuterWest[i].asset, a1, 0.62f);

            Transform a2 = CreateFloatingStation(col2InnerWest[i].name, col2InnerWest[i].title, col2InnerWest[i].sub, group, new Vector3(-innerX, 0f, zSlots[i]), true, whiteMat, metalMat, padMat, glowMat, lampGlowMat);
            PlaceFloatingModel(col2InnerWest[i].asset, a2, 0.62f);

            Transform a3 = CreateFloatingStation(col3InnerEast[i].name, col3InnerEast[i].title, col3InnerEast[i].sub, group, new Vector3(innerX, 0f, zSlots[i]), false, whiteMat, metalMat, padMat, glowMat, lampGlowMat);
            PlaceFloatingModel(col3InnerEast[i].asset, a3, 0.62f);

            Transform a4 = CreateFloatingStation(col4OuterEast[i].name, col4OuterEast[i].title, col4OuterEast[i].sub, group, new Vector3(outerX, 0f, zSlots[i]), false, whiteMat, metalMat, padMat, glowMat, lampGlowMat);
            PlaceFloatingModel(col4OuterEast[i].asset, a4, 0.62f);
        }
    }

    private static Transform CreateFloatingStation(string name, string title, string subtitle, Transform parent, Vector3 pos, bool faceEast,
        Material whiteMat, Material metalMat, Material padMat, Material glowMat, Material lampGlowMat)
    {
        GameObject station = new GameObject(name);
        station.transform.SetParent(parent);
        station.transform.position = pos;
        // Local +Z faces toward the center hall
        station.transform.rotation = Quaternion.Euler(0f, faceEast ? 90f : -90f, 0f);

        // 1) Low-profile futuristic Floor Emitter Pad (no bulky table!)
        CreateCylinder("FloorPad_Outer", station.transform, new Vector3(0f, 0.025f, 0f), new Vector3(1.18f, 0.025f, 1.18f), metalMat);
        CreateCylinder("FloorPad_GlowRing", station.transform, new Vector3(0f, 0.052f, 0f), new Vector3(1.02f, 0.008f, 1.02f), glowMat, false);
        CreateCylinder("FloorPad_Core", station.transform, new Vector3(0f, 0.056f, 0f), new Vector3(0.88f, 0.008f, 0.88f), padMat, false);

        // 2) Floating Component Anchor at chest/eye viewing height (Y = 1.48m)
        GameObject anchor = new GameObject("ComponentAnchor");
        anchor.transform.SetParent(station.transform, false);
        anchor.transform.localPosition = new Vector3(0f, 1.48f, 0f);

        // 3) Overhead Hanging Nameplate Signboard (double-sided so readable from both aisles!)
        float signY = 2.34f;
        CreateBox("Sign_Frame", station.transform, new Vector3(0f, signY, 0f), new Vector3(1.26f, 0.32f, 0.055f), padMat, false);
        CreateBox("Sign_TopGlow", station.transform, new Vector3(0f, signY + 0.17f, 0f), new Vector3(1.28f, 0.022f, 0.065f), glowMat, false);
        CreateBox("Sign_BottomGlow", station.transform, new Vector3(0f, signY - 0.17f, 0f), new Vector3(1.28f, 0.016f, 0.060f), metalMat, false);

        AddSignLabelCanvas(station.transform, "SignText_Front", new Vector3(0f, signY, 0.032f), Quaternion.Euler(0f, 180f, 0f), title, subtitle);
        AddSignLabelCanvas(station.transform, "SignText_Back", new Vector3(0f, signY, -0.032f), Quaternion.identity, title, subtitle);

        // 4) Overhead Spotlight Lamp Fixture + slim suspension rod up to the ceiling
        float lampY = 2.74f;
        CreateCylinder("Lamp_Body", station.transform, new Vector3(0f, lampY, 0f), new Vector3(0.48f, 0.07f, 0.48f), whiteMat, false);
        CreateCylinder("Lamp_Rim", station.transform, new Vector3(0f, lampY - 0.065f, 0f), new Vector3(0.50f, 0.015f, 0.50f), metalMat, false);
        CreateCylinder("Lamp_EmitterLens", station.transform, new Vector3(0f, lampY - 0.076f, 0f), new Vector3(0.42f, 0.008f, 0.42f), lampGlowMat, false);

        // Thin connectors: sign -> lamp -> ceiling
        CreateCylinder("Connector_SignToLamp", station.transform, new Vector3(0f, 2.58f, 0f), new Vector3(0.03f, 0.10f, 0.03f), metalMat, false);
        float rodH = RoomH - lampY;
        CreateCylinder("Ceiling_DropRod", station.transform, new Vector3(0f, lampY + rodH * 0.5f, 0f), new Vector3(0.04f, rodH * 0.5f, 0.04f), metalMat, false);

        return anchor.transform;
    }

    private static void AddSignLabelCanvas(Transform parent, string name, Vector3 localPos, Quaternion localRot, string title, string subtitle)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasObj = new GameObject(name);
        canvasObj.transform.SetParent(parent, false);
        canvasObj.transform.localPosition = localPos;
        canvasObj.transform.localRotation = localRot;
        canvasObj.transform.localScale = Vector3.one * 0.002f; // 600px -> 1.20m world width

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rt = canvasObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(600f, 145f);

        CreateWorldText("SubLabel", canvasObj.transform, font, 24, FontStyle.Bold, new Color(0.20f, 0.90f, 1f, 1f),
            new Vector2(0f, 0.62f), new Vector2(1f, 0.95f), subtitle);
        CreateWorldText("TitleLabel", canvasObj.transform, font, 42, FontStyle.Bold, Color.white,
            new Vector2(0f, 0.08f), new Vector2(1f, 0.62f), title);
    }

    private static void CreateWorldText(string name, Transform parent, Font font, int fontSize, FontStyle style, Color col, Vector2 aMin, Vector2 aMax, string text)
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
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = col;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = text;
    }

    private static void PopulateCenterLaptop(Transform laptopAnchor)
    {
        GameObject deckPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/hp_elitebook_keyboard_deck.glb");
        GameObject dispPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/hp_elitebook_display.glb");
        GameObject botPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/laptop_bottom_cover.glb");

        if (deckPrefab != null)
        {
            GameObject deck = InstantiateModel(deckPrefab, laptopAnchor, "Laptop_KeyboardDeck");
            deck.transform.localPosition = new Vector3(0f, 0.040f, 0f);
            deck.transform.localRotation = Quaternion.identity;
        }
        if (dispPrefab != null)
        {
            GameObject disp = InstantiateModel(dispPrefab, laptopAnchor, "Laptop_Display");
            // Exact matched offset from split_elitebook.mjs (X negated for glTF RH->LH)
            disp.transform.localPosition = new Vector3(0.0001f, 0.040f + 0.29738f, 0.3561f);
            disp.transform.localRotation = Quaternion.identity;
        }
        if (botPrefab != null)
        {
            GameObject bot = InstantiateModel(botPrefab, laptopAnchor, "Laptop_BottomCover");
            bot.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            bot.transform.localRotation = Quaternion.identity;
        }
    }

    // Normalizes any imported GLB to float cleanly centered around ComponentAnchor with a slight display tilt
    private static void PlaceFloatingModel(string assetPath, Transform anchor, float targetMaxSize)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning("LabRoomBuilder: model belum ditemukan di " + assetPath);
            return;
        }

        GameObject inst = InstantiateModel(prefab, anchor, Path.GetFileNameWithoutExtension(assetPath));
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;

        if (!TryGetRendererBounds(inst, out Bounds b)) return;

        // Orient front/top face upward (-90 deg maps glTF +Z and LH-flipped -X cleanly to +Y)
        Vector3 localSize = Quaternion.Inverse(anchor.rotation) * b.size;
        float sx = Mathf.Abs(localSize.x), sy = Mathf.Abs(localSize.y), sz = Mathf.Abs(localSize.z);
        if (sx < sy * 0.45f && sx < sz * 0.45f)
            inst.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
        else if (sz < sy * 0.45f && sz < sx * 0.45f)
            inst.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        TryGetRendererBounds(inst, out b);
        Vector3 flatSize = Quaternion.Inverse(anchor.rotation) * b.size;
        if (Mathf.Abs(flatSize.z) > Mathf.Abs(flatSize.x) * 1.15f)
            inst.transform.Rotate(anchor.up, 90f, Space.World);

        // Tilt 38 deg toward center hall so flat chips/boards clearly show their top face from eye height
        inst.transform.Rotate(anchor.right, 38f, Space.World);

        TryGetRendererBounds(inst, out b);
        float maxDim = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (maxDim > 1e-5f)
            inst.transform.localScale = Vector3.one * (targetMaxSize / maxDim);

        TryGetRendererBounds(inst, out b);
        inst.transform.position += anchor.position - b.center;
    }

    private static GameObject InstantiateModel(GameObject prefab, Transform parent, string name)
    {
        GameObject inst = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        if (inst == null) inst = Object.Instantiate(prefab, parent);
        inst.name = name;
        return inst;
    }

    private static bool TryGetRendererBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            bounds = default;
            return false;
        }
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    private static void BuildDisplayBoards(Transform parent, Material frameMat, Material surfaceMat, Material darkPadMat, Material glowMat)
    {
        Transform group = CreateGroup("DisplayBoards", parent);
        float halfW = RoomW * 0.5f;
        float halfD = RoomD * 0.5f;

        CreateDisplayBoard("Board_North_Title", group, new Vector3(0f, 3.25f, halfD - 0.03f), new Vector2(5.8f, 1.55f), frameMat, surfaceMat, glowMat);
        CreateDisplayBoard("Board_North_LeftInfo", group, new Vector3(-5.5f, 2.65f, halfD - 0.03f), new Vector2(3.0f, 1.65f), frameMat, surfaceMat, glowMat);
        CreateDisplayBoard("Board_North_RightInfo", group, new Vector3(5.5f, 2.65f, halfD - 0.03f), new Vector2(3.0f, 1.65f), frameMat, surfaceMat, glowMat);

        // Interactive Community Photo Wall: "Show Your Laptop" on West Wall (Auto-Grid + S3 Carousel)
        CreateShowYourLaptopWallBoard(group, new Vector3(-(halfW - 0.03f), 2.35f, 0f), new Vector2(5.8f, 2.2f), frameMat, darkPadMat, glowMat);

        CreateDisplayBoard("Board_East_Wall", group, new Vector3(halfW - 0.03f, 2.35f, 0f), new Vector2(5.8f, 1.6f), frameMat, surfaceMat, glowMat);
    }

    private static void CreateShowYourLaptopWallBoard(Transform parent, Vector3 pos, Vector2 size, Material frameMat, Material darkBgMat, Material glowMat)
    {
        GameObject board = new GameObject("ShowYourLaptop_Board");
        board.transform.SetParent(parent);
        board.transform.position = pos;
        // +Z into West wall (-X) so front (-Z) faces East into the room with upright UVs
        board.transform.rotation = Quaternion.LookRotation(new Vector3(-1f, 0f, 0f), Vector3.up);

        CreateBox("Frame", board.transform, Vector3.zero, new Vector3(size.x + 0.18f, size.y + 0.18f, 0.08f), frameMat, false);
        CreateBox("Backing", board.transform, new Vector3(0f, 0f, -0.02f), new Vector3(size.x, size.y, 0.05f), darkBgMat, false);
        CreateBox("Accent_Top", board.transform, new Vector3(0f, size.y * 0.5f + 0.11f, -0.03f), new Vector3(size.x + 0.18f, 0.03f, 0.04f), glowMat, false);
        CreateBox("Accent_Bottom", board.transform, new Vector3(0f, -(size.y * 0.5f + 0.11f), -0.03f), new Vector3(size.x + 0.18f, 0.025f, 0.04f), glowMat, false);

        // Clickable hitbox covering the entire wall board
        BoxCollider col = board.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0f, -0.06f);
        col.size = new Vector3(size.x, size.y, 0.18f);

        // World-Space Canvas for Header + Auto-Scaling Photo Mosaic Grid
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject canvasObj = new GameObject("PhotoWallCanvas");
        canvasObj.transform.SetParent(board.transform, false);
        canvasObj.transform.localPosition = new Vector3(0f, 0f, -0.052f);
        canvasObj.transform.localRotation = Quaternion.identity; // front (-Z) faces into room
        canvasObj.transform.localScale = Vector3.one * 0.005f;     // 1160 x 440 px -> 5.8m x 2.2m

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform crt = canvasObj.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(1160f, 440f);

        CreateWorldText("WallHeader", canvasObj.transform, font, 32, FontStyle.Bold, new Color(0.75f, 0.94f, 1f, 1f),
            new Vector2(0f, 0.85f), new Vector2(1f, 0.97f), "Show Your Laptop (dekati dan klik untuk melihat galeri)");

        GameObject gridObj = new GameObject("PhotoGrid");
        gridObj.transform.SetParent(canvasObj.transform, false);
        RectTransform grt = gridObj.AddComponent<RectTransform>();
        grt.anchorMin = new Vector2(0.03f, 0.05f);
        grt.anchorMax = new Vector2(0.97f, 0.82f);
        grt.offsetMin = Vector2.zero;
        grt.offsetMax = Vector2.zero;

        ShowYourLaptopBoard boardComp = board.AddComponent<ShowYourLaptopBoard>();
        SerializedObject so = new SerializedObject(boardComp);
        so.FindProperty("wallGridContainer").objectReferenceValue = gridObj.transform;
        so.FindProperty("wallGridAreaSize").vector2Value = new Vector2(1080f, 330f);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateDisplayBoard(string name, Transform parent, Vector3 pos, Vector2 size, Material frameMat, Material surfaceMat, Material glowMat)
    {
        GameObject board = new GameObject(name);
        board.transform.SetParent(parent);
        board.transform.position = pos;

        Vector3 inwardNormal = Mathf.Abs(pos.x) > Mathf.Abs(pos.z)
            ? new Vector3(Mathf.Sign(pos.x), 0f, 0f)
            : new Vector3(0f, 0f, Mathf.Sign(pos.z));
        board.transform.rotation = Quaternion.LookRotation(inwardNormal, Vector3.up);

        CreateBox("Frame", board.transform, Vector3.zero, new Vector3(size.x + 0.14f, size.y + 0.14f, 0.06f), frameMat, false);
        CreateBox("Accent_Top", board.transform, new Vector3(0f, size.y * 0.5f + 0.09f, -0.02f), new Vector3(size.x + 0.14f, 0.025f, 0.03f), glowMat, false);

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Poster_Surface";
        quad.transform.SetParent(board.transform);
        quad.transform.localPosition = new Vector3(0f, 0f, -0.035f);
        quad.transform.localRotation = Quaternion.identity;
        quad.transform.localScale = new Vector3(size.x, size.y, 1f);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.GetComponent<Renderer>().sharedMaterial = surfaceMat;
    }

    private static void BuildEntranceDoor(Transform parent, Material frameMat, Material glassMat, Material glowMat)
    {
        Transform group = CreateGroup("EntranceDoor", parent);
        group.position = new Vector3(0f, 0f, -(RoomD * 0.5f - 0.06f));

        CreateBox("Door_Frame_L", group, new Vector3(-1.25f, 1.45f, 0f), new Vector3(0.16f, 2.9f, 0.14f), frameMat, false);
        CreateBox("Door_Frame_R", group, new Vector3(1.25f, 1.45f, 0f), new Vector3(0.16f, 2.9f, 0.14f), frameMat, false);
        CreateBox("Door_Frame_Top", group, new Vector3(0f, 2.95f, 0f), new Vector3(2.66f, 0.16f, 0.14f), frameMat, false);
        CreateBox("Door_Header_LED", group, new Vector3(0f, 3.06f, 0.04f), new Vector3(2.4f, 0.035f, 0.04f), glowMat, false);

        CreateBox("Door_Glass_L", group, new Vector3(-0.58f, 1.44f, 0f), new Vector3(1.10f, 2.84f, 0.05f), glassMat, false);
        CreateBox("Door_Glass_R", group, new Vector3(0.58f, 1.44f, 0f), new Vector3(1.10f, 2.84f, 0.05f), glassMat, false);
        CreateBox("Door_Handle_L", group, new Vector3(-0.10f, 1.15f, 0.06f), new Vector3(0.04f, 0.45f, 0.06f), frameMat, false);
        CreateBox("Door_Handle_R", group, new Vector3(0.10f, 1.15f, 0.06f), new Vector3(0.04f, 0.45f, 0.06f), frameMat, false);
    }

    private static void BuildLightingAndPostFX(Transform parent)
    {
        Transform group = CreateGroup("Lighting", parent);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.77f, 0.84f);
        RenderSettings.ambientEquatorColor = new Color(0.56f, 0.61f, 0.68f);
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.46f, 0.52f);

        Light spot = CreateLight("Light_PodiumSpot", group, new Vector3(0f, RoomH - 0.15f, 0f), Quaternion.Euler(90f, 0f, 0f), LightType.Spot);
        spot.color = new Color(0.98f, 0.99f, 1.0f);
        spot.intensity = 24f;
        spot.range = 9.5f;
        spot.spotAngle = 68f;
        spot.innerSpotAngle = 38f;
        spot.shadows = LightShadows.Soft;

        // Six balanced cleanroom ceiling lights covering all 4 showcase rows evenly
        Vector3[] ceilingPts =
        {
            new Vector3(-7.0f, RoomH - 0.35f, -3.5f),
            new Vector3(-7.0f, RoomH - 0.35f,  3.5f),
            new Vector3( 0.0f, RoomH - 0.35f, -4.5f),
            new Vector3( 0.0f, RoomH - 0.35f,  4.5f),
            new Vector3( 7.0f, RoomH - 0.35f, -3.5f),
            new Vector3( 7.0f, RoomH - 0.35f,  3.5f)
        };
        string[] lightNames = { "Light_Lab_SW", "Light_Lab_NW", "Light_Hall_S", "Light_Hall_N", "Light_Lab_SE", "Light_Lab_NE" };
        for (int i = 0; i < ceilingPts.Length; i++)
        {
            Light pt = CreateLight(lightNames[i], group, ceilingPts[i], Quaternion.identity, LightType.Point);
            pt.color = new Color(0.95f, 0.98f, 1.0f);
            pt.intensity = 10.5f;
            pt.range = 12.5f;
            pt.shadows = LightShadows.None;
        }

        GameObject volumeObj = new GameObject("Global Volume");
        volumeObj.transform.SetParent(group);
        Volume vol = volumeObj.AddComponent<Volume>();
        vol.isGlobal = true;
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
        if (profile != null)
            vol.sharedProfile = profile;
    }

    private static void BuildCameraAndSpawn()
    {
        GameObject spawn = new GameObject("PlayerSpawn");
        spawn.transform.position = new Vector3(0f, 0f, -5.9f);
        spawn.transform.rotation = Quaternion.identity;

        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.position = new Vector3(0f, 1.65f, -5.9f);
        camObj.transform.LookAt(new Vector3(0f, 1.25f, 0f));

        Camera cam = camObj.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.05f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.85f, 0.88f, 0.92f);

        camObj.AddComponent<AudioListener>();
        var camData = camObj.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
    }

    private static Light CreateLight(string name, Transform parent, Vector3 pos, Quaternion rot, LightType type)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.transform.rotation = rot;
        Light l = obj.AddComponent<Light>();
        l.type = type;
        obj.AddComponent<UniversalAdditionalLightData>();
        return l;
    }

    private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = true)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = localScale;
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider)
            Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    private static GameObject CreateCylinder(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = true)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.identity;
        obj.transform.localScale = localScale;
        obj.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider)
            Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        return g.transform;
    }

    private static Material CreateLitMaterial(string name, Color baseColor, float metallic, float smoothness, Texture2D baseMap = null, Vector2? tiling = null)
    {
        Material mat = GetOrCreateMaterial(name);
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (baseMap != null)
        {
            mat.SetTexture("_BaseMap", baseMap);
            if (tiling.HasValue)
                mat.SetTextureScale("_BaseMap", tiling.Value);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateEmissiveMaterial(string name, Color color, float intensity)
    {
        Material mat = GetOrCreateMaterial(name);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", 0.5f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * intensity);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material GetOrCreateMaterial(string name)
    {
        string path = $"{MatFolder}/{name}.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (existing != null)
        {
            existing.shader = shader;
            return existing;
        }

        Material mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static Texture2D CreateCleanroomTileTexture()
    {
        const int size = 512;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color baseTile = new Color(0.95f, 0.96f, 0.98f, 1f);
        Color seam = new Color(0.76f, 0.80f, 0.86f, 1f);
        Color subSeam = new Color(0.87f, 0.90f, 0.94f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isOuter = x < 3 || y < 3 || x >= size - 2 || y >= size - 2;
                bool isInner = !isOuter && (Mathf.Abs(x - size / 2) <= 1 || Mathf.Abs(y - size / 2) <= 1);
                tex.SetPixel(x, y, isOuter ? seam : (isInner ? subSeam : baseTile));
            }
        }
        tex.Apply();

        string fullPath = Path.Combine(Application.dataPath, "Textures/Lab/LabFloorGrid.png");
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(FloorTexPath, ImportAssetOptions.ForceUpdate);
        if (AssetImporter.GetAtPath(FloorTexPath) is TextureImporter importer)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(FloorTexPath);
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
