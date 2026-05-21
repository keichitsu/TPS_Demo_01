// Desc: TPS 角色预制体创建器
// Func : Editor 窗口工具，用户指定角色模型和动画后一键生成符合 DEVELOPMENT_FLOW.md §4.1.1 规范的
//        玩家预制体（含 AnimatorController + 完整组件层级）
// Time: 2026-05-21

using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using Unity.Netcode.Components;

public class PlayerPrefabBuilder : EditorWindow
{
    // ---- 模型与动画 ----
    private GameObject _characterModel;
    private AnimationClip _idleClip;
    private AnimationClip _moveForwardClip;
    private AnimationClip _moveBackwardClip;
    private AnimationClip _moveLeftClip;
    private AnimationClip _moveRightClip;
    private AnimationClip _fireClip;
    private AnimationClip _deadClip;
    private InputActionAsset _inputActions;

    // ---- 输出设置 ----
    private string _prefabName = "Player";
    private string _outputPath = "Assets/Prefabs/Characters/";

    // ---- 组件默认参数 ----
    private float _charHeight = 1.8f;
    private float _charRadius = 0.35f;
    private float _cameraTargetY = 1.6f;
    private float _aimTargetZ = 2f;
    private Vector3 _weaponSocketPos = new(0.5f, 0.9f, 0.3f);

    private Vector2 _scrollPos;

    [MenuItem("Tools/TPS/Create Player Prefab")]
    public static void OpenWindow()
    {
        var window = GetWindow<PlayerPrefabBuilder>("TPS Player Prefab Builder");
        window.minSize = new Vector2(420, 620);
        window.Show();
    }

    private void OnGUI()
    {
        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

        // ==================== 模型与动画 ====================
        EditorGUILayout.LabelField("Model & Animations", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        _characterModel = (GameObject)EditorGUILayout.ObjectField(
            "Character Model (FBX)", _characterModel, typeof(GameObject), false);

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("─ Locomotion ─", EditorStyles.miniBoldLabel);
        _idleClip = (AnimationClip)EditorGUILayout.ObjectField("Idle", _idleClip, typeof(AnimationClip), false);
        _moveForwardClip = (AnimationClip)EditorGUILayout.ObjectField("Move Forward", _moveForwardClip, typeof(AnimationClip), false);
        _moveBackwardClip = (AnimationClip)EditorGUILayout.ObjectField("Move Backward", _moveBackwardClip, typeof(AnimationClip), false);
        _moveLeftClip = (AnimationClip)EditorGUILayout.ObjectField("Move Left", _moveLeftClip, typeof(AnimationClip), false);
        _moveRightClip = (AnimationClip)EditorGUILayout.ObjectField("Move Right", _moveRightClip, typeof(AnimationClip), false);

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("─ Combat ─", EditorStyles.miniBoldLabel);
        _fireClip = (AnimationClip)EditorGUILayout.ObjectField("Fire", _fireClip, typeof(AnimationClip), false);
        _deadClip = (AnimationClip)EditorGUILayout.ObjectField("Dead", _deadClip, typeof(AnimationClip), false);

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("─ Input ─", EditorStyles.miniBoldLabel);
        _inputActions = (InputActionAsset)EditorGUILayout.ObjectField(
            "Input Actions (optional)", _inputActions, typeof(InputActionAsset), false);

        // ==================== 输出设置 ====================
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Output Settings", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        _prefabName = EditorGUILayout.TextField("Prefab Name", _prefabName);

        EditorGUILayout.BeginHorizontal();
        _outputPath = EditorGUILayout.TextField("Output Path", _outputPath);
        if (GUILayout.Button("...", GUILayout.Width(30)))
        {
            var selected = EditorUtility.OpenFolderPanel("Select Output Folder", "Assets/", "");
            if (!string.IsNullOrEmpty(selected))
            {
                var projectRoot = Application.dataPath.Replace("/Assets", "").Replace("\\Assets", "");
                _outputPath = "Assets" + selected.Replace(projectRoot, "").Replace("\\", "/") + "/";
            }
        }
        EditorGUILayout.EndHorizontal();

        // ==================== 组件参数 ====================
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Component Defaults", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        _charHeight = EditorGUILayout.FloatField("Character Height", _charHeight);
        _charRadius = EditorGUILayout.FloatField("Character Radius", _charRadius);
        _cameraTargetY = EditorGUILayout.FloatField("Camera Target Y Offset", _cameraTargetY);
        _aimTargetZ = EditorGUILayout.FloatField("Aim Target Z Offset", _aimTargetZ);
        _weaponSocketPos = EditorGUILayout.Vector3Field("Weapon Socket Position", _weaponSocketPos);

        // ==================== 按钮 ====================
        EditorGUILayout.Space(16);

        GUI.enabled = _characterModel != null && _idleClip != null && _deadClip != null;
        if (GUILayout.Button("Create Prefab", GUILayout.Height(40)))
        {
            CreatePlayerPrefab();
        }
        GUI.enabled = true;

        EditorGUILayout.EndScrollView();
    }

    private void CreatePlayerPrefab()
    {
        if (!ValidateInputs()) return;

        // 1. 创建 Animator Controller
        var controllerPath = $"Assets/Art/Animations/{_prefabName}Controller.controller";
        var controller = CreateAnimatorController(controllerPath);
        if (controller == null) return;

        // 2. 创建预制体 GameObject
        var playerGo = BuildPlayerHierarchy(controller);

        // 3. 保存预制体
        var fullPath = Path.Combine(_outputPath, _prefabName + ".prefab").Replace("\\", "/");
        EnsureDirectoryExists(_outputPath);

        PrefabUtility.SaveAsPrefabAsset(playerGo, fullPath);
        DestroyImmediate(playerGo);

        // 4. 刷新资源数据库
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Success",
            $"Player prefab created at:\n{fullPath}\n\nAnimator Controller:\n{controllerPath}",
            "OK");

        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(fullPath);
    }

    private bool ValidateInputs()
    {
        if (_characterModel == null)
        {
            EditorUtility.DisplayDialog("Error", "Please assign a Character Model (FBX).", "OK");
            return false;
        }
        if (_idleClip == null)
        {
            EditorUtility.DisplayDialog("Error", "Please assign an Idle animation clip.", "OK");
            return false;
        }
        if (_deadClip == null)
        {
            EditorUtility.DisplayDialog("Error", "Please assign a Dead animation clip.", "OK");
            return false;
        }
        return true;
    }

    private AnimatorController CreateAnimatorController(string path)
    {
        EnsureDirectoryExists(Path.GetDirectoryName(path));

        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var rootSM = controller.layers[0].stateMachine;

        // ---- 参数 ----
        controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("VelocityX", AnimatorControllerParameterType.Float);
        controller.AddParameter("VelocityY", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Dead", AnimatorControllerParameterType.Trigger);

        // ---- Locomotion BlendTree ----
        var locomotionState = rootSM.AddState("Locomotion");
        var blendTree = new BlendTree
        {
            name = "LocomotionBlend",
            blendType = BlendTreeType.FreeformDirectional2D,
            blendParameter = "VelocityX",
            blendParameterY = "VelocityY"
        };

        blendTree.AddChild(_idleClip, new Vector2(0, 0));

        if (_moveForwardClip != null)
            blendTree.AddChild(_moveForwardClip, new Vector2(0, 1));

        if (_moveBackwardClip != null)
            blendTree.AddChild(_moveBackwardClip, new Vector2(0, -1));

        if (_moveLeftClip != null)
            blendTree.AddChild(_moveLeftClip, new Vector2(-1, 0));

        if (_moveRightClip != null)
            blendTree.AddChild(_moveRightClip, new Vector2(1, 0));

        locomotionState.motion = blendTree;

        // ---- Dead 状态 ----
        var deadState = rootSM.AddState("Dead");
        deadState.motion = _deadClip;

        var deadTransition = rootSM.AddAnyStateTransition(deadState);
        deadTransition.AddCondition(AnimatorConditionMode.If, 0, "Dead");
        deadTransition.canTransitionToSelf = false;

        // ---- Fire Layer (可选) ----
        if (_fireClip != null)
        {
            var fireLayerName = "FireLayer";
            controller.AddLayer(fireLayerName);
            var fireLayer = controller.layers[controller.layers.Length - 1];
            fireLayer.defaultWeight = 0f;

            var fireSM = fireLayer.stateMachine;
            var emptyState = fireSM.AddState("Empty");
            emptyState.motion = null;

            var fireState = fireSM.AddState("Fire");
            fireState.motion = _fireClip;

            controller.AddParameter("IsFiring", AnimatorControllerParameterType.Bool);

            var fireTransition = emptyState.AddTransition(fireState);
            fireTransition.AddCondition(AnimatorConditionMode.If, 0, "IsFiring");
            fireTransition.duration = 0.05f;

            var exitTransition = fireState.AddTransition(emptyState);
            exitTransition.hasExitTime = true;
            exitTransition.duration = 0.05f;
        }

        AssetDatabase.SaveAssets();
        return controller;
    }

    private GameObject BuildPlayerHierarchy(AnimatorController controller)
    {
        // 实例化角色模型
        var playerGo = (GameObject)PrefabUtility.InstantiatePrefab(_characterModel);
        playerGo.name = _prefabName;

        // 确保有 Animator
        var animator = playerGo.GetComponent<Animator>();
        if (animator == null)
            animator = playerGo.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        // ---- 核心组件 ----
        // NetworkObject
        playerGo.AddComponent<NetworkObject>();

        // CharacterController
        var cc = playerGo.AddComponent<CharacterController>();
        cc.height = _charHeight;
        cc.radius = _charRadius;
        cc.center = new Vector3(0, _charHeight * 0.5f, 0);
        cc.skinWidth = 0.08f;

        // CapsuleCollider
        var capsuleCollider = playerGo.AddComponent<CapsuleCollider>();
        capsuleCollider.height = _charHeight;
        capsuleCollider.radius = _charRadius;
        capsuleCollider.center = new Vector3(0, _charHeight * 0.5f, 0);

        // Rigidbody
        var rb = playerGo.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        // PlayerInput
        var playerInput = playerGo.AddComponent<PlayerInput>();
        playerInput.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;
        if (_inputActions != null)
            playerInput.actions = _inputActions;

        // NetworkTransform
        playerGo.AddComponent<NetworkTransform>();

        // ---- 业务脚本 ----
        playerGo.AddComponent<PlayerController>();
        playerGo.AddComponent<PlayerHealth>();
        playerGo.AddComponent<PlayerAnimator>();
        playerGo.AddComponent<PlayerNetworkSetup>();

        // ---- 子对象 ----
        // CameraTarget
        var cameraTarget = new GameObject("CameraTarget");
        cameraTarget.transform.SetParent(playerGo.transform);
        cameraTarget.transform.localPosition = new Vector3(0, _cameraTargetY, 0);
        cameraTarget.transform.localRotation = Quaternion.identity;

        // AimTarget (CameraTarget 的子对象)
        var aimTarget = new GameObject("AimTarget");
        aimTarget.transform.SetParent(cameraTarget.transform);
        aimTarget.transform.localPosition = new Vector3(0, 0, _aimTargetZ);
        aimTarget.transform.localRotation = Quaternion.identity;

        // WeaponSocket
        var weaponSocket = new GameObject("WeaponSocket");
        weaponSocket.transform.SetParent(playerGo.transform);
        weaponSocket.transform.localPosition = _weaponSocketPos;
        weaponSocket.transform.localRotation = Quaternion.identity;

        // PlayerModel — 空容器，用户可自行将模型的视觉层级移入此节点
        var playerModel = new GameObject("PlayerModel");
        playerModel.transform.SetParent(playerGo.transform);
        playerModel.transform.localPosition = Vector3.zero;
        playerModel.transform.localRotation = Quaternion.identity;

        return playerGo;
    }

    private static void EnsureDirectoryExists(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            var parts = path.TrimEnd('/').Split('/');
            var current = parts[0]; // "Assets"
            for (int i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
