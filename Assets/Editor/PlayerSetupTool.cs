using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlayerSetupTool
{
    [MenuItem("Tools/Setup FPS Player")]
    public static void SetupPlayerInCurrentScene()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            player = new GameObject("Player");
            Undo.RegisterCreatedObjectUndo(player, "Create FPS Player");
        }

        GameObject spawn = GameObject.Find("PlayerSpawn");
        Vector3 spawnPos = spawn != null ? spawn.transform.position : new Vector3(0f, 0f, -3.7f);
        Quaternion spawnRot = spawn != null ? spawn.transform.rotation : Quaternion.identity;

        player.transform.SetPositionAndRotation(spawnPos, spawnRot);
        player.tag = "Player";

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc == null) cc = Undo.AddComponent<CharacterController>(player);
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.25f;

        Camera mainCam = Camera.main;
        if (mainCam == null) mainCam = Object.FindAnyObjectByType<Camera>();
        if (mainCam != null)
        {
            Undo.SetTransformParent(mainCam.transform, player.transform, "Parent Main Camera to Player");
            mainCam.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            mainCam.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
        }

        FirstPersonController fps = player.GetComponent<FirstPersonController>();
        if (fps == null) fps = Undo.AddComponent<FirstPersonController>(player);

        if (mainCam != null)
        {
            SerializedObject so = new SerializedObject(fps);
            so.FindProperty("cameraTransform").objectReferenceValue = mainCam.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(player.scene);
        Selection.activeGameObject = player;

        Debug.Assert(player.GetComponent<CharacterController>() != null, "PlayerSetupTool: CharacterController missing");
        Debug.Assert(player.GetComponentInChildren<Camera>() != null, "PlayerSetupTool: Main Camera tidak ditemukan");
        Debug.Log("FPS Player siap! Tekan Ctrl+S untuk save scene, lalu klik Play (WASD + Mouse, Shift lari, Esc lepas kursor).");
    }
}
