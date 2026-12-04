using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class HologramSetupTool
{
    private const string TexPath = "Assets/Textures/Lab/AdamOsborne_Osborne1.png";
    private const string HoloMatPath = "Assets/Materials/Lab/Mat_AdamOsborneHologram.mat";
    private const string BeamMatPath = "Assets/Materials/Lab/Mat_HologramBeam.mat";
    private const string ConeMeshPath = "Assets/Materials/Lab/HologramBeamConeTall.asset";

    [MenuItem("Tools/Add Adam Osborne Hologram")]
    public static void AddHologramToScene()
    {
        Texture2D holoTex = LoadHologramTexture();
        if (holoTex == null)
        {
            Debug.LogError("HologramSetupTool: tekstur tidak ditemukan di " + TexPath);
            return;
        }

        Shader holoShader = Shader.Find("Custom/URP_HologramCutout");
        Shader beamShader = Shader.Find("Custom/URP_HologramBeam");
        if (holoShader == null || beamShader == null)
        {
            Debug.LogError("HologramSetupTool: shader hologram belum ter-compile. Tunggu Unity selesai refresh lalu coba lagi.");
            return;
        }

        Material holoMat = GetOrCreateMaterial(HoloMatPath, holoShader);
        holoMat.SetTexture("_BaseMap", holoTex);
        holoMat.SetColor("_HoloColor", new Color(0.08f, 1.35f, 1.85f, 1f));
        holoMat.SetColor("_ShadowTint", new Color(0.02f, 0.24f, 0.56f, 1f));
        EditorUtility.SetDirty(holoMat);

        Material beamMat = GetOrCreateMaterial(BeamMatPath, beamShader);
        beamMat.SetColor("_BeamColor", new Color(0.05f, 0.78f, 1.0f, 1f));
        beamMat.SetFloat("_Opacity", 0.16f);
        EditorUtility.SetDirty(beamMat);

        Material metalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab/Mat_Aluminum.mat");
        Material padMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab/Mat_DisplayPad.mat");
        Material glowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab/Mat_TechBlueGlow.mat");

        // Replace existing instance cleanly if re-run
        GameObject existing = GameObject.Find("AdamOsborne_Hologram");
        if (existing != null) Undo.DestroyObjectImmediate(existing);

        GameObject root = new GameObject("AdamOsborne_Hologram");
        Undo.RegisterCreatedObjectUndo(root, "Create Adam Osborne Hologram");
        // Centered behind main laptop podium; elevated tall so it stands clearly visible above the podium
        root.transform.position = new Vector3(0f, 0f, 4.65f);

        Material whiteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Lab/Mat_BenchWhite.mat");

        // Tall elevated monument-style 3D Hologram Projector Pedestal (top at Y = 1.18m)
        CreatePart(PrimitiveType.Cylinder, "Projector_Plinth", root.transform, new Vector3(0f, 0.10f, 0f), new Vector3(2.10f, 0.10f, 2.10f), metalMat, true);
        CreatePart(PrimitiveType.Cylinder, "Projector_BaseRing", root.transform, new Vector3(0f, 0.21f, 0f), new Vector3(1.90f, 0.014f, 1.90f), glowMat, false);
        CreatePart(PrimitiveType.Cylinder, "Projector_Column", root.transform, new Vector3(0f, 0.64f, 0f), new Vector3(1.45f, 0.42f, 1.45f), whiteMat != null ? whiteMat : metalMat, true);
        CreatePart(PrimitiveType.Cylinder, "Projector_Cap", root.transform, new Vector3(0f, 1.11f, 0f), new Vector3(1.62f, 0.05f, 1.62f), padMat, true);
        CreatePart(PrimitiveType.Cylinder, "Projector_Lens", root.transform, new Vector3(0f, 1.17f, 0f), new Vector3(1.15f, 0.015f, 1.15f), glowMat, false);

        // Two segmented holographic emitter rings spinning above the elevated pedestal
        Transform outerRing = CreateSegmentedRing("EmitterRing_Outer", root.transform, new Vector3(0f, 1.26f, 0f), 0.96f, 8, glowMat);
        Transform innerRing = CreateSegmentedRing("EmitterRing_Inner", root.transform, new Vector3(0f, 1.38f, 0f), 0.68f, 6, glowMat);

        // Tall rising translucent projection beam cone
        GameObject beamObj = new GameObject("Projection_Beam");
        beamObj.transform.SetParent(root.transform, false);
        beamObj.transform.localPosition = new Vector3(0f, 1.18f, 0f);
        beamObj.AddComponent<MeshFilter>().sharedMesh = GetOrCreateHollowConeMesh(0.56f, 1.60f, 2.35f, 32);
        beamObj.AddComponent<MeshRenderer>().sharedMaterial = beamMat;

        // Large elevated Adam Osborne & Osborne 1 Hologram (exact 3:2 aspect ratio, spans Y = 1.53m .. 3.63m)
        GameObject holoQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        holoQuad.name = "AdamOsborne_Projection";
        holoQuad.transform.SetParent(root.transform, false);
        holoQuad.transform.localPosition = new Vector3(0f, 2.58f, 0f);
        holoQuad.transform.localRotation = Quaternion.identity; // -Z faces South toward spawn/podium
        holoQuad.transform.localScale = new Vector3(3.15f, 2.10f, 1f);
        Object.DestroyImmediate(holoQuad.GetComponent<Collider>());
        holoQuad.GetComponent<Renderer>().sharedMaterial = holoMat;

        HologramProjectorFX fx = root.AddComponent<HologramProjectorFX>();
        SerializedObject so = new SerializedObject(fx);
        so.FindProperty("hologramPanel").objectReferenceValue = holoQuad.transform;
        so.FindProperty("outerRing").objectReferenceValue = outerRing;
        so.FindProperty("innerRing").objectReferenceValue = innerRing;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(root.scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = root;

        Debug.Log("Hologram Adam Osborne & Osborne 1 (1981) berhasil dipasang di posisi (0, 0, 4.3)! Tekan Ctrl+S untuk save.");
    }

    private static Texture2D LoadHologramTexture()
    {
        AssetDatabase.ImportAsset(TexPath, ImportAssetOptions.ForceUpdate);
        if (AssetImporter.GetAtPath(TexPath) is TextureImporter importer)
        {
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
    }

    private static Material GetOrCreateMaterial(string path, Shader shader)
    {
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.shader = shader;
            return existing;
        }
        Material mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;
        if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    private static Transform CreateSegmentedRing(string name, Transform parent, Vector3 localPos, float radius, int segments, Material glowMat)
    {
        GameObject ring = new GameObject(name);
        ring.transform.SetParent(parent, false);
        ring.transform.localPosition = localPos;
        float arcLen = (2f * Mathf.PI * radius / segments) * 0.58f;
        for (int i = 0; i < segments; i++)
        {
            float ang = (i / (float)segments) * Mathf.PI * 2f;
            GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seg.name = "Arc_" + i;
            seg.transform.SetParent(ring.transform, false);
            seg.transform.localPosition = new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius);
            seg.transform.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg + 90f, 0f);
            seg.transform.localScale = new Vector3(arcLen, 0.018f, 0.028f);
            Object.DestroyImmediate(seg.GetComponent<Collider>());
            if (glowMat != null) seg.GetComponent<Renderer>().sharedMaterial = glowMat;
        }
        return ring.transform;
    }

    private static Mesh GetOrCreateHollowConeMesh(float bottomR, float topR, float height, int segs)
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(ConeMeshPath);
        if (existing != null) return existing;

        Mesh m = new Mesh { name = "HologramBeamCone" };
        Vector3[] verts = new Vector3[(segs + 1) * 2];
        Vector2[] uvs = new Vector2[(segs + 1) * 2];
        int[] tris = new int[segs * 6];

        for (int i = 0; i <= segs; i++)
        {
            float u = i / (float)segs;
            float ang = u * Mathf.PI * 2f;
            float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
            verts[i * 2] = new Vector3(c * bottomR, 0f, s * bottomR);
            verts[i * 2 + 1] = new Vector3(c * topR, height, s * topR);
            uvs[i * 2] = new Vector2(u, 0f);
            uvs[i * 2 + 1] = new Vector2(u, 1f);
        }

        for (int i = 0; i < segs; i++)
        {
            int b = i * 2;
            int t = i * 6;
            tris[t] = b; tris[t + 1] = b + 1; tris[t + 2] = b + 3;
            tris[t + 3] = b; tris[t + 4] = b + 3; tris[t + 5] = b + 2;
        }

        m.vertices = verts;
        m.uv = uvs;
        m.triangles = tris;
        m.RecalculateNormals();
        AssetDatabase.CreateAsset(m, ConeMeshPath);
        return m;
    }
}
