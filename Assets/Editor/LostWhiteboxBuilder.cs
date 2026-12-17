using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 按《失联航线》05 章 / 5.10 坐标表生成白盒。
/// 世界：R02 西北角为原点，X 东、Z 南、Y 上，1 unit = 1 m。
/// 各房间仍用自己的西北角本地坐标摆设备。房间之间按 5.1 邻接关系拼到世界里。
/// </summary>
public static class LostWhiteboxBuilder
{
    const string ScenePath = "Assets/Scenes/Whitebox_Lost.unity";
    public static string TutorialMarkerPath =>
        Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "r01-layout-v1.txt");
    public static bool TutorialLayoutReady => File.Exists(TutorialMarkerPath);
    const string MatFolder = "Assets/Whitebox/Materials";

    const float WallH = 3f;
    const float WallT = 0.3f;
    const float DoorH = 2.2f;

    // 房间西北角的世界坐标。除 R01 外尺寸与文档一致，只平移、不缩放。
    // R01 新手关加大到 18×16，南墙仍在世界 Z=0，南门世界 X 仍是 8.6，对齐 R02 北门。
    const float R01Width = 18f;
    const float R01Depth = 16f;
    static readonly Vector3 O01 = new Vector3(1f, 0f, -16f);
    static readonly Vector3 O02 = Vector3.zero;                  // 20 x 12 枢纽
    static readonly Vector3 O05 = new Vector3(-11f, 0f, -0.8f);  // 11 x 8，东侧接 R02 上西门
    static readonly Vector3 O03 = new Vector3(-18f, 0f, 7.2f);   // 18 x 10，东侧接 R02 下西门，并接 R07
    static readonly Vector3 O04 = new Vector3(20f, 0f, -2.8f);   // 18 x 10，西侧接 R02 上东门
    static readonly Vector3 O07 = new Vector3(0f, 0f, 12f);      // 18 x 11，北玻璃门对齐 R02 南墙
    static readonly Vector3 O06 = new Vector3(20f, 0f, 12f);     // 17 x 10，经东侧通道接 R02，西侧捷径接 R07
    static readonly Vector3 OLink = new Vector3(20f, 0f, 7.35f); // R02 下东门 → R06

    static Material wallMat, r01WallMat, floorBase, crawlMat, openMat, lockedMat, shortcutMat, windowMat, barricadeMat, doorSlabMat;
    static Material c01, c02, c03, c04, c05, c06, c07, cLink;
    static Material coverMat, interactMat, pushMat, bedMat, plateMat, structureMat, gateMat, machineMat, glassMat, markerMat;

    static readonly Color DoorOpen = new Color(0.78f, 0.84f, 0.9f);
    static readonly Color DoorLocked = new Color(0.95f, 0.75f, 0.15f);
    static readonly Color DoorShortcut = new Color(0.22f, 0.78f, 0.38f);
    static readonly Color DoorWindow = new Color(0.45f, 0.78f, 0.95f);

    [MenuItem("Tools/失联航线/搭建白盒", false, 1)]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        EnsureFolder("Assets/Whitebox");
        EnsureFolder(MatFolder);
        CreateMaterials();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            Object.DestroyImmediate(cam.gameObject);

        var light = Object.FindAnyObjectByType<Light>();
        if (light != null)
        {
            light.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            light.intensity = 1.15f;
            light.color = new Color(1f, 0.96f, 0.9f);
        }

        var root = new GameObject("Whitebox").transform;
        Box(root, "深空地面", new Vector3(10f, -0.35f, 8f), new Vector3(90f, 0.3f, 70f), floorBase, true);

        BuildR01(root);
        BuildR02(root);
        BuildR03(root);
        BuildR04(root);
        BuildR05(root);
        BuildR06(root);
        BuildR07(root);
        BuildLink(root);
        BuildBridge(root);
        BuildPlayer();

        Label(root, "轴向", "东 +X\n南 +Z\n北 -Z\nR02 西北角 = 世界原点", new Vector3(-1.2f, 0.06f, -1.2f), 0.22f, Color.white, true);

        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
        foreach (var existing in EditorBuildSettings.scenes)
        {
            if (existing.path != ScenePath)
                list.Add(existing);
        }
        EditorBuildSettings.scenes = list.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("LostWhitebox built → " + ScenePath);
    }

    [InitializeOnLoadMethod]
    static void AutoBuild()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                AutoBuild();
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (File.Exists(Path.Combine(Application.dataPath, "Scenes/Whitebox_Lost.unity")))
                return;
            Build();
        };
    }

    [MenuItem("Tools/失联航线/重做新手教学关", false, 2)]
    public static void RebuildTutorialRoom()
    {
        WireR01Interactions.Busy = true;
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("播放中不能重做新手关。");
                return;
            }
            var scene = EditorSceneManager.OpenScene(ScenePath);
            CreateMaterials();
            var roomObject = GameObject.Find("R01_休眠舱");
            if (roomObject == null)
            {
                Debug.LogError("找不到 R01_休眠舱。");
                return;
            }
            var room = roomObject.transform;
            for (int i = room.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(room.GetChild(i).gameObject);
            room.position = O01;
            room.localScale = Vector3.one;
            PopulateR01(room);

            var player = GameObject.Find("PlayerCapsule");
            if (player != null)
            {
                player.transform.position = O01 + new Vector3(4.8f, 0.13f, 4.2f);
                player.transform.rotation = Quaternion.Euler(0f, 70f, 0f);
            }
            else
                Debug.LogError("找不到 PlayerCapsule，出生点没有移动。");

            var camera = GameObject.Find("PlayerFollowCamera");
            if (camera != null)
                camera.transform.position = O01 + new Vector3(4.8f, 1.6f, 4.2f);

            WireR01Interactions.Ensure();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(TutorialMarkerPath, "18x16");
            Debug.Log("R01 新手关已重做：18×16，物件拉开，南门仍对齐 R02。");
        }
        finally
        {
            WireR01Interactions.Busy = false;
        }
    }

    static void BuildR01(Transform root)
    {
        var roomObject = new GameObject("R01_休眠舱");
        roomObject.transform.SetParent(root, false);
        roomObject.transform.position = O01;
        PopulateR01(roomObject.transform);
    }

    static void PopulateR01(Transform room)
    {
        var savedWall = wallMat;
        wallMat = r01WallMat;

        Box(room, "地面", new Vector3(R01Width * 0.5f, -0.1f, R01Depth * 0.5f), new Vector3(R01Width, 0.2f, R01Depth), c01, true);
        Box(room, "顶棚", new Vector3(R01Width * 0.5f, 3.12f, R01Depth * 0.5f), new Vector3(R01Width - 0.4f, 0.22f, R01Depth - 0.4f), r01WallMat, false);
        Walls(room, R01Width, R01Depth, new List<Hole>
        {
            new Hole('S', 7.6f, 1.2f, 0f, DoorH, DoorOpen, "D1_休眠舱门→R02", false),
            new Hole('E', 3.4f, 2.2f, 1.15f, 2.25f, DoorWindow, "东墙观察窗", true),
        });
        // 门板堵住南门。推箱到位后沿墙滑开。
        Box(room, "门_D1", new Vector3(8.2f, 1.08f, 15.85f), new Vector3(1.12f, 2.16f, 0.28f), doorSlabMat, true);

        Props(room, new[]
        {
            B("A1_休眠床A_出生点", 2.8f, 0.33f, 2.0f, 2.4f, 0.65f, 1.7f, MatId.Bed),
            B("A2_休眠床B", 7.6f, 0.33f, 2.2f, 2.4f, 0.65f, 1.7f, MatId.Bed),
            B("A3_休眠床C", 2.7f, 0.33f, 6.3f, 2.4f, 0.65f, 1.7f, MatId.Bed),
            B("A7_设备柜", 9.4f, 0.9f, 6.6f, 1.4f, 1.8f, 1.4f, MatId.Cover),
            B("A8_设备柜", 11.4f, 0.9f, 3.4f, 1.2f, 1.8f, 1.4f, MatId.Cover),
            B("A12_破损隔板", 8.2f, 0.75f, 4.4f, 1.6f, 1.5f, 1.2f, MatId.Cover),
            B("A10_藏身柜", 12.2f, 1.0f, 8.0f, 1.5f, 2.0f, 1.5f, MatId.Cover),
            B("A4_工具桌", 14.8f, 0.38f, 2.4f, 2.6f, 0.75f, 1.1f, MatId.Interact),
            B("A5_休眠终端", 15.6f, 0.65f, 8.0f, 1.8f, 1.3f, 1.4f, MatId.Terminal),
            B("A9_可推储物箱", 5.6f, 0.55f, 8.6f, 1.5f, 1.1f, 1.2f, MatId.Push),
        });
        Box(room, "A6_墙面飞船示意图", new Vector3(17.62f, 1.55f, 7.5f), new Vector3(0.12f, 1.25f, 1.6f), interactMat, true);
        Box(room, "A4_手电筒", new Vector3(14.2f, 0.86f, 2.4f), new Vector3(0.12f, 0.12f, 0.38f), pushMat, false);

        // 横墙只在西侧留口，纵墙再把回路挡到南边，西侧还有一块窄路障。
        Box(room, "路障_横", new Vector3(10.575f, 0.62f, 10.75f), new Vector3(14.25f, 1.24f, 0.42f), barricadeMat, true);
        Box(room, "路障_纵", new Vector3(3.66f, 0.62f, 12.15f), new Vector3(0.42f, 1.24f, 2.8f), barricadeMat, true);
        Box(room, "路障_窄", new Vector3(0.85f, 0.62f, 12.35f), new Vector3(1.1f, 1.24f, 0.45f), barricadeMat, true);
        Box(room, "T2_推箱落点", new Vector3(8.2f, 0.04f, 14.45f), new Vector3(2.1f, 0.05f, 1.8f), plateMat, false);

        Box(room, "A11_低矮检修通道_梁", new Vector3(14.6f, 2.1f, 5.2f), new Vector3(5.4f, 1.8f, 0.28f), crawlMat, true);
        Box(room, "A11_左侧柱", new Vector3(11.9f, 1.5f, 5.2f), new Vector3(0.18f, 3f, 0.28f), structureMat, true);
        Box(room, "A11_右侧柱", new Vector3(17.3f, 1.5f, 5.2f), new Vector3(0.18f, 3f, 0.28f), structureMat, true);

        Box(room, "S_出生点", new Vector3(4.8f, 0.03f, 4.2f), new Vector3(0.7f, 0.05f, 0.7f), markerMat, false);
        Label(room, "标_S", "S 出生点", new Vector3(4.8f, 0.08f, 4.75f), 0.16f, new Color(0.5f, 1f, 0.6f), true);
        Label(room, "标_T1", "T1 净高 1.2m\nCtrl 蹲伏", new Vector3(14.6f, 0.08f, 5.85f), 0.16f, new Color(1f, 0.55f, 0.45f), true);
        Label(room, "标_T2", "黄箱绕开路障\n推到南门绿标", new Vector3(5.6f, 1.25f, 8.6f), 0.14f, DoorLocked, false);
        Label(room, "标_T2b", "推到这里\n门会打开", new Vector3(8.2f, 0.12f, 14.45f), 0.16f, new Color(0.25f, 0.85f, 0.42f), true);
        Label(room, "标_T3", "T3 拾取手电筒", new Vector3(14.8f, 1.3f, 2.4f), 0.13f, DoorWindow, false);
        Label(room, "标_A10", "A10 藏身柜", new Vector3(12.2f, 2.15f, 8.0f), 0.13f, Color.white, false);

        wallMat = savedWall;
    }

    static void BuildR02(Transform root)
    {
        var room = Room(root, "R02_中央生活区", O02, 20f, 12f, c02);
        Walls(room, 20f, 12f, new List<Hole>
        {
            new Hole('N', 8.6f, 1.2f, 0f, DoorH, DoorOpen, "D_北→R01", false),
            new Hole('W', 2.4f, 1.2f, 0f, DoorH, DoorOpen, "D_西上→R05", false),
            new Hole('W', 7.4f, 1.2f, 0f, DoorH, DoorOpen, "D_西下→R03", false),
            new Hole('E', 2.4f, 1.2f, 0f, DoorH, DoorOpen, "D_东上→R04", false),
            new Hole('E', 7.4f, 1.2f, 0f, DoorH, DoorLocked, "D_东下→R06_锁定", false),
            new Hole('S', 8.6f, 1.2f, 0f, DoorH, DoorLocked, "玻璃门→R07_锁定", true),
        });
        Props(room, new[]
        {
            B("A1_中央配重分配台", 10.00f, 0.50f, 5.70f, 7.20f, 1.00f, 3.60f, MatId.Machine),
            B("P1_R03回路", 7.60f, 0.07f, 4.75f, 1.40f, 0.12f, 0.90f, MatId.Plate),
            B("P2_R04回路", 12.40f, 0.07f, 4.75f, 1.40f, 0.12f, 0.90f, MatId.Plate),
            B("P3_R06预留", 7.60f, 0.07f, 6.35f, 1.40f, 0.12f, 0.90f, MatId.Plate),
            B("P4_R07预留", 12.40f, 0.07f, 6.35f, 1.40f, 0.12f, 0.90f, MatId.Plate),
            B("刻度盘", 10.80f, 0.55f, 6.50f, 1.60f, 1.10f, 1.60f, MatId.Terminal),
            B("A2_配重块1", 7.85f, 0.50f, 9.05f, 1.70f, 1.00f, 1.30f, MatId.Push),
            B("A3_配重块2", 12.15f, 0.50f, 9.05f, 1.70f, 1.00f, 1.30f, MatId.Push),
            B("A4_设备柜", 2.00f, 0.90f, 2.00f, 1.60f, 1.80f, 1.60f, MatId.Cover),
            B("A5_设备柜", 18.00f, 0.90f, 2.00f, 1.60f, 1.80f, 1.60f, MatId.Cover),
            B("A6_结构立柱", 1.70f, 1.50f, 6.10f, 1.00f, 3.00f, 1.00f, MatId.Structure),
            B("A7_结构立柱", 18.30f, 1.50f, 6.10f, 1.00f, 3.00f, 1.00f, MatId.Structure),
            B("A8_藏身柜1", 5.35f, 1.00f, 9.25f, 1.50f, 2.00f, 1.50f, MatId.Cover),
            B("A9_藏身柜2", 14.65f, 1.00f, 9.25f, 1.50f, 2.00f, 1.50f, MatId.Cover),
            B("A10_状态面板", 2.15f, 0.70f, 10.30f, 1.90f, 1.40f, 1.00f, MatId.Terminal),
            B("A11_逃生标识", 17.85f, 0.06f, 10.30f, 1.90f, 0.08f, 1.00f, MatId.Terminal),
        });
    }

    static void BuildR03(Transform root)
    {
        var room = Room(root, "R03_仓储维修室", O03, 18f, 10f, c03);
        Walls(room, 18f, 10f, new List<Hole>
        {
            new Hole('E', 0.15f, 1.35f, 0f, DoorH, DoorOpen, "D_东→R02", false),
            new Hole('E', 7.4f, 1.2f, 0f, DoorH, DoorShortcut, "捷径→R07", false),
        });
        Props(room, new[]
        {
            B("A1_大型货架", 2.10f, 1.10f, 1.95f, 2.40f, 2.20f, 2.30f, MatId.Cover),
            B("A2_大型货架", 2.10f, 1.10f, 4.65f, 2.40f, 2.20f, 2.30f, MatId.Cover),
            B("A3_大型货架", 5.00f, 1.10f, 1.95f, 2.40f, 2.20f, 2.30f, MatId.Cover),
            B("A4_大型货架", 5.00f, 1.10f, 4.65f, 2.40f, 2.20f, 2.30f, MatId.Cover),
            B("A5_备用零件柜", 11.50f, 0.95f, 1.90f, 2.20f, 1.90f, 1.80f, MatId.Interact),
            B("A6_工具柜", 14.50f, 0.95f, 1.90f, 2.20f, 1.90f, 1.80f, MatId.Interact),
            B("A7_配重拖车", 11.50f, 0.45f, 4.30f, 2.20f, 0.90f, 1.60f, MatId.Push),
            B("A8_P1指示灯", 14.50f, 0.65f, 4.30f, 2.20f, 1.30f, 1.60f, MatId.Terminal),
            B("A9_可推货架", 2.20f, 1.00f, 7.80f, 2.60f, 2.00f, 1.60f, MatId.Push),
            B("A10_维修终端", 7.30f, 0.65f, 7.80f, 2.20f, 1.30f, 1.60f, MatId.Terminal),
            B("A11_藏身柜", 14.90f, 1.00f, 7.90f, 2.00f, 2.00f, 1.80f, MatId.Cover),
        });
        // 闸门只占位，不挡路，方便先走通总图
        Box(room, "闸门A_滑轨", new Vector3(8.6f, 0.04f, 5.0f), new Vector3(0.35f, 0.06f, 9.2f), gateMat, false);
        Box(room, "闸门A_关闭位", new Vector3(8.6f, 1.35f, 6.4f), new Vector3(0.18f, 2.6f, 4.6f), gateMat, false);
    }

    static void BuildR04(Transform root)
    {
        var room = Room(root, "R04_动力室", O04, 18f, 10f, c04);
        // 功能门对齐 R02 东上侧门（世界 Z 2.4），本地 Z = 2.4 - (-2.8) = 5.2
        Walls(room, 18f, 10f, new List<Hole>
        {
            new Hole('W', 5.2f, 1.2f, 0f, DoorH, DoorOpen, "D_西→R02", false),
            new Hole('N', 8.6f, 1.2f, 0f, DoorH, DoorOpen, "D_北_怪物来向", false),
            new Hole('E', 4.0f, 1.2f, 0f, DoorH, DoorOpen, "D_东_怪物来向", false),
        });
        Props(room, new[]
        {
            B("A1_应急发电机", 5.80f, 1.20f, 3.90f, 4.40f, 2.40f, 3.40f, MatId.Machine),
            B("A5_冷却管道", 1.90f, 1.10f, 1.70f, 2.00f, 2.20f, 1.80f, MatId.Structure),
            B("A6_冷却管道", 1.90f, 1.10f, 4.10f, 2.00f, 2.20f, 1.80f, MatId.Structure),
            B("A7_结构立柱", 1.90f, 1.50f, 6.80f, 2.00f, 3.00f, 1.60f, MatId.Structure),
            B("A10_P2指示灯", 10.00f, 0.65f, 1.70f, 2.00f, 1.30f, 1.80f, MatId.Terminal),
            B("A2_配电箱", 14.50f, 0.95f, 1.90f, 2.60f, 1.90f, 1.80f, MatId.Interact),
            B("A3_动力控制台", 14.50f, 0.60f, 4.30f, 2.60f, 1.20f, 1.80f, MatId.Terminal),
            B("A4_维修记录终端", 14.50f, 0.60f, 6.70f, 2.60f, 1.20f, 1.80f, MatId.Terminal),
            B("A8_重型电池组", 4.80f, 0.65f, 7.30f, 2.40f, 1.30f, 1.80f, MatId.Push),
            B("A9_藏身柜", 7.40f, 1.00f, 7.30f, 2.00f, 2.00f, 1.80f, MatId.Cover),
        });
        Box(room, "闸门B_滑轨", new Vector3(12.2f, 0.04f, 5.0f), new Vector3(0.35f, 0.06f, 9.2f), gateMat, false);
        Box(room, "闸门B_关闭位", new Vector3(12.2f, 1.35f, 6.3f), new Vector3(0.18f, 2.6f, 4.8f), gateMat, false);
    }

    static void BuildR05(Transform root)
    {
        var room = Room(root, "R05_安全屋", O05, 11f, 8f, c05);
        Walls(room, 11f, 8f, new List<Hole>
        {
            new Hole('E', 3.2f, 1.2f, 0f, DoorH, DoorOpen, "隔离门→R02", false),
        });
        Props(room, new[]
        {
            B("A1_存档终端", 2.00f, 0.65f, 1.60f, 2.40f, 1.30f, 1.60f, MatId.Terminal),
            B("A2_任务终端", 2.00f, 0.65f, 3.80f, 2.40f, 1.30f, 1.60f, MatId.Terminal),
            B("A3_储物柜", 2.00f, 0.95f, 6.00f, 2.40f, 1.90f, 1.60f, MatId.Cover),
            B("A4_补给柜", 6.20f, 0.95f, 6.00f, 2.40f, 1.90f, 1.60f, MatId.Interact),
            B("A5_门禁状态屏", 9.10f, 0.65f, 1.70f, 2.20f, 1.30f, 1.80f, MatId.Terminal),
            B("A6_休整座椅", 9.10f, 0.25f, 4.20f, 2.20f, 0.50f, 2.00f, MatId.Bed),
            B("A7_观察窗框", 6.00f, 0.60f, 3.70f, 3.60f, 1.20f, 0.12f, MatId.Terminal),
        });
        GlassPane(room, "A7_观察玻璃", new Vector3(6.00f, 1.55f, 3.70f), new Vector3(2.4f, 1.0f, 0.05f));
    }

    static void BuildR06(Transform root)
    {
        var room = Room(root, "R06_主控室", O06, 17f, 10f, c06);
        Walls(room, 17f, 10f, new List<Hole>
        {
            new Hole('N', 0.2f, 3.5f, 0f, DoorH, DoorLocked, "D_北←R02通道_锁定", false),
            new Hole('W', 4.0f, 1.2f, 0f, DoorH, DoorShortcut, "捷径→R07", false),
        });
        Props(room, new[]
        {
            B("A1_弧形主控终端", 7.90f, 0.55f, 2.20f, 7.00f, 1.10f, 2.00f, MatId.Machine),
            B("A2_权限控制台QTE", 5.90f, 0.60f, 5.00f, 3.00f, 1.20f, 2.00f, MatId.Interact),
            B("A3_监控终端", 9.50f, 0.65f, 5.00f, 3.00f, 1.30f, 2.00f, MatId.Terminal),
            B("A4_航行日志", 13.50f, 0.50f, 5.00f, 3.00f, 1.00f, 2.00f, MatId.Terminal),
            B("A5_设备柜", 1.80f, 0.95f, 1.70f, 2.00f, 1.90f, 1.80f, MatId.Cover),
            B("A6_设备柜", 1.80f, 0.95f, 3.90f, 2.00f, 1.90f, 1.80f, MatId.Cover),
            B("A7_结构立柱", 1.80f, 1.50f, 6.90f, 2.00f, 3.00f, 1.80f, MatId.Structure),
            B("A8_操作台侧柜", 5.60f, 0.55f, 8.00f, 2.40f, 1.10f, 1.60f, MatId.Cover),
            B("A9_配电柜", 13.50f, 1.00f, 1.70f, 3.00f, 2.00f, 1.80f, MatId.Cover),
        });
    }

    static void BuildR07(Transform root)
    {
        var room = Room(root, "R07_逃生舱", O07, 18f, 11f, c07);
        Walls(room, 18f, 11f, new List<Hole>
        {
            new Hole('N', 8.6f, 1.2f, 0f, DoorH, DoorLocked, "玻璃隔离门←R02", true),
            new Hole('W', 2.6f, 1.2f, 0f, DoorH, DoorShortcut, "捷径←R03", false),
            new Hole('E', 4.0f, 1.2f, 0f, DoorH, DoorShortcut, "捷径→R06", false),
        });
        Props(room, new[]
        {
            B("A1_逃生装置", 9.00f, 1.50f, 4.60f, 6.80f, 3.00f, 4.40f, MatId.Machine),
            B("A2_逃生控制终端", 14.60f, 0.65f, 1.70f, 2.80f, 1.30f, 1.80f, MatId.Terminal),
            B("A3_内部发射控制台", 14.60f, 0.65f, 4.10f, 2.80f, 1.30f, 1.80f, MatId.Terminal),
            B("A4_设备柜", 1.80f, 0.95f, 1.70f, 2.00f, 1.90f, 1.80f, MatId.Cover),
            B("A5_设备柜", 1.80f, 0.95f, 4.10f, 2.00f, 1.90f, 1.80f, MatId.Cover),
            B("A6_设备柜", 1.80f, 0.95f, 6.50f, 2.00f, 1.90f, 1.80f, MatId.Cover),
            B("A7_结构立柱", 3.90f, 1.50f, 1.70f, 1.00f, 3.00f, 1.80f, MatId.Structure),
            B("A8_结构立柱", 12.50f, 1.50f, 7.50f, 1.00f, 3.00f, 1.80f, MatId.Structure),
            B("A9_可推发射架", 6.80f, 0.70f, 8.70f, 2.40f, 1.40f, 1.80f, MatId.Push),
        });
        // 环形绕行在逃生装置四周留白，装置本身就是掩体
    }

    static void BuildLink(Transform root)
    {
        var room = Room(root, "通道_R02至R06", OLink, 4f, 4.65f, cLink);
        Walls(room, 4f, 4.65f, new List<Hole>
        {
            new Hole('W', 0.05f, 1.25f, 0f, DoorH, DoorLocked, "→R02", false),
            new Hole('S', 0.15f, 3.6f, 0f, DoorH, DoorLocked, "→R06", false),
        });
    }

    static void BuildBridge(Transform root)
    {
        // R07 东墙 x=18 与 R06 西墙 x=20 之间，世界 Z 16.0–17.2
        var bridge = new GameObject("捷径_R07至R06").transform;
        bridge.SetParent(root, false);
        bridge.position = new Vector3(18f, 0f, 16f);
        Box(bridge, "地面", new Vector3(1.15f, -0.1f, 0.6f), new Vector3(2.6f, 0.2f, 1.5f), cLink, true);
        Box(bridge, "南墙", new Vector3(1.15f, 1.5f, 1.35f), new Vector3(2.6f, 3f, 0.2f), wallMat, true);
        Box(bridge, "北墙", new Vector3(1.15f, 1.5f, -0.15f), new Vector3(2.6f, 3f, 0.2f), wallMat, true);
        Box(bridge, "绿门楣", new Vector3(1.15f, 2.6f, 0.6f), new Vector3(2.6f, 0.8f, 1.15f), shortcutMat, true);
        Label(bridge, "标", "捷径 R07—R06", new Vector3(1.15f, 0.08f, 0.6f), 0.16f, DoorShortcut, true);
    }

    static void BuildPlayer()
    {
        var player = new GameObject("Player");
        player.transform.position = O01 + new Vector3(4.8f, 0.13f, 4.2f);
        player.transform.rotation = Quaternion.Euler(0f, 70f, 0f);
        var walker = player.AddComponent<WhiteboxWalker>();
        var bodyController = player.GetComponent<CharacterController>();
        bodyController.height = 1.7f;
        bodyController.radius = 0.28f;
        bodyController.center = new Vector3(0f, 0.85f, 0f);

        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "身体";
        body.transform.SetParent(player.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
        body.transform.localScale = new Vector3(0.5f, 0.85f, 0.5f);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.GetComponent<Renderer>().sharedMaterial = markerMat;

        var pivot = new GameObject("CameraPivot").transform;
        pivot.SetParent(player.transform, false);
        pivot.localPosition = new Vector3(0f, 1.55f, 0f);
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(pivot, false);
        camGo.transform.localPosition = Vector3.zero;
        camGo.transform.localRotation = Quaternion.identity;
        var camera = camGo.AddComponent<Camera>();
        camera.nearClipPlane = 0.12f;
        camera.fieldOfView = 60f;
        camGo.AddComponent<AudioListener>();
        walker.cameraPivot = pivot;
    }

    struct Hole
    {
        public char wall;
        public float start;
        public float width;
        public float bottom;
        public float top;
        public Color lintel;
        public string name;
        public bool glass;
        public Hole(char wall, float start, float width, float bottom, float top, Color lintel, string name, bool glass)
        {
            this.wall = wall;
            this.start = start;
            this.width = width;
            this.bottom = bottom;
            this.top = top;
            this.lintel = lintel;
            this.name = name;
            this.glass = glass;
        }
    }

    enum MatId { Cover, Interact, Push, Bed, Plate, Structure, Gate, Machine, Terminal }

    struct Block
    {
        public string name;
        public Vector3 center;
        public Vector3 size;
        public MatId mat;
    }

    static Block B(string name, float x, float y, float z, float w, float h, float d, MatId mat)
    {
        return new Block { name = name, center = new Vector3(x, y, z), size = new Vector3(w, h, d), mat = mat };
    }

    static Transform Room(Transform root, string name, Vector3 origin, float width, float depth, Material floor)
    {
        var room = new GameObject(name).transform;
        room.SetParent(root, false);
        room.position = origin;
        Box(room, "地面", new Vector3(width * 0.5f, -0.1f, depth * 0.5f), new Vector3(width, 0.2f, depth), floor, true);
        return room;
    }

    static void Walls(Transform room, float width, float depth, List<Hole> holes)
    {
        Edge(room, true, width, 0.15f, Filter(holes, 'N'), "N");
        Edge(room, true, width, depth - 0.15f, Filter(holes, 'S'), "S");
        Edge(room, false, depth, 0.15f, Filter(holes, 'W'), "W");
        Edge(room, false, depth, width - 0.15f, Filter(holes, 'E'), "E");
    }

    static List<Hole> Filter(List<Hole> holes, char wall)
    {
        var list = new List<Hole>();
        foreach (var hole in holes)
        {
            if (hole.wall == wall)
                list.Add(hole);
        }
        list.Sort((a, b) => a.start.CompareTo(b.start));
        return list;
    }

    static void Edge(Transform room, bool alongX, float length, float fixedCoord, List<Hole> holes, string wallName)
    {
        float cursor = 0f;
        foreach (var hole in holes)
        {
            float a = Mathf.Clamp(hole.start, 0f, length);
            float b = Mathf.Clamp(hole.start + hole.width, 0f, length);
            if (b <= a)
                continue;
            if (a > cursor + 0.04f)
                WallPiece(room, alongX, cursor, a, 0f, WallH, fixedCoord, wallMat, wallName);
            if (hole.bottom > 0.04f)
                WallPiece(room, alongX, a, b, 0f, hole.bottom, fixedCoord, wallMat, hole.name + "_窗台");
            if (hole.top < WallH - 0.04f)
                WallPiece(room, alongX, a, b, hole.top, WallH, fixedCoord, ResolveLintel(hole.lintel), hole.name);
            if (hole.glass)
            {
                float gy = (hole.bottom + hole.top) * 0.5f;
                float gh = hole.top - hole.bottom;
                if (alongX)
                    GlassPane(room, hole.name + "_玻璃", new Vector3((a + b) * 0.5f, gy, fixedCoord), new Vector3(b - a, gh, 0.05f));
                else
                    GlassPane(room, hole.name + "_玻璃", new Vector3(fixedCoord, gy, (a + b) * 0.5f), new Vector3(0.05f, gh, b - a));
            }
            cursor = Mathf.Max(cursor, b);
        }
        if (length > cursor + 0.04f)
            WallPiece(room, alongX, cursor, length, 0f, WallH, fixedCoord, wallMat, wallName);
    }

    static void WallPiece(Transform room, bool alongX, float from, float to, float y0, float y1, float fixedCoord, Material mat, string name)
    {
        float mid = (from + to) * 0.5f;
        float y = (y0 + y1) * 0.5f;
        var size = alongX
            ? new Vector3(to - from, y1 - y0, WallT)
            : new Vector3(WallT, y1 - y0, to - from);
        var center = alongX ? new Vector3(mid, y, fixedCoord) : new Vector3(fixedCoord, y, mid);
        Box(room, "墙_" + name, center, size, mat, true);
    }

    static void Props(Transform room, Block[] blocks)
    {
        foreach (var block in blocks)
        {
            bool solid = block.mat != MatId.Gate;
            Box(room, block.name, block.center, block.size, Mat(block.mat), solid);
        }
    }

    static Material Mat(MatId id)
    {
        switch (id)
        {
            case MatId.Cover: return coverMat;
            case MatId.Interact: return interactMat;
            case MatId.Push: return pushMat;
            case MatId.Bed: return bedMat;
            case MatId.Plate: return plateMat;
            case MatId.Structure: return structureMat;
            case MatId.Gate: return gateMat;
            case MatId.Machine: return machineMat;
            default: return interactMat;
        }
    }

    static void GlassPane(Transform parent, string name, Vector3 center, Vector3 size)
    {
        Box(parent, name, center, size, glassMat, false);
    }

    static GameObject Box(Transform parent, string name, Vector3 localCenter, Vector3 size, Material mat, bool blocking)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localCenter;
        go.transform.localScale = size;
        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        if (!blocking)
            Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void Label(Transform parent, string name, string text, Vector3 localPos, float size, Color color, bool faceUp)
    {
        var go = new GameObject("标_" + name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var label = go.AddComponent<WhiteboxLabel>();
        label.text = text;
        label.characterSize = size;
        label.color = color;
        label.faceUp = faceUp;
        label.Apply();
    }

    static Material ResolveLintel(Color color)
    {
        if (color == DoorLocked)
            return lockedMat;
        if (color == DoorShortcut)
            return shortcutMat;
        if (color == DoorWindow)
            return windowMat;
        return openMat;
    }

    static void CreateMaterials()
    {
        wallMat = MakeMat("Wall", new Color(0.72f, 0.74f, 0.78f));
        r01WallMat = MakeMat("Wall_R01", new Color(0.09f, 0.095f, 0.11f));
        barricadeMat = MakeMat("Barricade", new Color(0.42f, 0.2f, 0.14f));
        doorSlabMat = MakeMat("DoorSlab", new Color(0.28f, 0.12f, 0.12f));
        crawlMat = MakeMat("Crawl", new Color(0.62f, 0.28f, 0.26f));
        openMat = MakeMat("DoorOpen", DoorOpen);
        lockedMat = MakeMat("DoorLocked", DoorLocked);
        shortcutMat = MakeMat("DoorShortcut", DoorShortcut);
        windowMat = MakeMat("DoorWindow", DoorWindow);
        floorBase = MakeMat("Void", new Color(0.08f, 0.09f, 0.11f));
        c01 = MakeMat("Floor_R01", new Color(0.05f, 0.055f, 0.065f));
        c02 = MakeMat("Floor_R02", new Color(0.40f, 0.38f, 0.34f));
        c03 = MakeMat("Floor_R03", new Color(0.38f, 0.32f, 0.26f));
        c04 = MakeMat("Floor_R04", new Color(0.42f, 0.30f, 0.24f));
        c05 = MakeMat("Floor_R05", new Color(0.26f, 0.38f, 0.32f));
        c06 = MakeMat("Floor_R06", new Color(0.30f, 0.30f, 0.42f));
        c07 = MakeMat("Floor_R07", new Color(0.42f, 0.26f, 0.28f));
        cLink = MakeMat("Floor_Link", new Color(0.28f, 0.28f, 0.30f));
        coverMat = MakeMat("Cover", new Color(0.78f, 0.48f, 0.22f));
        interactMat = MakeMat("Interact", new Color(0.20f, 0.72f, 0.78f));
        pushMat = MakeMat("Push", new Color(0.90f, 0.76f, 0.22f));
        bedMat = MakeMat("Bed", new Color(0.45f, 0.55f, 0.66f));
        plateMat = MakeMat("Plate", new Color(0.25f, 0.85f, 0.42f));
        structureMat = MakeMat("Structure", new Color(0.55f, 0.56f, 0.60f));
        gateMat = MakeMat("Gate", new Color(0.62f, 0.38f, 0.85f));
        machineMat = MakeMat("Machine", new Color(0.62f, 0.64f, 0.68f));
        glassMat = MakeGlass("Glass", new Color(0.55f, 0.82f, 0.95f, 0.28f));
        markerMat = MakeMat("Spawn", new Color(0.30f, 0.90f, 0.45f));
    }

    static Material MakeMat(string name, Color color)
    {
        string path = MatFolder + "/" + name + ".mat";
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.shader = shader;
            existing.color = color;
            existing.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        var mat = new Material(shader) { name = name, color = color };
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static Material MakeGlass(string name, Color color)
    {
        string path = MatFolder + "/" + name + ".mat";
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool created = mat == null;
        if (created)
            mat = new Material(shader) { name = name };
        mat.shader = shader;
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = 3000;
        mat.color = color;
        mat.SetColor("_BaseColor", color);
        if (created)
            AssetDatabase.CreateAsset(mat, path);
        else
            EditorUtility.SetDirty(mat);
        return mat;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
