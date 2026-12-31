using System.IO;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 按会议纪要调整第一关：缩小角色、挡住床铺、打乱摆放、藏起手电筒，并接上压力板和开场。
/// </summary>
[InitializeOnLoad]
static class R01MeetingLayout
{
    const string ScenePath = "Assets/Scenes/Whitebox_Lost.unity";
    static string MarkerPath =>
        Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "r01-meeting-v2.txt");

    static bool done;

    static R01MeetingLayout()
    {
        EditorApplication.update += Run;
    }

    static void Run()
    {
        if (done || WireR01Interactions.Busy || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            return;
        if (Object.FindFirstObjectByType<R01PowerSwitch>() != null ||
            (File.Exists(MarkerPath) && GameObject.Find("杂物_挡手电") != null))
        {
            done = true;
            EditorApplication.update -= Run;
            return;
        }

        done = true;
        EditorApplication.update -= Run;
        Apply();
        File.WriteAllText(MarkerPath, "v2");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("R01 已按会议纪要调整：角色缩小、床铺加高阻挡、杂物重摆、手电筒藏到遮挡后。");
    }

    [MenuItem("Tools/失联航线/按会议纪要调整第一关")]
    public static void ApplyFromMenu()
    {
        if (Object.FindFirstObjectByType<R01PowerSwitch>() != null)
        {
            Debug.LogWarning("当前为 R01 分岔版，不应用旧会议布局。");
            return;
        }
        Apply();
        File.WriteAllText(MarkerPath, "v2");
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }

    public static void Apply()
    {
        var room = GameObject.Find("R01_休眠舱");
        if (room == null)
        {
            Debug.LogError("R01MeetingLayout: 找不到 R01_休眠舱。");
            return;
        }

        ScalePlayer();
        RaiseBedWalls(room.transform);
        SoftenCabinets();
        ScatterBarricades();
        PlaceFlashlightPuzzle(room.transform);
        ShowPressurePlate();
        EnsureBeats();
        EnsureRegionHint();
    }

    static void ScalePlayer()
    {
        var player = Object.FindFirstObjectByType<FirstPersonController>();
        if (player == null)
            return;

        var body = player.GetComponent<CharacterController>();
        if (body != null)
        {
            body.height = 1.55f;
            body.radius = 0.32f;
            body.center = new Vector3(0f, 0.775f, 0f);
            body.stepOffset = 0.25f;
        }

        player.GroundedRadius = 0.32f;
        player.JumpHeight = 0.85f;
        EditorUtility.SetDirty(player);
        if (body != null)
            EditorUtility.SetDirty(body);

        var cameraRoot = player.CinemachineCameraTarget;
        if (cameraRoot != null)
            cameraRoot.transform.localPosition = new Vector3(0f, 1.38f, 0f);

        var capsule = player.transform.Find("Capsule");
        if (capsule != null)
        {
            capsule.localPosition = new Vector3(0f, 0.775f, 0f);
            capsule.localScale = new Vector3(0.64f, 0.62f, 0.64f);
        }

        if (player.GetComponent<StoryCamera>() == null)
            player.gameObject.AddComponent<StoryCamera>();
    }

    static void RaiseBedWalls(Transform room)
    {
        var beds = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in room)
        {
            if (child != null && child.name.Contains("休眠床") && !child.name.StartsWith("床挡_"))
                beds.Add(child);
        }

        foreach (var child in beds)
        {
            string wallName = "床挡_" + child.name;
            if (GameObject.Find(wallName) != null)
                continue;

            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = wallName;
            wall.transform.SetParent(room, false);
            wall.transform.localPosition = child.localPosition + Vector3.up * 1.15f;
            wall.transform.localRotation = child.localRotation;
            wall.transform.localScale = new Vector3(child.localScale.x + 0.15f, 2.3f, child.localScale.z + 0.15f);
            var renderer = wall.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.enabled = false;
        }
    }

    static void SoftenCabinets()
    {
        Shrink("A7_设备柜", new Vector3(1.05f, 0.85f, 0.9f), new Vector3(8.7f, 0.42f, 7.4f), Quaternion.Euler(0f, 18f, 0f));
        Shrink("A8_设备柜", new Vector3(0.95f, 0.7f, 1.15f), new Vector3(12.1f, 0.35f, 2.1f), Quaternion.Euler(0f, -24f, 8f));
        Shrink("A10_藏身柜", new Vector3(1.15f, 0.95f, 0.85f), new Vector3(11.5f, 0.48f, 7.3f), Quaternion.Euler(0f, 32f, 0f));
        Shrink("A12_破损隔板", new Vector3(1.35f, 0.7f, 0.55f), new Vector3(7.4f, 0.35f, 5.9f), Quaternion.Euler(0f, -16f, 12f));

        var table = GameObject.Find("A4_工具桌");
        if (table != null)
        {
            table.transform.localPosition = new Vector3(10f, 0.375f, 3.1f);
            table.transform.localRotation = Quaternion.identity;
        }

        var crate = GameObject.Find("A9_可推储物箱");
        if (crate != null)
        {
            crate.transform.localPosition = new Vector3(12f, 0.55f, 10.8f);
            crate.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
        }
    }

    static void Shrink(string name, Vector3 scale, Vector3 position, Quaternion rotation)
    {
        var target = GameObject.Find(name);
        if (target == null)
            return;
        target.transform.localScale = scale;
        target.transform.localPosition = position;
        target.transform.localRotation = rotation;
    }

    static void ScatterBarricades()
    {
        var across = GameObject.Find("路障_横");
        if (across != null)
        {
            across.transform.localPosition = new Vector3(4.3f, 0.36f, 10f);
            across.transform.localRotation = Quaternion.Euler(0f, 23f, 4f);
            across.transform.localScale = new Vector3(2.3f, 0.68f, 0.72f);
        }

        var along = GameObject.Find("路障_纵");
        if (along != null)
        {
            along.transform.localPosition = new Vector3(5.4f, 0.3f, 12.55f);
            along.transform.localRotation = Quaternion.Euler(0f, -28f, 0f);
            along.transform.localScale = new Vector3(1.55f, 0.52f, 0.78f);
        }

        var narrow = GameObject.Find("路障_窄");
        if (narrow != null)
        {
            narrow.transform.localPosition = new Vector3(2.15f, 0.26f, 11.35f);
            narrow.transform.localRotation = Quaternion.Euler(0f, 34f, 6f);
            narrow.transform.localScale = new Vector3(0.95f, 0.42f, 1.15f);
        }
    }

    static void PlaceFlashlightPuzzle(Transform room)
    {
        var flashlight = GameObject.Find("A4_手电筒");
        if (flashlight != null)
        {
            flashlight.transform.localPosition = new Vector3(9f, 0.82f, 3.4f);
            flashlight.transform.localRotation = Quaternion.Euler(0f, 40f, 90f);
            var flashCollider = flashlight.GetComponent<BoxCollider>();
            if (flashCollider != null)
            {
                Vector3 scale = flashlight.transform.lossyScale;
                flashCollider.size = new Vector3(
                    0.72f / Mathf.Max(0.01f, Mathf.Abs(scale.x)),
                    0.5f / Mathf.Max(0.01f, Mathf.Abs(scale.y)),
                    0.72f / Mathf.Max(0.01f, Mathf.Abs(scale.z)));
            }
            EnsureGlow(flashlight);
        }

        var blocker = EnsureProp(room, "杂物_挡手电", PrimitiveType.Cube, new Vector3(15.15f, 0.42f, 1.55f), new Vector3(1.15f, 0.84f, 0.95f), CoverMaterial());
        blocker.transform.localRotation = Quaternion.Euler(0f, 16f, 0f);
        if (blocker.GetComponent<PushableCrate>() == null)
            blocker.AddComponent<PushableCrate>();

        var wood = EnsureProp(room, "木块_手电旁", PrimitiveType.Cube, new Vector3(16.55f, 0.55f, 2.35f), new Vector3(1.35f, 0.18f, 0.42f), CoverMaterial());
        wood.transform.localRotation = Quaternion.Euler(0f, -12f, 78f);
        if (wood.GetComponent<ToppleBoard>() == null)
            wood.AddComponent<ToppleBoard>();

        EnsureProp(room, "杂物_管1", PrimitiveType.Cylinder, new Vector3(5.2f, 0.18f, 1.6f), new Vector3(0.22f, 0.7f, 0.22f), StructureMaterial())
            .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        EnsureProp(room, "杂物_箱1", PrimitiveType.Cube, new Vector3(6.9f, 0.28f, 1.6f), new Vector3(0.7f, 0.55f, 0.55f), CoverMaterial())
            .transform.localRotation = Quaternion.Euler(0f, 27f, 0f);
        EnsureProp(room, "杂物_箱2", PrimitiveType.Cube, new Vector3(12.2f, 0.22f, 6.3f), new Vector3(0.55f, 0.44f, 0.48f), CoverMaterial())
            .transform.localRotation = Quaternion.Euler(0f, -33f, 0f);
        EnsureProp(room, "杂物_木堆", PrimitiveType.Cube, new Vector3(2.2f, 0.2f, 8.4f), new Vector3(1.1f, 0.28f, 0.7f), CoverMaterial())
            .transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
        EnsureProp(room, "杂物_管2", PrimitiveType.Cylinder, new Vector3(9.6f, 0.16f, 8.7f), new Vector3(0.18f, 0.85f, 0.18f), StructureMaterial())
            .transform.localRotation = Quaternion.Euler(12f, 40f, 90f);
        EnsureProp(room, "杂物_箱3", PrimitiveType.Cube, new Vector3(7.3f, 0.26f, 11.8f), new Vector3(0.82f, 0.5f, 0.64f), CoverMaterial())
            .transform.localRotation = Quaternion.Euler(0f, -19f, 0f);
        EnsureProp(room, "杂物_箱4", PrimitiveType.Cube, new Vector3(16.8f, 0.24f, 12.9f), new Vector3(0.7f, 0.46f, 0.58f), CoverMaterial())
            .transform.localRotation = Quaternion.Euler(0f, 31f, 5f);
        EnsureProp(room, "杂物_木堆2", PrimitiveType.Cube, new Vector3(3.6f, 0.18f, 13.4f), new Vector3(1.2f, 0.26f, 0.62f), CoverMaterial())
            .transform.localRotation = Quaternion.Euler(0f, -21f, 0f);
        var debris = EnsureProp(room, "木块_路口", PrimitiveType.Cube, new Vector3(8.8f, 0.7f, 9.4f), new Vector3(1.5f, 0.16f, 0.38f), CoverMaterial());
        debris.transform.localRotation = Quaternion.Euler(8f, 24f, 72f);
        if (debris.GetComponent<ToppleBoard>() == null)
            debris.AddComponent<ToppleBoard>();
    }

    static void EnsureGlow(GameObject flashlight)
    {
        var glow = flashlight.transform.Find("微光");
        if (glow == null)
        {
            var lightObject = new GameObject("微光");
            lightObject.transform.SetParent(flashlight.transform, false);
            glow = lightObject.transform;
        }
        var light = glow.GetComponent<Light>();
        if (light == null)
            light = glow.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.86f, 0.55f);
        light.range = 2.4f;
        light.intensity = 1.6f;
        light.shadows = LightShadows.None;
    }

    static void ShowPressurePlate()
    {
        var pad = GameObject.Find("T2_推箱落点");
        if (pad == null)
            return;
        var renderer = pad.GetComponent<MeshRenderer>();
        if (renderer != null)
            renderer.enabled = true;
        pad.transform.localScale = new Vector3(2.1f, 0.08f, 1.8f);
        pad.transform.localPosition = new Vector3(10.9f, 0.05f, 14.3f);
        var socket = pad.GetComponent<CrateSocket>();
        if (socket == null)
            socket = pad.AddComponent<CrateSocket>();
        socket.radius = 0.95f;
        if (pad.GetComponent<PressurePlate>() == null)
            pad.AddComponent<PressurePlate>();
        var collider = pad.GetComponent<BoxCollider>();
        if (collider == null)
            collider = pad.AddComponent<BoxCollider>();
        collider.isTrigger = false;
        collider.size = Vector3.one;
        collider.center = Vector3.zero;
    }

    static void EnsureBeats()
    {
        var guidance = GameObject.Find("R01Guidance");
        if (guidance == null)
            guidance = new GameObject("R01Guidance");
        if (guidance.GetComponent<OpeningBeat>() == null)
            guidance.AddComponent<OpeningBeat>();
    }

    static void EnsureRegionHint()
    {
        var hint = GameObject.Find("区域提示_R02");
        if (hint == null)
        {
            hint = new GameObject("区域提示_R02");
            hint.transform.position = new Vector3(9.2f, 1f, 1.4f);
            var box = hint.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(3.2f, 2.2f, 2.4f);
        }
        if (hint.GetComponent<RegionHint>() == null)
            hint.AddComponent<RegionHint>();
    }

    static GameObject EnsureProp(Transform room, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var existing = GameObject.Find(name);
        if (existing != null)
            return existing;
        var prop = GameObject.CreatePrimitive(type);
        prop.name = name;
        prop.transform.SetParent(room, false);
        prop.transform.localPosition = position;
        prop.transform.localScale = scale;
        var renderer = prop.GetComponent<MeshRenderer>();
        if (renderer != null && material != null)
            renderer.sharedMaterial = material;
        return prop;
    }

    static Material CoverMaterial()
    {
        var source = GameObject.Find("A7_设备柜") ?? GameObject.Find("路障_横");
        var renderer = source != null ? source.GetComponent<MeshRenderer>() : null;
        return renderer != null ? renderer.sharedMaterial : null;
    }

    static Material StructureMaterial()
    {
        var source = GameObject.Find("A11_左侧柱");
        var renderer = source != null ? source.GetComponent<MeshRenderer>() : null;
        return renderer != null ? renderer.sharedMaterial : CoverMaterial();
    }
}
