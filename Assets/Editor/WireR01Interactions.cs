using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 把 R01 交互挂到现有物体和 FirstPersonController 上。已挂过的不会重复加。
/// </summary>
[InitializeOnLoad]
static class WireR01Interactions
{
    const string ScenePath = "Assets/Scenes/Whitebox_Lost.unity";
    public static bool Busy;
    static bool done;
    static int rebuildAttempts;

    static WireR01Interactions()
    {
        EditorApplication.update += Run;
    }

    static void Run()
    {
        if (done || Busy || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            return;
        // 新检出的项目没有 Library 标记；不要用旧模板覆盖已搭建的房间。
        if (!LostWhiteboxBuilder.TutorialLayoutReady && Object.FindFirstObjectByType<R01PowerSwitch>() == null)
        {
            if (rebuildAttempts >= 3)
            {
                Debug.LogError("重做新手关连续失败，已停止重试。可用菜单「Tools/失联航线/重做新手教学关」。");
                done = true;
                EditorApplication.update -= Run;
                return;
            }
            rebuildAttempts++;
            LostWhiteboxBuilder.RebuildTutorialRoom();
            return;
        }
        done = true;
        EditorApplication.update -= Run;

        var player = Object.FindFirstObjectByType<StarterAssets.FirstPersonController>();
        if (player == null)
        {
            Debug.LogError("WireR01Interactions: 场景里没有 FirstPersonController。");
            return;
        }
        if (AlreadyWired(player))
            return;

        Ensure();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("R01 交互已挂到玩家、手电筒、休眠终端、墙面地图、推箱落点和休眠舱门。");
    }

    public static void Ensure()
    {
        var player = Object.FindFirstObjectByType<StarterAssets.FirstPersonController>();
        if (player == null)
        {
            Debug.LogError("WireR01Interactions: 场景里没有 FirstPersonController。");
            return;
        }

        AddIfMissing<PlayerInventory>(player.gameObject);
        AddIfMissing<PlayerEquipment>(player.gameObject);
        AddIfMissing<PlayerInteractor>(player.gameObject);
        AddIfMissing<PlayerCrouch>(player.gameObject);
        var equipment = player.GetComponent<PlayerEquipment>();
        equipment.range = 16f;
        equipment.intensity = 8f;
        equipment.spotAngle = 40f;

        if (Object.FindFirstObjectByType<InteractionPromptUI>() == null)
        {
            var ui = new GameObject("InteractionUI");
            ui.AddComponent<InteractionPromptUI>();
            ui.AddComponent<InspectPanelUI>();
        }

        var room = GameObject.Find("R01_休眠舱");
        if (room != null)
        {
            var atmosphere = room.GetComponent<TutorialAtmosphere>();
            if (atmosphere == null)
                atmosphere = room.AddComponent<TutorialAtmosphere>();
            atmosphere.width = 18f;
            atmosphere.depth = 16f;
        }

        Wire("A4_手电筒", typeof(FlashlightPickup), true);
        Wire("A5_休眠终端", typeof(DormantTerminal), false);
        Wire("A6_墙面飞船示意图", typeof(WallMap), false);
        Wire("门_D1", typeof(DormantDoor), false);
        Wire("A9_可推储物箱", typeof(PushableCrate), false);
        Wire("T2_推箱落点", typeof(CrateSocket), false);
        Wire("木板1", typeof(ToppleBoard), false);
        Wire("木板2", typeof(ToppleBoard), false);
        RemovePlacedBoard();
        var lintel = GameObject.Find("墙_D1_休眠舱门→R02");
        if (lintel != null)
        {
            var extra = lintel.GetComponent<DormantDoor>();
            if (extra != null)
                Object.DestroyImmediate(extra);
        }
        var door = GameObject.Find("门_D1")?.GetComponent<DormantDoor>();
        if (door != null)
            door.waitsForCrate = true;
        EnsureGuidance();
        var objectives = GameObject.Find("R01Guidance")?.GetComponent<R01Objectives>();
        if (objectives != null)
            objectives.UseDefaultSteps();
    }

    static bool AlreadyWired(StarterAssets.FirstPersonController player)
    {
        return player.GetComponent<PlayerInteractor>() != null
            && player.GetComponent<PlayerCrouch>() != null
            && GameObject.Find("A4_手电筒")?.GetComponent<FlashlightPickup>() != null
            && GameObject.Find("A5_休眠终端")?.GetComponent<DormantTerminal>() != null
            && GameObject.Find("A6_墙面飞船示意图")?.GetComponent<WallMap>() != null
            && GameObject.Find("门_D1")?.GetComponent<DormantDoor>() != null
            && GameObject.Find("A9_可推储物箱")?.GetComponent<PushableCrate>() != null
            && GameObject.Find("T2_推箱落点")?.GetComponent<CrateSocket>() != null
            && GameObject.Find("木板1")?.GetComponent<ToppleBoard>() != null
            && GameObject.Find("木板2")?.GetComponent<ToppleBoard>() != null
            && GameObject.Find("A13_木板") == null
            && GameObject.Find("R01_休眠舱")?.GetComponent<TutorialAtmosphere>() != null
            && GameObject.Find("R01Guidance")?.GetComponent<R01Objectives>() != null
            && GameObject.Find("R01Guidance")?.GetComponent<ObjectivePromptUI>() != null
            && GameObject.Find("R01Guidance")?.GetComponent<ObjectiveMarker>() != null
            && GameObject.Find("R01Guidance")?.GetComponent<CrouchPassageHintUI>() != null
            && GameObject.Find("T1_蹲伏教学")?.GetComponent<CrouchPassageHint>() != null
            && GameObject.Find("杂物_挡手电") != null
            && GameObject.Find("T2_推箱落点")?.GetComponent<PressurePlate>() != null
            && GameObject.Find("R01Guidance")?.GetComponent<OpeningBeat>() != null;
    }

    static void RemovePlacedBoard()
    {
        var board = GameObject.Find("A13_木板");
        if (board != null)
            Object.DestroyImmediate(board);
        var label = GameObject.Find("标_标_木板");
        if (label != null)
            Object.DestroyImmediate(label);
    }

    static void Wire(string objectName, System.Type behaviour, bool ensureCollider)
    {
        var target = GameObject.Find(objectName);
        if (target == null)
        {
            Debug.LogError("WireR01Interactions: 找不到 " + objectName);
            return;
        }
        if (target.GetComponent(behaviour) == null)
            target.AddComponent(behaviour);
        if (ensureCollider && target.GetComponent<Collider>() == null)
        {
            var box = target.AddComponent<BoxCollider>();
            Vector3 scale = target.transform.lossyScale;
            box.size = new Vector3(
                0.72f / Mathf.Max(0.01f, Mathf.Abs(scale.x)),
                0.5f / Mathf.Max(0.01f, Mathf.Abs(scale.y)),
                0.72f / Mathf.Max(0.01f, Mathf.Abs(scale.z)));
        }
    }

    static void EnsureGuidance()
    {
        var guidance = GameObject.Find("R01Guidance");
        if (guidance == null)
            guidance = new GameObject("R01Guidance");
        AddIfMissing<R01Objectives>(guidance);
        AddIfMissing<ObjectivePromptUI>(guidance);
        AddIfMissing<ObjectiveMarker>(guidance);
        AddIfMissing<CrouchPassageHintUI>(guidance);

        var zone = GameObject.Find("T1_蹲伏教学");
        if (zone == null)
        {
            var beam = GameObject.Find("A11_低矮检修通道_梁");
            if (beam == null)
            {
                Debug.LogError("WireR01Interactions: 找不到低矮检修通道。");
                return;
            }
            zone = new GameObject("T1_蹲伏教学");
            zone.transform.SetParent(beam.transform.parent, true);
            zone.transform.rotation = beam.transform.rotation;
            float floor = beam.transform.parent != null ? beam.transform.parent.position.y : 0f;
            zone.transform.position = new Vector3(beam.transform.position.x, floor + 0.6f, beam.transform.position.z);
            var box = zone.AddComponent<BoxCollider>();
            box.isTrigger = true;
            float width = Mathf.Max(1.5f, beam.transform.lossyScale.x - 0.2f);
            box.size = new Vector3(width, 1.2f, 3.2f);
        }
        AddIfMissing<CrouchPassageHint>(zone);
    }

    static void AddIfMissing<T>(GameObject target) where T : Component
    {
        if (target.GetComponent<T>() == null)
            target.AddComponent<T>();
    }
}
