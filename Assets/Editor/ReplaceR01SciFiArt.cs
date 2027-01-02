using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 按 Color 场景里 R01 白盒的位置和尺寸，换成 Sci-Fi Laboratory 的模块和道具。
/// 白盒物体名字、碰撞和交互脚本都保留，只关掉原来的方块渲染。
/// </summary>
[InitializeOnLoad]
static class ReplaceR01SciFiArt
{
    const string ScenePath = "Assets/Scenes/Color.unity";
    const string PrefabRoot = "Assets/Leartes Studios/Sci-Fi Laboratory/HDRP/Art/Prefabs/";
    const string ArtRootName = "R01_SciFiArt";
    static string MarkerPath =>
        Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "r01-scifi-art-v4.txt");

    static bool done;

    static ReplaceR01SciFiArt()
    {
        EditorApplication.update += Run;
    }

    static void Run()
    {
        if (done || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            return;
        if (File.Exists(MarkerPath) && GameObject.Find(ArtRootName) != null)
        {
            done = true;
            EditorApplication.update -= Run;
            return;
        }

        done = true;
        EditorApplication.update -= Run;
        if (Apply())
        {
            File.WriteAllText(MarkerPath, "v4");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("R01 已按 Color 白盒位置换成 Sci-Fi Laboratory 美术素材。");
        }
    }

    [MenuItem("Tools/失联航线/用科幻实验室素材替换R01白盒")]
    public static void ApplyFromMenu()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogError("请先打开 Color 场景。");
            return;
        }
        if (Apply())
        {
            File.WriteAllText(MarkerPath, "v4");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    public static bool Apply()
    {
        var room = GameObject.Find("R01_休眠舱");
        if (room == null)
        {
            Debug.LogError("ReplaceR01SciFiArt: 找不到 R01_休眠舱。");
            return false;
        }

        var existing = room.transform.Find(ArtRootName);
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        ClearHostedArt(room.transform);

        var artRoot = new GameObject(ArtRootName).transform;
        artRoot.SetParent(room.transform, false);

        BuildArchitecture(room.transform, artRoot);
        DressWhiteboxProps(room.transform);
        HideDecorWhitebox(room.transform);
        PlaceDressing(room.transform, artRoot);
        return true;
    }

    static void BuildArchitecture(Transform room, Transform artRoot)
    {
        HideNamed(room, "地面");
        HideNamed(room, "顶棚");
        HideWalls(room);

        TileFloor(room, artRoot);
        TileWallX(room, artRoot, 0f, 18f, 0.02f, 0f, 3f);
        TileWallX(room, artRoot, 0f, 7.6f, 15.98f, 180f, 3f);
        TileWallX(room, artRoot, 8.8f, 18f, 15.98f, 180f, 3f);
        PlaceNative(artRoot, "SM_Door_module_02", new Vector3(8.2f, 0f, 15.85f), Quaternion.Euler(0f, 90f, 0f),
            new Vector3(0.5f, 0.72f, 0.5f));
        PlaceNative(artRoot, "SM_Wall_module_08", new Vector3(7.6f, 2.2f, 15.85f), Quaternion.Euler(0f, 180f, 0f),
            new Vector3(0.6f, 0.25f, 1f));

        TileWallZ(room, artRoot, 0f, 16f, 0.02f, 90f, 3f);
        TileWallZ(room, artRoot, 0f, 3.4f, 17.98f, -90f, 3f);
        TileWallZ(room, artRoot, 5.6f, 16f, 17.98f, -90f, 3f);
        PlaceNative(artRoot, "SM_Window_module_01", new Vector3(17.85f, 0f, 3.4f), Quaternion.Euler(0f, -90f, 0f),
            new Vector3(1f, 0.94f, 0.88f));

        PlaceLamps(artRoot);
        PlaceWallPipes(artRoot);
    }

    static void DressWhiteboxProps(Transform room)
    {
        Attach(room, "门_D1", "SM_Door_module_01", true, true, Quaternion.identity);
        Attach(room, "A1_休眠床A_出生点", "SM_table_02", true, true, Quaternion.Euler(0f, 90f, 0f));
        Attach(room, "A2_休眠床B", "SM_table_02", true, true, Quaternion.Euler(0f, 90f, 0f));
        Attach(room, "A3_休眠床C", "SM_table_02", true, true, Quaternion.Euler(0f, 90f, 0f));
        Attach(room, "A7_设备柜", "SM_Lab_Prop_01", true, true, Quaternion.Euler(0f, 180f, 0f));
        Attach(room, "A8_设备柜", "SM_fridge", true, true, Quaternion.Euler(0f, 180f, 0f));
        Attach(room, "A12_破损隔板", "SM_Metal_construction_01", true, false, Quaternion.Euler(0f, 90f, 0f));
        Attach(room, "A10_藏身柜", "SM_fridge", true, true, Quaternion.Euler(0f, 90f, 0f));
        Attach(room, "A4_工具桌", "SM_table_01", true, true, Quaternion.Euler(0f, 90f, 0f));
        Attach(room, "A5_休眠终端", "SM_computer_small", true, true, Quaternion.Euler(0f, 180f, 0f));
        Attach(room, "A9_可推储物箱", "SM_Box", true, true, Quaternion.identity);
        Attach(room, "A6_墙面飞船示意图", "SM_marker_board", true, false, Quaternion.Euler(0f, -90f, 0f));
        Attach(room, "A4_手电筒", "SM_Lamp_04", true, false, HostLocalRotation(room, "A4_手电筒"));
        TileHost(room, "路障_横", "SM_Wall_module_04", true);
        TileHost(room, "路障_纵", "SM_fence", false);
        Attach(room, "路障_窄", "SM_Metal_construction_02", true, true, Quaternion.identity);
        Attach(room, "T2_推箱落点", "SM_Platform_module_04", true, false, Quaternion.identity);
        Attach(room, "A11_低矮检修通道_梁", "SM_Wall_module_04", true, false, Quaternion.identity);
        Attach(room, "A11_左侧柱", "SM_pillar_01", true, true, Quaternion.identity);
        Attach(room, "A11_右侧柱", "SM_pillar_01", true, true, Quaternion.identity);
        Attach(room, "木板1", "SM_fence", true, false, Quaternion.Euler(0f, 90f, 0f));
        Attach(room, "木板2", "SM_fence", true, false, Quaternion.identity);
        Attach(room, "R01_配电箱", "SM_electronic_sheet", true, true, Quaternion.Euler(0f, 90f, 0f));
        Attach(room, "R01_照明总闸", "SM_computer_case", true, false, Quaternion.Euler(0f, 90f, 0f));
        Attach(room, "杂物_挡手电", "SM_Box", true, true, Quaternion.identity);
        Attach(room, "杂物_箱1", "SM_Box", true, true, Quaternion.identity);
        Attach(room, "杂物_箱2", "SM_Box", true, true, Quaternion.identity);
        Attach(room, "杂物_箱3", "SM_Box", true, true, Quaternion.identity);
        Attach(room, "杂物_箱4", "SM_Box", true, true, Quaternion.identity);
        Attach(room, "杂物_管1", "SM_Pipe_module_06", true, false, HostLocalRotation(room, "杂物_管1"));
        Attach(room, "杂物_管2", "SM_Pipe_module_06", true, false, HostLocalRotation(room, "杂物_管2"));
        Attach(room, "杂物_木堆", "SM_Box", true, true, Quaternion.identity);
        Attach(room, "杂物_木堆2", "SM_Box", true, true, Quaternion.identity);
        Attach(room, "木块_手电旁", "SM_Box", true, true, Quaternion.identity);
        Attach(room, "木块_路口", "SM_Box", true, true, Quaternion.identity);

        HideNamed(room, "S_出生点");
        HideNamed(room, "东墙观察窗_玻璃");
        HideNamed(room, "墙_东墙观察窗_窗台");
        HideNamed(room, "墙_东墙观察窗");
        HideNamed(room, "墙_D1_休眠舱门→R02");
    }

    static void HideDecorWhitebox(Transform room)
    {
        foreach (Transform child in room)
        {
            string n = child.name;
            if (n.StartsWith("电缆_") || n.StartsWith("滑轨_") || n.StartsWith("柜面_") || n.StartsWith("警戒_")
                || n.StartsWith("标_") || n.StartsWith("床挡_"))
                HideRenderer(child.gameObject);
        }
    }

    static void PlaceDressing(Transform room, Transform artRoot)
    {
        PlaceCableRun(artRoot);
        PlaceCabinetRow(artRoot);
        PlaceExtraCabinets(artRoot);
        PlaceBedsideProps(artRoot);
        PlaceTerminalDesk(artRoot);
    }

    static void TileFloor(Transform room, Transform artRoot)
    {
        var prefab = Load("SM_Floor_module_01");
        if (prefab == null)
            return;
        var floorRoot = NewGroup(artRoot, "Art_地面");
        // 模块 2m x 3m，房间 18 x 16。最后一行用 1m 的 Floor_module_04 补齐。
        var filler = Load("SM_Floor_module_04");
        for (int ix = 0; ix < 9; ix++)
        {
            for (int iz = 0; iz < 5; iz++)
            {
                var tile = Spawn(prefab, floorRoot);
                tile.transform.localPosition = new Vector3(ix * 2f, 0.001f, iz * 3f);
                tile.transform.localRotation = Quaternion.identity;
            }
            if (filler != null)
            {
                var edge = Spawn(filler, floorRoot);
                edge.transform.localPosition = new Vector3(ix * 2f, 0.001f, 15f);
                edge.transform.localRotation = Quaternion.identity;
                edge.transform.localScale = new Vector3(1f, 1f, 1f / 3f);
            }
        }
    }

    static void TileWallX(Transform room, Transform artRoot, float x0, float x1, float z, float yaw, float height)
    {
        var prefab = Load("SM_Wall_module_08");
        if (prefab == null)
            return;
        float yScale = height / 3.2f;
        float x = x0;
        int i = 0;
        while (x < x1 - 0.05f)
        {
            float width = Mathf.Min(2f, x1 - x);
            var wall = Spawn(prefab, artRoot);
            wall.name = "Art_墙X_" + z.ToString("0.00") + "_" + i;
            wall.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            wall.transform.localScale = new Vector3(width / 2f, yScale, 1f);
            if (Mathf.Abs(yaw) < 1f)
                wall.transform.localPosition = new Vector3(x, 0f, z);
            else
                wall.transform.localPosition = new Vector3(x + width, 0f, z);
            x += width;
            i++;
        }
    }

    static void TileWallZ(Transform room, Transform artRoot, float z0, float z1, float x, float yaw, float height)
    {
        var prefab = Load("SM_Wall_module_08");
        if (prefab == null)
            return;
        float yScale = height / 3.2f;
        float z = z0;
        int i = 0;
        while (z < z1 - 0.05f)
        {
            float width = Mathf.Min(2f, z1 - z);
            var wall = Spawn(prefab, artRoot);
            wall.name = "Art_墙Z_" + x.ToString("0.00") + "_" + i;
            wall.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            wall.transform.localScale = new Vector3(width / 2f, yScale, 1f);
            if (yaw > 0f)
                wall.transform.localPosition = new Vector3(x, 0f, z + width);
            else
                wall.transform.localPosition = new Vector3(x, 0f, z);
            z += width;
            i++;
        }
    }

    static void PlaceLamps(Transform artRoot)
    {
        var prefab = Load("SM_lamp_03");
        if (prefab == null)
            return;
        Vector3[] spots =
        {
            new Vector3(4.5f, 2.92f, 4f),
            new Vector3(9f, 2.92f, 4f),
            new Vector3(13.5f, 2.92f, 4f),
            new Vector3(4.5f, 2.92f, 10f),
            new Vector3(9f, 2.92f, 10f),
            new Vector3(13.5f, 2.92f, 10f),
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var lamp = Spawn(prefab, artRoot);
            lamp.name = "Art_顶灯_" + i;
            lamp.transform.localPosition = spots[i];
            lamp.transform.localRotation = Quaternion.identity;
        }
    }

    static void PlaceWallPipes(Transform artRoot)
    {
        PlaceNative(artRoot, "SM_Pipe_module_05", new Vector3(1.2f, 2.55f, 0.28f), Quaternion.identity, Vector3.one);
        PlaceNative(artRoot, "SM_Pipe_module_01", new Vector3(0.28f, 2.45f, 4f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
        PlaceNative(artRoot, "SM_Pipe_module_04", new Vector3(9.6f, 2.2f, 15.55f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);
    }

    static void PlaceCableRun(Transform artRoot)
    {
        PlaceNative(artRoot, "SM_cables", new Vector3(4.2f, 0.02f, 6.1f), Quaternion.identity, new Vector3(1.3f, 1f, 1f));
        PlaceNative(artRoot, "SM_Cable_piece_02", new Vector3(4.46f, 0.02f, 6.1f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1f, 1f, 3.8f));
        PlaceNative(artRoot, "SM_Cable_piece_02", new Vector3(1.0f, 0.02f, 10f), Quaternion.identity, new Vector3(3.5f, 1f, 1f));
        for (int i = 0; i < 6; i++)
        {
            float x = 5.2f + i * 1.07f;
            PlaceNative(artRoot, "SM_railing_03", new Vector3(x, 0.01f, 13.5f), Quaternion.identity, new Vector3(0.4f, 0.08f, 0.5f));
        }
    }

    static void PlaceCabinetRow(Transform artRoot)
    {
        PlaceNative(artRoot, "SM_Lab_Prop_04", new Vector3(7.05f, 0f, 2.15f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);
        PlaceNative(artRoot, "SM_Lab_Prop_04", new Vector3(8.42f, 0f, 2.15f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);
        PlaceNative(artRoot, "SM_fridge", new Vector3(11.36f, 0f, 2.2f), Quaternion.Euler(0f, 180f, 0f), new Vector3(1f, 0.72f, 1f));
        PlaceNative(artRoot, "SM_computer_monitor", new Vector3(13.45f, 1.15f, 3.7f), Quaternion.identity, Vector3.one);
        PlaceNative(artRoot, "SM_computer_monitor_2", new Vector3(15.75f, 1.15f, 3.7f), Quaternion.identity, Vector3.one);
    }

    static void PlaceExtraCabinets(Transform artRoot)
    {
        // 藏身柜和破损隔板体量比较长，再补两台设备把白盒长度填满。
        PlaceNative(artRoot, "SM_Lab_Prop_02", new Vector3(7.7f, 0f, 7.7f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
        PlaceNative(artRoot, "SM_Lab_Prop_02", new Vector3(7.7f, 0f, 10.8f), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
        PlaceNative(artRoot, "SM_Lab_Prop_01", new Vector3(10.5f, 0f, 7.6f), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
        PlaceNative(artRoot, "SM_fridge", new Vector3(11.36f, 0f, 2.3f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);
    }

    static void PlaceBedsideProps(Transform artRoot)
    {
        PlaceNative(artRoot, "SM_chair_02", new Vector3(3.3f, 0f, 2.0f), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
        PlaceNative(artRoot, "SM_Lab_Prop_04", new Vector3(1.4f, 0f, 3.15f), Quaternion.identity, new Vector3(0.8f, 0.8f, 0.8f));
    }

    static void PlaceTerminalDesk(Transform artRoot)
    {
        PlaceNative(artRoot, "SM_keyboard", new Vector3(13.7f, 1.22f, 7.55f), Quaternion.identity, Vector3.one);
        PlaceNative(artRoot, "SM_computer_monitor_1", new Vector3(13.7f, 1.28f, 8.15f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);
        PlaceNative(artRoot, "SM_chair_01", new Vector3(13.7f, 0f, 6.85f), Quaternion.identity, Vector3.one);
    }

    static void Attach(Transform room, string objectName, string prefabName, bool hideHost, bool sitOnFloor, Quaternion localRot)
    {
        var host = FindChild(room, objectName);
        if (host == null)
        {
            Debug.LogWarning("ReplaceR01SciFiArt: 找不到 " + objectName);
            return;
        }
        var prefab = Load(prefabName);
        if (prefab == null)
            return;
        if (hideHost)
            HideRenderer(host.gameObject);
        UnscaleHost(host);

        var vis = Spawn(prefab, host);
        vis.name = "Art_" + prefabName;
        vis.transform.localRotation = localRot;
        vis.transform.localScale = Vector3.one;
        vis.transform.localPosition = Vector3.zero;
        if (prefabName == "SM_Box")
            FitStretchToHost(vis.transform, host, sitOnFloor);
        else
            FitUniformToHost(vis.transform, host, sitOnFloor);
    }

    static void TileHost(Transform room, string objectName, string prefabName, bool alongX)
    {
        var host = FindChild(room, objectName);
        if (host == null)
        {
            Debug.LogWarning("ReplaceR01SciFiArt: 找不到 " + objectName);
            return;
        }
        var prefab = Load(prefabName);
        if (prefab == null)
            return;
        HideRenderer(host.gameObject);
        UnscaleHost(host);

        Bounds bounds = HostBounds(host);
        float length = alongX ? bounds.size.x : bounds.size.z;
        int count = Mathf.Max(1, Mathf.RoundToInt(length / 2f));
        float step = length / count;
        for (int i = 0; i < count; i++)
        {
            var vis = Spawn(prefab, host);
            vis.name = "Art_" + prefabName + "_" + i;
            vis.transform.localRotation = alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            vis.transform.localScale = Vector3.one;
            Vector3 world = alongX
                ? new Vector3(bounds.min.x + step * (i + 0.5f), bounds.min.y, bounds.center.z)
                : new Vector3(bounds.center.x, bounds.min.y, bounds.min.z + step * (i + 0.5f));
            vis.transform.position = world;
            FitUniformToSize(vis.transform, alongX ? new Vector3(step, bounds.size.y, Mathf.Max(0.2f, bounds.size.z)) : new Vector3(Mathf.Max(0.2f, bounds.size.x), bounds.size.y, step), true);
            Bounds art = RenderBounds(vis.transform);
            vis.transform.position += new Vector3(world.x - art.center.x, world.y - art.min.y, world.z - art.center.z);
        }
    }

    static void PlaceNative(Transform artRoot, string prefabName, Vector3 localPos, Quaternion localRot, Vector3 localScale)
    {
        var prefab = Load(prefabName);
        if (prefab == null)
            return;
        var vis = Spawn(prefab, artRoot);
        vis.name = "Art_" + prefabName;
        vis.transform.localPosition = localPos;
        vis.transform.localRotation = localRot;
        vis.transform.localScale = localScale;
    }

    static void FitUniformToHost(Transform vis, Transform host, bool sitOnFloor)
    {
        FitUniformToSize(vis, HostBounds(host).size, sitOnFloor);
        Bounds target = HostBounds(host);
        Bounds art = RenderBounds(vis);
        Vector3 delta = target.center - art.center;
        if (sitOnFloor)
            delta.y = target.min.y - art.min.y;
        vis.position += delta;
    }

    static void FitStretchToHost(Transform vis, Transform host, bool sitOnFloor)
    {
        Bounds target = HostBounds(host);
        Bounds art = RenderBounds(vis);
        if (art.size.x < 0.001f || art.size.y < 0.001f || art.size.z < 0.001f)
            return;
        Vector3 scale = vis.localScale;
        scale.x *= target.size.x / art.size.x;
        scale.y *= target.size.y / art.size.y;
        scale.z *= target.size.z / art.size.z;
        vis.localScale = scale;
        art = RenderBounds(vis);
        Vector3 delta = target.center - art.center;
        if (sitOnFloor)
            delta.y = target.min.y - art.min.y;
        vis.position += delta;
    }

    static void FitUniformToSize(Transform vis, Vector3 targetSize, bool sitOnFloor)
    {
        Bounds art = RenderBounds(vis);
        if (art.size.x < 0.001f || art.size.y < 0.001f || art.size.z < 0.001f)
            return;

        float minTarget = Mathf.Min(targetSize.x, Mathf.Min(targetSize.y, targetSize.z));
        bool ignoreThin = minTarget < 0.25f;

        float scale = float.PositiveInfinity;
        if (!ignoreThin || minTarget != targetSize.x)
            scale = Mathf.Min(scale, targetSize.x / art.size.x);
        if (!ignoreThin || minTarget != targetSize.y)
            scale = Mathf.Min(scale, targetSize.y / art.size.y);
        if (!ignoreThin || minTarget != targetSize.z)
            scale = Mathf.Min(scale, targetSize.z / art.size.z);
        if (float.IsInfinity(scale))
            scale = 1f;
        vis.localScale *= scale;
        if (!sitOnFloor)
            return;
        art = RenderBounds(vis);
        vis.position += new Vector3(0f, 0f, 0f);
    }

    static Quaternion HostLocalRotation(Transform room, string objectName)
    {
        var host = FindChild(room, objectName);
        return host != null ? host.localRotation : Quaternion.identity;
    }

    static Bounds HostBounds(Transform host)
    {
        var col = host.GetComponent<Collider>();
        if (col != null)
            return col.bounds;
        var renderer = host.GetComponent<Renderer>();
        if (renderer != null)
            return renderer.bounds;
        Vector3 size = Vector3.Scale(Vector3.one, host.lossyScale);
        return new Bounds(host.position, size);
    }

    static Bounds RenderBounds(Transform vis)
    {
        var renderers = vis.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(vis.position, Vector3.one * 0.1f);
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }

    static void UnscaleHost(Transform host)
    {
        Vector3 size = host.localScale;
        if (Mathf.Abs(size.x - 1f) < 0.001f && Mathf.Abs(size.y - 1f) < 0.001f && Mathf.Abs(size.z - 1f) < 0.001f)
            return;
        var box = host.GetComponent<BoxCollider>();
        host.localScale = Vector3.one;
        if (box != null)
        {
            box.size = Vector3.Scale(box.size, size);
            box.center = Vector3.Scale(box.center, size);
        }
    }

    static GameObject Spawn(GameObject prefab, Transform parent)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        StripPhysics(go);
        return go;
    }

    static void StripPhysics(GameObject go)
    {
        foreach (var col in go.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(col);
        foreach (var body in go.GetComponentsInChildren<Rigidbody>(true))
            Object.DestroyImmediate(body);
    }

    static void HideRenderer(GameObject go)
    {
        foreach (var renderer in go.GetComponents<Renderer>())
            renderer.enabled = false;
    }

    static void HideNamed(Transform room, string name)
    {
        var t = FindChild(room, name);
        if (t != null)
            HideRenderer(t.gameObject);
    }

    static void HideWalls(Transform room)
    {
        foreach (Transform child in room)
        {
            if (child.name.StartsWith("墙_"))
                HideRenderer(child.gameObject);
        }
    }

    static Transform FindChild(Transform room, string name)
    {
        foreach (Transform child in room)
        {
            if (child.name == name)
                return child;
        }
        return room.Find(name);
    }

    static Transform NewGroup(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static void ClearHostedArt(Transform room)
    {
        var toDelete = new List<GameObject>();
        foreach (Transform child in room)
        {
            foreach (Transform nested in child)
            {
                if (nested.name.StartsWith("Art_"))
                    toDelete.Add(nested.gameObject);
            }
        }
        foreach (var go in toDelete)
            Object.DestroyImmediate(go);
    }

    static GameObject Load(string prefabName)
    {
        string path = PrefabRoot + prefabName + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
            Debug.LogError("ReplaceR01SciFiArt: 找不到预制体 " + path);
        return prefab;
    }
}
