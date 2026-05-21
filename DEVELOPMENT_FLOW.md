# TPS MicroGame 01 — 开发流程文档

> **引擎版本**: Unity 2022.3.62f3c1 LTS
> **渲染管线**: URP (Universal Render Pipeline)
> **网络方案**: Unity Netcode for GameObjects (NGO)，Host/Listen Server 模式
> **目标**: 独立游戏 Demo，先完成局内核心玩法，局外要素暂不考虑

---

## 目录

1. [技术选型与架构概览](#1-技术选型与架构概览)
2. [Phase 0: 工程创建与 URP 配置](#2-phase-0-工程创建与-urp-配置)
3. [Phase 1: 基础框架搭建](#3-phase-1-基础框架搭建)
4. [Phase 2: 玩家角色系统](#4-phase-2-玩家角色系统)
5. [Phase 3: 武器与战斗系统](#5-phase-3-武器与战斗系统)
6. [Phase 4: 敌方单位系统](#6-phase-4-敌方单位系统)
7. [Phase 5: 地图点位与游戏模式](#7-phase-5-地图点位与游戏模式)
8. [Phase 6: 网络同步](#8-phase-6-网络同步)
9. [Phase 7: UI 系统](#9-phase-7-ui-系统)
10. [Phase 8: 美术与音效整合](#10-phase-8-美术与音效整合)
11. [Phase 9: 打磨与优化](#11-phase-9-打磨与优化)
12. [附录: 类设计参考](#12-附录-类设计参考)

---

## 1. 技术选型与架构概览

### 1.1 网络架构: Host / Listen Server 模式

```
┌──────────────────────────────────────────────────┐
│                  玩家 1 (Host)                     │
│  ┌─────────────┐    ┌──────────────────────────┐ │
│  │   Client     │◄──►│   Server (Listen Server) │ │
│  │  (本地玩家)   │    │   - 游戏逻辑              │ │
│  │              │    │   - AI 管理               │ │
│  │              │    │   - 状态同步              │ │
│  └─────────────┘    └──────────┬───────────────┘ │
└─────────────────────────────────┼─────────────────┘
                                  │ 局域网
              ┌───────────────────┼───────────────────┐
              │                   │                    │
     ┌────────▼────────┐  ┌──────▼────────┐          ...
     │   玩家 2 (Client) │  │ 玩家 3 (Client)│
     └─────────────────┘  └───────────────┘
```

- **Host 既是服务器也是客户端**，所有游戏逻辑在 Host 上运行
- **单人模式 = Host 模式 + 0 个远程客户端**，代码路径完全一致
- 使用 **Unity Netcode for GameObjects (NGO)** 实现
- 局域网发现使用 NGO 自带的 `UnityTransport` + 手动 IP 连接

### 1.2 核心架构分层

```
┌─────────────────────────────────────────────┐
│                  表现层 (UI / VFX / SFX)       │
├─────────────────────────────────────────────┤
│                  游戏逻辑层                    │
│  ┌──────────┐ ┌──────────┐ ┌─────────────┐ │
│  │ 游戏模式   │ │ 战斗系统  │ │ 点位系统     │ │
│  │ GameMode  │ │ Combat   │ │ PointSystem │ │
│  └──────────┘ └──────────┘ └─────────────┘ │
├─────────────────────────────────────────────┤
│                  网络层 (NGO)                  │
│  ┌──────────┐ ┌──────────┐ ┌─────────────┐ │
│  │ Network  │ │ RPC      │ │ NetworkVar  │ │
│  │ Manager  │ │ 同步调用  │ │ 变量同步     │ │
│  └──────────┘ └──────────┘ └─────────────┘ │
├─────────────────────────────────────────────┤
│                  数据层                       │
│  ┌──────────┐ ┌──────────┐ ┌─────────────┐ │
│  │ SO 配置   │ │ 状态数据  │ │ 事件总线     │ │
│  │ (武器/敌人)│ │ (运行时)  │ │ (解耦通信)   │ │
│  └──────────┘ └──────────┘ └─────────────┘ │
└─────────────────────────────────────────────┘
```

### 1.3 推荐的 Unity Package 清单

| 包名 | 用途 |
|------|------|
| `com.unity.render-pipelines.universal` | URP 渲染管线 |
| `com.unity.netcode.gameobjects` | 网络框架 (NGO) |
| `com.unity.inputsystem` | 新输入系统 |
| `com.unity.cinemachine` | 第三人称摄像机 |
| `com.unity.addressables` | 资源管理 (可选，后期引入) |
| `com.unity.animation.rigging` | 程序化动画 (IK, 瞄准) |
| `com.unity.probuilder` | 快速关卡原型 |

---

## 2. Phase 0: 工程创建与 URP 配置

### 2.1 创建 Unity 工程

当前工程已创建 (Unity 2022.3.62f3c1)。需执行以下配置。

### 2.2 安装 URP 渲染管线

1. **打开 Package Manager** (`Window > Package Manager`)
2. 左上角切换到 `Packages: Unity Registry`
3. 搜索 `Universal RP`，点击 Install
4. **创建 URP 资产**:
   - `Assets/Settings/` 目录下右键 `Create > Rendering > URP Asset (with Universal Renderer)`
   - 生成两个文件:
     - `UniversalRenderPipelineAsset.asset` — 管线全局配置（含 Rendering、Quality、Lighting、Shadows、Post-processing）
     - `UniversalRendererData.asset` — 渲染器配置（含 Filtering、Rendering、Render Pass、RendererFeatures 等），被管线全局配置引用
5. **设置管线**:
   - `Edit > Project Settings > Graphics`
   - 将 `Scriptable Render Pipeline Settings` 设置为刚才创建的 URP Asset
6. **升级材质** (可选，项目无自定义材质时可跳过):
   - `Edit > Render Pipeline > Universal Render Pipeline > Upgrade Project Materials to URP Materials`
   - 此选项仅在 URP 已设为当前管线且项目中存在 Built-in 材质时才会出现
   - 新项目无材质，跳过即可；之后新建的材质会自动使用 URP Shader

### 2.3 URP 基础配置建议

| 设置项 | 推荐值 | 说明 | 所在位置 |
|--------|--------|------|----------|
| Anti Aliasing (MSAA) | 4x | 独立游戏可接受 | 渲染器资产 (Renderer) |
| Shadow Resolution | 1024 | Demo 阶段足够 | 管线全局资产 |
| Cascade Count | 2 | 减少阴影开销 | 管线全局资产 > Shadows |
| HDR | Off | Demo 不需要 | 管线全局资产 > Quality |
| Post Processing | On | 后期可加 Bloom/Color Grading | 管线全局资产 > Rendering |
| Depth Texture | On | TPS 瞄准镜/特效需要 | 管线全局资产 > Rendering |
| Opaque Texture | On | UI 模糊等效果需要 | 管线全局资产 > Rendering |

> **打开方式**: 在 Project 窗口选中对应的 `.asset` 文件，Inspector 面板中直接修改。

### 2.4 安装网络包

```
Window > Package Manager > Unity Registry
搜索 "Netcode for GameObjects" > Install
```

### 2.5 安装输入系统

1. `Edit > Project Settings > Player > Other Settings > Active Input Handling`
2. 设置为 **Both** (值为 `2`)，同时支持新旧输入系统

> **验证**: 打开 `ProjectSettings/ProjectSettings.asset`，搜索 `activeInputHandler`，确认值为 `2`。如为 `0`（仅旧输入系统），代码中使用的新 Input System API 将无法工作。

### 2.6 创建推荐的文件夹结构

```
Assets/
├── Art/                       # 美术资源
│   ├── Animations/            # 动画控制器 & 动画片段
│   ├── Materials/             # 材质
│   ├── Models/                # 模型 (FBX)
│   │   ├── Characters/        # 角色模型
│   │   ├── Weapons/           # 武器模型
│   │   ├── Enemies/           # 敌人模型
│   │   └── Environment/       # 场景模型
│   ├── Shaders/               # 自定义 Shader / Shader Graph
│   ├── Textures/              # 贴图
│   └── VFX/                   # 粒子特效
├── Audio/                     # 音频
│   ├── BGM/
│   └── SFX/
├── GameLogic/                 # 脚本 (已存在)
│   ├── Core/                  # 核心系统
│   │   ├── GameManager.cs
│   │   ├── CustomNetworkManager.cs
│   │   ├── EventBus.cs
│   │   └── SceneLoader.cs
│   ├── Gameplay/              # 游戏玩法
│   │   ├── Player/
│   │   ├── Weapon/
│   │   ├── Enemy/
│   │   ├── Projectile/
│   │   ├── Point/
│   │   └── GameMode/
│   ├── Network/               # 网络组件
│   │   ├── NetworkSpawner.cs
│   │   └── NetworkCallbacks.cs
│   └── UI/                    # UI 脚本
│       ├── HUD.cs
│       ├── Scoreboard.cs
│       └── GameOverPanel.cs
├── Prefabs/                   # 预制体
│   ├── Characters/
│   ├── Weapons/
│   ├── Enemies/
│   ├── Projectiles/
│   └── UI/
├── Scenes/                    # 场景文件 (已存在)
│   ├── AppMain.unity        # 启动场景 (网络初始化)
│   ├── MainMenu.unity         # 主菜单
│   └── GameLevel.unity        # 游戏关卡
├── Settings/                  # ScriptableObject 配置
│   ├── URP/                   # URP 管线资产
│   ├── GameGlobalConfig.asset
│   ├── WeaponData/            # 武器配置 SO
│   └── EnemyData/             # 敌人配置 SO
├── ThirdPlugin/               # 第三方插件 (已存在)
└── Resources/                 # 动态加载资源 (已存在)
```

> **操作方式**: 在 Unity Editor 的 Project 窗口中，右键 `Create > Folder` 按上述结构逐一创建。

---

## 3. Phase 1: 基础框架搭建

### 3.1 启动场景 AppMain

创建 `AppMain.unity` 场景，作为游戏的入口。这个场景负责:

1. 初始化全局服务 (DontDestroyOnLoad)
2. 跳转到主菜单

> **场景加载方式**: AppMain → MainMenu 时网络尚未启动，使用普通的 `SceneManager.LoadScene()`。但从 MainMenu → GameLevel 时必须使用 `SceneLoader.LoadSceneNetwork()`（封装了 NGO 的 `NetworkManager.SceneManager.LoadScene()`），保证所有客户端场景同步。

**具体步骤**:

1. 创建空场景: `File > New Scene`，保存为 `Assets/Scenes/AppMain.unity`
2. 在场景中创建空 GameObject，命名为 `AppMain`
3. 编写 `AppMain.cs`，挂载到 AppMain 对象上:

```csharp
// GameLogic/Core/AppMain.cs
using UnityEngine;
using UnityEngine.SceneManagement;

public class AppMain : MonoBehaviour
{
    [SerializeField] private string _mainMenuScene = "MainMenu";

    private void Start()
    {
        // 初始化全局服务
        DontDestroyOnLoad(gameObject);

        // 加载主菜单（此时网络尚未启动，使用普通场景加载）
        SceneManager.LoadScene(_mainMenuScene);
    }
}
```

4. 将 `AppMain.unity` 设置到 `Build Settings > Scenes In Build` 的索引 0

### 3.2 事件通信机制

本项目使用**网络上下文感知的事件总线**，分为两层:

| 层 | API | 触发条件 | 用途 |
|----|-----|----------|------|
| Server 事件层 | `PublishServer` / `SubscribeServer` | `IsServer == true` | GameMode、EnemyAI、点位等服务器逻辑通信 |
| Client 事件层 | `PublishClient` / `SubscribeClient` | `IsClient == true` | UI 弹窗、HUD 更新等客户端表现 |

#### 为什么不用纯静态 EventBus？

Host 模式下 Server 和 Client 共享同一进程。普通静态 EventBus 的 `Publish()` 会同时触发 Server 和 Client 两侧的订阅者，导致逻辑重复执行。通过在 `PublishServer`/`PublishClient` 内部加 `IsServer`/`IsClient` 守卫，确保每条事件只在正确的上下文中触发一次。

#### 跨网络通知: ClientRpc

需要通知远程客户端的消息（如游戏结束、复活位置）仍使用 NGO RPC。ClientRpc 到达客户端后，可以在内部调用 `EventBus.PublishClient` 触发本地 UI 响应。

#### 事件流程图

```
┌───────────────────── Server 层 (EventBus.PublishServer) ─────────────────────┐
│                                                                              │
│  GameManager ──GameStateChangedEvent──► EnemySpawnManager                    │
│                                                                              │
│  PlayerHealth ──PlayerDeathEvent──────► EventBus ──► GameMode                 │
│                                                                              │
│  EnemyAI ──────EnemyDeathEvent────────► EventBus ──► GameMode                 │
│                                                                              │
│  CapturePoint ─PointCapturedEvent─────► EventBus ──► GameMode                 │
│                                                                              │
└──────────────────────────────────────────────────────────────────────────────┘
                                    │
                            (ClientRpc 跨网络)
                                    │
                                    ▼
┌───────────────────── Client 层 (EventBus.PublishClient) ─────────────────────┐
│                                                                              │
│  GameManager.GameOverClientRpc() ──GameOverEvent──► GameOverPanel             │
│                                                                              │
│  GameMode.RespawnClientRpc() ────RespawnEvent───► (如需 HUD 更新)              │
│                                                                              │
└──────────────────────────────────────────────────────────────────────────────┘
```

```csharp
// GameLogic/Core/EventBus.cs
using System;
using System.Collections.Generic;
using Unity.Netcode;

public static class EventBus
{
    private static Dictionary<Type, Delegate> _serverEvents = new();
    private static Dictionary<Type, Delegate> _clientEvents = new();

    // ==================== Server 层 ====================

    public static void SubscribeServer<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        _serverEvents[type] = Delegate.Combine(
            _serverEvents.GetValueOrDefault(type), handler);
    }

    public static void UnsubscribeServer<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        _serverEvents[type] = Delegate.Remove(
            _serverEvents.GetValueOrDefault(type), handler);
    }

    /// <summary>仅在 IsServer 时触发，非 Server 环境下静默忽略</summary>
    public static void PublishServer<T>(T eventData) where T : struct
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (_serverEvents.TryGetValue(typeof(T), out var del))
            (del as Action<T>)?.Invoke(eventData);
    }

    // ==================== Client 层 ====================

    public static void SubscribeClient<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        _clientEvents[type] = Delegate.Combine(
            _clientEvents.GetValueOrDefault(type), handler);
    }

    public static void UnsubscribeClient<T>(Action<T> handler) where T : struct
    {
        var type = typeof(T);
        _clientEvents[type] = Delegate.Remove(
            _clientEvents.GetValueOrDefault(type), handler);
    }

    /// <summary>仅在 IsClient 时触发，非 Client 环境下静默忽略</summary>
    public static void PublishClient<T>(T eventData) where T : struct
    {
        if (!NetworkManager.Singleton.IsClient) return;
        if (_clientEvents.TryGetValue(typeof(T), out var del))
            (del as Action<T>)?.Invoke(eventData);
    }
}
```

> **使用原则**: Server 层组件通过 `SubscribeServer` 订阅业务事件；Client 层 UI 通过 `SubscribeClient` 订阅表现事件。跨网络消息走 NGO RPC，到达后在 RPC 回调中调用 `PublishClient` 触发本地 UI。

### 3.3 游戏管理器 (GameManager)

`GameManager` 是局内游戏状态的核心管理器，负责:

- 管理游戏状态机 (Waiting > Playing > GameOver)
- 协调游戏模式的启动与结束
- 跟踪分数/时间等全局数据

```csharp
// GameLogic/Core/GameManager.cs
using System.Collections;
using Unity.Netcode;
using UnityEngine;

public enum GameState
{
    Waiting,    // 等待玩家加入
    Countdown,  // 倒计时
    Playing,    // 游戏进行中
    GameOver,   // 游戏结束
}

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance { get; private set; }

    private NetworkVariable<GameState> _currentState = new(GameState.Waiting);
    private NetworkVariable<float> _remainingTime = new(0f);

    public GameState CurrentState => _currentState.Value;
    public float RemainingTime => _remainingTime.Value;

    private void Awake()
    {
        if (Instance != null) { GetComponent<NetworkObject>().Despawn(); return; }
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        _currentState.OnValueChanged += OnStateChanged;
    }

    private void OnStateChanged(GameState oldState, GameState newState)
    {
        EventBus.PublishServer(new GameStateChangedEvent
        {
            OldState = oldState,
            NewState = newState
        });
    }

    [ServerRpc(RequireOwnership = false)]
    public void RequestStartGameServerRpc()
    {
        _currentState.Value = GameState.Countdown;
        StartCoroutine(CountdownRoutine());
    }

    private IEnumerator CountdownRoutine()
    {
        yield return new WaitForSeconds(3f);
        _currentState.Value = GameState.Playing;
    }

    public void EndGame()
    {
        _currentState.Value = GameState.GameOver;
        GameOverClientRpc();
    }

    [ClientRpc]
    private void GameOverClientRpc()
    {
        EventBus.PublishClient(new GameOverEvent());
    }
}

public struct GameStateChangedEvent
{
    public GameState OldState;
    public GameState NewState;
}

public struct GameOverEvent { }
```

### 3.4 场景加载器

```csharp
// GameLogic/Core/SceneLoader.cs
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneLoader
{
    /// <summary>同步加载场景（仅用于网络未启动前的场景跳转，如 AppMain→MainMenu）</summary>
    public static void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public static AsyncOperation LoadSceneAsync(string sceneName)
    {
        return SceneManager.LoadSceneAsync(sceneName);
    }

    /// <summary>通过 NGO 加载场景（联网后必须使用此方法，保证所有客户端场景同步）</summary>
    public static void LoadSceneNetwork(string sceneName)
    {
        NetworkManager.Singleton.SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }
}
```

### 3.5 Build Settings 场景配置

1. `File > Build Settings`
2. 将以下场景拖入 `Scenes In Build`:
   - `AppMain` (索引 0)
   - `MainMenu` (索引 1)
   - `GameLevel` (索引 2)

---

## 4. Phase 2: 玩家角色系统

### 4.1 TPS 角色控制器

#### 4.1.1 网络玩家预制体

创建一个玩家预制体，需要包含以下组件:

```
Player (GameObject) — NetworkObject 根节点
├── Animator
├── CapsuleCollider (控制碰撞)
├── Rigidbody (控制物理)
├── PlayerController.cs
├── PlayerHealth.cs
├── PlayerInventory.cs
├── PlayerNetworkSetup.cs
├── CameraTarget (Transform — 摄像机跟随点)
│   └── AimTarget (Transform — 瞄准目标点)
├── PlayerModel (子对象 — 角色模型)
│   ├── SkinnedMeshRenderer
│   └── Animator (或由根节点 Animator 控制)
└── WeaponSocket (Transform — 武器挂载点, 右手位置)
```

#### 4.1.2 玩家控制器脚本

```csharp
// GameLogic/Gameplay/Player/PlayerController.cs
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float _walkSpeed = 5f;
    [SerializeField] private float _sprintSpeed = 8f;
    [SerializeField] private float _rotationSmoothTime = 0.1f;

    [Header("Ground Check")]
    [SerializeField] private float _groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask _groundLayer;

    private CharacterController _characterController;
    private PlayerInput _playerInput;
    private Vector2 _moveInput;
    private float _currentVelocityY;
    private bool _isGrounded;

    // 网络同步
    private NetworkVariable<Vector3> _networkPosition = new();
    private NetworkVariable<Quaternion> _networkRotation = new();

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            _characterController.enabled = false;
            enabled = false;
            return;
        }

        // 锁定并隐藏鼠标
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // 初始化输入
        _playerInput = GetComponent<PlayerInput>();
        _playerInput.actions["Move"].performed += OnMove;
        _playerInput.actions["Move"].canceled += OnMove;
    }

    private void OnMove(InputAction.CallbackContext ctx)
    {
        _moveInput = ctx.ReadValue<Vector2>();
    }

    private void Update()
    {
        if (!IsOwner) return;

        Move();
    }

    private void Move()
    {
        _isGrounded = Physics.CheckSphere(
            transform.position - Vector3.up * 0.1f,
            _groundCheckRadius,
            _groundLayer
        );

        // 获取摄像机方向
        var cameraTransform = Camera.main.transform;
        var forward = cameraTransform.forward;
        var right = cameraTransform.right;
        forward.y = 0;
        right.y = 0;
        forward.Normalize();
        right.Normalize();

        var moveDir = (forward * _moveInput.y + right * _moveInput.x).normalized;
        var speed = _sprintSpeed; // 后续接入奔跑输入

        _characterController.Move(moveDir * speed * Time.deltaTime);

        if (moveDir != Vector3.zero)
        {
            var targetRotation = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                Time.deltaTime / _rotationSmoothTime
            );
        }

        // 重力
        if (!_isGrounded)
            _currentVelocityY += Physics.gravity.y * Time.deltaTime;
        else if (_currentVelocityY < 0)
            _currentVelocityY = -2f;

        _characterController.Move(Vector3.up * _currentVelocityY * Time.deltaTime);
    }

    private void OnDestroy()
    {
        if (IsOwner && _playerInput != null)
        {
            _playerInput.actions["Move"].performed -= OnMove;
            _playerInput.actions["Move"].canceled -= OnMove;
        }
    }
}
```

#### 4.1.3 TPS 摄像机 (Cinemachine)

1. 在 `Player` 预制体下创建子对象 `CameraTarget`
2. 在场景中创建 `Cinemachine > Virtual Camera`
3. 设置 `Follow = CameraTarget`, `LookAt = AimTarget`
4. Body 使用 `3rd Person Follow`，Aim 使用 `Composer`
5. 推荐配置:
   - Camera Distance: 3m
   - Shoulder Offset: (0.5, 0, 0)
   - Damping: (0.3, 0.3, 0.3)
   - Vertical Arm Length: -0.5

> 参考: 在 Cinemachine 的 3rd Person Follow 组件中调整参数，可在 Game 视图中实时预览。

#### 4.1.4 玩家生命值与网络同步

```csharp
// GameLogic/Gameplay/Player/PlayerHealth.cs
using UnityEngine;

public class PlayerHealth : NetworkBehaviour
{
    [SerializeField] private float _maxHealth = 100f;

    private NetworkVariable<float> _currentHealth = new();

    public float MaxHealth => _maxHealth;
    public float CurrentHealth => _currentHealth.Value;
    public bool IsDead => _currentHealth.Value <= 0;

    public event System.Action OnDeath;
    public event System.Action<float, float> OnHealthChanged; // (current, max)

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            _currentHealth.Value = _maxHealth;

        _currentHealth.OnValueChanged += (oldVal, newVal) =>
        {
            OnHealthChanged?.Invoke(newVal, _maxHealth);
            if (newVal <= 0)
                OnDeath?.Invoke();
        };
    }

    [ServerRpc(RequireOwnership = false)]
    public void TakeDamageServerRpc(float damage, ulong attackerId)
    {
        if (_currentHealth.Value <= 0) return;

        _currentHealth.Value = Mathf.Max(0, _currentHealth.Value - damage);

        if (_currentHealth.Value <= 0)
        {
            EventBus.PublishServer(new PlayerDeathEvent
            {
                VictimId = OwnerClientId,
                AttackerId = attackerId
            });
        }
    }
}

public struct PlayerDeathEvent
{
    public ulong VictimId;
    public ulong AttackerId;
}
```

### 4.2 玩家复活系统

玩家的死亡与复活由 **GameMode** 统一管理（详情见 §7.3）。`PlayerHealth` 中检测到死亡后，通过 `EventBus.PublishServer` 发布 `PlayerDeathEvent`，GameMode 订阅该事件并处理复活逻辑。

```csharp
// PlayerHealth.TakeDamageServerRpc 中:
if (_currentHealth.Value <= 0)
{
    EventBus.PublishServer(new PlayerDeathEvent
    {
        VictimId = OwnerClientId,
        AttackerId = attackerId
    });
}
```

GameMode 收到 `PlayerDeathEvent` 后: 记录击杀数据 → 等待复活时间 → 找可用复活点 → `ClientRpc` 通知客户端复活。

---

## 5. Phase 3: 武器与战斗系统

### 5.1 武器数据配置 (ScriptableObject)

```csharp
// GameLogic/Gameplay/Weapon/WeaponData.cs
using UnityEngine;

[CreateAssetMenu(fileName = "Weapon_", menuName = "TPS/Weapon Data")]
public class WeaponData : ScriptableObject
{
    public string WeaponName;
    public float FireRate = 0.1f;          // 射击间隔 (秒)
    public float ReloadTime = 2f;
    public int MagazineSize = 30;
    public float Damage = 10f;
    public float Range = 100f;
    public float Spread = 0.05f;           // 散布角度
    public WeaponType Type;
    public GameObject BulletPrefab;        // 子弹预制体 (Hitscan 可留空)
    public FireMode FireMode;
}

public enum WeaponType { Hitscan, Projectile }
public enum FireMode { Auto, Semi, Burst }
```

> 在 Project 窗口右键 > `Create > TPS > Weapon Data` 即可创建武器配置。

### 5.2 武器基类

```csharp
// GameLogic/Gameplay/Weapon/WeaponBase.cs
using UnityEngine;

public class WeaponBase : NetworkBehaviour
{
    [SerializeField] protected WeaponData _data;
    [SerializeField] protected Transform _firePoint;      // 枪口位置
    [SerializeField] protected ParticleSystem _muzzleFlash;
    [SerializeField] protected AudioSource _fireSound;

    protected int _currentAmmo;
    protected float _lastFireTime;
    protected bool _isReloading;

    public WeaponData Data => _data;
    public int CurrentAmmo => _currentAmmo;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            _currentAmmo = _data.MagazineSize;
    }

    public virtual bool CanFire()
    {
        return !_isReloading
            && _currentAmmo > 0
            && Time.time - _lastFireTime >= _data.FireRate;
    }

    [ServerRpc]
    public virtual void FireServerRpc(Vector3 direction, Vector3 origin)
    {
        if (!CanFire()) return;

        _currentAmmo--;
        _lastFireTime = Time.time;

        // 计算弹道散布
        var spread = Random.insideUnitCircle * _data.Spread;
        var finalDir = (direction + (Vector3)spread).normalized;

        // 射线检测 (Hitscan)
        if (Physics.Raycast(origin, finalDir, out var hit, _data.Range))
        {
            var damageable = hit.collider.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(_data.Damage, OwnerClientId);
            }
        }

        // 同步射击效果到所有客户端
        FireEffectClientRpc();
    }

    [ClientRpc]
    protected void FireEffectClientRpc()
    {
        _muzzleFlash?.Play();
        _fireSound?.Play();
    }

    [ServerRpc]
    public virtual void ReloadServerRpc()
    {
        if (_isReloading) return;
        StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        _isReloading = true;
        yield return new WaitForSeconds(_data.ReloadTime);
        _currentAmmo = _data.MagazineSize;
        _isReloading = false;
    }
}
```

### 5.3 伤害接口

```csharp
// GameLogic/Gameplay/Combat/IDamageable.cs
public interface IDamageable
{
    void TakeDamage(float damage, ulong attackerId);
}
```

玩家、敌人都应实现此接口。

### 5.4 子弹系统 (投射物类型武器)

```csharp
// GameLogic/Gameplay/Projectile/Bullet.cs
using UnityEngine;

public class Bullet : NetworkBehaviour
{
    [SerializeField] private float _speed = 50f;
    [SerializeField] private float _damage = 10f;
    [SerializeField] private float _lifetime = 5f;

    private ulong _ownerId;

    public void Initialize(Vector3 direction, float damage, ulong ownerId)
    {
        _damage = damage;
        _ownerId = ownerId;
        GetComponent<Rigidbody>().velocity = direction * _speed;
        StartCoroutine(AutoDespawn());
    }

    private IEnumerator AutoDespawn()
    {
        yield return new WaitForSeconds(_lifetime);
        if (IsServer)
            GetComponent<NetworkObject>().Despawn();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;

        var damageable = other.GetComponent<IDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage(_damage, _ownerId);
        }

        GetComponent<NetworkObject>().Despawn();
    }
}
```

### 5.5 玩家武器持有与切换

```csharp
// GameLogic/Gameplay/Player/PlayerInventory.cs
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : NetworkBehaviour
{
    [SerializeField] private List<WeaponBase> _startingWeapons = new();
    [SerializeField] private Transform _weaponSocket;

    private List<WeaponBase> _weapons = new();
    private int _currentWeaponIndex = 0;

    public WeaponBase CurrentWeapon => _weapons.Count > 0
        ? _weapons[_currentWeaponIndex] : null;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            foreach (var weaponPrefab in _startingWeapons)
            {
                var weapon = Instantiate(weaponPrefab, _weaponSocket);
                weapon.GetComponent<NetworkObject>().SpawnWithOwnership(OwnerClientId);
                _weapons.Add(weapon);
            }
        }
    }

    [ServerRpc]
    public void SwitchWeaponServerRpc(int index)
    {
        if (index < 0 || index >= _weapons.Count) return;
        _currentWeaponIndex = index;
        SwitchWeaponClientRpc(index);
    }

    [ClientRpc]
    private void SwitchWeaponClientRpc(int index)
    {
        _currentWeaponIndex = index;
        // 隐藏/显示武器模型
        for (int i = 0; i < _weapons.Count; i++)
            _weapons[i].gameObject.SetActive(i == index);
    }
}
```

---

## 6. Phase 4: 敌方单位系统

### 6.1 敌人数据配置 (ScriptableObject)

```csharp
// GameLogic/Gameplay/Enemy/EnemyData.cs
using UnityEngine;

[CreateAssetMenu(fileName = "Enemy_", menuName = "TPS/Enemy Data")]
public class EnemyData : ScriptableObject
{
    public string EnemyName;
    public float MaxHealth = 50f;
    public float MoveSpeed = 3f;
    public float AttackDamage = 15f;
    public float AttackRange = 2f;
    public float AttackCooldown = 1.5f;
    public float DetectionRange = 15f;     // 发现玩家范围
    public float ChaseRange = 25f;         // 追击范围 (超出则返回巡逻)
    public int ScoreValue = 100;           // 击杀积分
    public GameObject DeathEffect;         // 死亡特效预制体
}
```

### 6.2 敌人 AI 状态机

```
                 ┌──────────┐
       生成 ────►│   Idle    │◄────────┐
                 └─────┬─────┘         │
                       │ 检测到玩家      │ 超出追击范围
                 ┌─────▼─────┐         │
                 │   Chase   ├─────────┘
                 └─────┬─────┘
                       │ 进入攻击范围
                 ┌─────▼─────┐
                 │  Attack   │
                 └─────┬─────┘
                       │ 玩家脱离攻击范围
                       │ (返回 Chase)
                 ┌─────▼─────┐
                 │   Death   │
                 └───────────┘
```

```csharp
// GameLogic/Gameplay/Enemy/EnemyAI.cs
using UnityEngine;
using UnityEngine.AI;

public enum EnemyState { Idle, Patrol, Chase, Attack, Death }

public class EnemyAI : NetworkBehaviour, IDamageable
{
    [SerializeField] private EnemyData _data;
    [SerializeField] private NavMeshAgent _agent;

    private NetworkVariable<EnemyState> _state = new(EnemyState.Idle);
    private NetworkVariable<float> _currentHealth;

    private Transform _target;
    private float _lastAttackTime;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            _currentHealth.Value = _data.MaxHealth;
            _agent.speed = _data.MoveSpeed;
        }

        _state.OnValueChanged += OnStateChanged;
    }

    private void OnStateChanged(EnemyState oldState, EnemyState newState)
    {
        // 根据状态切换行为/动画
    }

    private void Update()
    {
        if (!IsServer) return;

        switch (_state.Value)
        {
            case EnemyState.Idle:
            case EnemyState.Patrol:
                DetectPlayer();
                break;
            case EnemyState.Chase:
                ChaseUpdate();
                break;
            case EnemyState.Attack:
                AttackUpdate();
                break;
        }
    }

    private void DetectPlayer()
    {
        var players = Physics.OverlapSphere(
            transform.position,
            _data.DetectionRange,
            LayerMask.GetMask("Player")
        );
        if (players.Length > 0)
        {
            _target = players[0].transform;
            _state.Value = EnemyState.Chase;
        }
    }

    private void ChaseUpdate()
    {
        if (_target == null) { _state.Value = EnemyState.Idle; return; }

        var distance = Vector3.Distance(transform.position, _target.position);
        if (distance > _data.ChaseRange)
        {
            _target = null;
            _state.Value = EnemyState.Idle;
            return;
        }

        _agent.SetDestination(_target.position);

        if (distance <= _data.AttackRange)
        {
            _state.Value = EnemyState.Attack;
        }
    }

    private void AttackUpdate()
    {
        if (_target == null) { _state.Value = EnemyState.Idle; return; }

        var distance = Vector3.Distance(transform.position, _target.position);
        if (distance > _data.AttackRange)
        {
            _state.Value = EnemyState.Chase;
            return;
        }

        if (Time.time - _lastAttackTime >= _data.AttackCooldown)
        {
            _lastAttackTime = Time.time;
            var damageable = _target.GetComponent<IDamageable>();
            damageable?.TakeDamage(_data.AttackDamage, ulong.MaxValue); // MaxValue 表示环境/AI 伤害
        }
    }

    public void TakeDamage(float damage, ulong attackerId)
    {
        if (!IsServer) return;

        _currentHealth.Value -= damage;
        if (_currentHealth.Value <= 0)
        {
            _state.Value = EnemyState.Death;
            EventBus.PublishServer(new EnemyDeathEvent
            {
                EnemyId = NetworkObjectId,
                KillerId = attackerId,
                ScoreValue = _data.ScoreValue
            });
            StartCoroutine(DeathCleanup());
        }
    }

    private IEnumerator DeathCleanup()
    {
        yield return new WaitForSeconds(3f);
        if (IsServer)
            GetComponent<NetworkObject>().Despawn();
    }
}

public struct EnemyDeathEvent
{
    public ulong EnemyId;
    public ulong KillerId;
    public int ScoreValue;
}
```

### 6.3 怪物生成管理器

```csharp
// GameLogic/Gameplay/Enemy/EnemySpawnManager.cs
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SpawnWave
{
    public float StartTime;        // 波次开始时间 (距游戏开始)
    public int EnemyCount;
    public EnemyData EnemyType;
    public float SpawnInterval;    // 单个波次内的生成间隔
}

public class EnemySpawnManager : NetworkBehaviour
{
    [SerializeField] private SpawnWave[] _waves;
    [SerializeField] private GameObject _enemyPrefab;
    [SerializeField] private Transform[] _spawnPoints;

    private int _currentWaveIndex = -1;
    private int _enemiesAlive;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            EventBus.SubscribeServer<GameStateChangedEvent>(OnGameStateChanged);
    }

    private void OnGameStateChanged(GameStateChangedEvent evt)
    {
        if (evt.NewState == GameState.Playing)
            StartCoroutine(SpawnRoutine());
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
            EventBus.UnsubscribeServer<GameStateChangedEvent>(OnGameStateChanged);
    }

    private IEnumerator SpawnRoutine()
    {
        foreach (var wave in _waves)
        {
            yield return new WaitForSeconds(wave.StartTime);

            for (int i = 0; i < wave.EnemyCount; i++)
            {
                SpawnEnemy(wave.EnemyType);
                yield return new WaitForSeconds(wave.SpawnInterval);
            }
        }
    }

    private void SpawnEnemy(EnemyData data)
    {
        var spawnPoint = _spawnPoints[Random.Range(0, _spawnPoints.Length)];
        var enemy = Instantiate(_enemyPrefab, spawnPoint.position, Quaternion.identity);
        enemy.GetComponent<NetworkObject>().Spawn();
        enemy.GetComponent<EnemyAI>().Initialize(data);
    }
}
```

---

## 7. Phase 5: 地图点位与游戏模式

### 7.1 地图点位系统

点位有三种状态: 中立 (Neutral) → 敌对 (Enemy) → 友方 (Friendly)

**占领机制**: 使用 OnTriggerEnter/Exit 维护"圈内玩家集合"，Server 端定时轮询计算占点进度。相比 OnTriggerStay，此方案不依赖 FixedUpdate 频率，进度计算更稳定。

```csharp
// GameLogic/Gameplay/Point/CapturePoint.cs
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public enum PointOwner { Neutral, Enemy, Friendly }

public class CapturePoint : NetworkBehaviour
{
    [SerializeField] private float _switchInterval = 30f;   // 状态切换间隔
    [SerializeField] private float _captureTime = 3f;        // 占领需要的时间
    [SerializeField] private float _captureRadius = 5f;
    [SerializeField] private float _pollInterval = 0.25f;    // 轮询间隔

    private NetworkVariable<PointOwner> _owner = new(PointOwner.Neutral);
    private NetworkVariable<float> _captureProgress = new(0f);

    // OnTriggerEnter/Exit 维护圈内玩家集合
    private HashSet<ulong> _playersInRange = new();
    private Dictionary<ulong, float> _capturingPlayers = new();

    public PointOwner CurrentOwner => _owner.Value;
    public float CaptureProgress => _captureProgress.Value;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            StartCoroutine(PointSwitchRoutine());
            StartCoroutine(CapturePollRoutine());
        }
    }

    /// <summary>定时切换中立↔敌对（友方点位不自动切换）</summary>
    private IEnumerator PointSwitchRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(_switchInterval);

            if (_owner.Value == PointOwner.Neutral)
                _owner.Value = PointOwner.Enemy;
            else if (_owner.Value == PointOwner.Enemy)
                _owner.Value = PointOwner.Neutral;
            // Friendly 点位不自动切换
        }
    }

    /// <summary>定时轮询占点进度</summary>
    private IEnumerator CapturePollRoutine()
    {
        var wait = new WaitForSeconds(_pollInterval);
        while (true)
        {
            yield return wait;

            if (_owner.Value == PointOwner.Friendly)
                continue;

            float totalProgress = 0f;
            foreach (var playerId in _playersInRange)
            {
                if (!_capturingPlayers.ContainsKey(playerId))
                    _capturingPlayers[playerId] = 0f;
                _capturingPlayers[playerId] += _pollInterval;
                totalProgress = Mathf.Max(totalProgress, _capturingPlayers[playerId]);
            }

            if (totalProgress >= _captureTime)
            {
                _owner.Value = PointOwner.Friendly;
                _captureProgress.Value = 1f;
                _capturingPlayers.Clear();

                EventBus.PublishServer(new PointCapturedEvent
                {
                    PointId = NetworkObjectId
                });
            }
            else
            {
                _captureProgress.Value = totalProgress / _captureTime;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;

        var netObj = other.GetComponent<NetworkObject>();
        if (netObj != null)
            _playersInRange.Add(netObj.OwnerClientId);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsServer) return;

        var netObj = other.GetComponent<NetworkObject>();
        if (netObj != null)
        {
            _playersInRange.Remove(netObj.OwnerClientId);
            _capturingPlayers.Remove(netObj.OwnerClientId);
        }
    }
}

public struct PointCapturedEvent { public ulong PointId; }
```

### 7.2 游戏模式基类

```csharp
// GameLogic/Gameplay/GameMode/GameModeBase.cs
public abstract class GameModeBase : NetworkBehaviour
{
    [SerializeField] protected float _gameDuration = 600f; // 默认 10 分钟

    protected bool _isGameActive;

    public abstract void StartGame();
    public abstract void EndGame(string reason);
}
```

### 7.3 占点模式实现

此模式为唯一的复活逻辑管理者。玩家死亡后由 GameMode 统一处理复活。

```csharp
// GameLogic/Gameplay/GameMode/CapturePointMode.cs
public class CapturePointMode : GameModeBase
{
    [SerializeField] private CapturePoint[] _points;
    [SerializeField] private float _respawnDelay = 5f;

    private Dictionary<ulong, int> _playerKills = new();
    private Dictionary<ulong, int> _playerDeaths = new();
    private Dictionary<ulong, bool> _respawnUsed;
    private float _gameStartTime;

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        EventBus.SubscribeServer<PlayerDeathEvent>(OnPlayerDeath);
        EventBus.SubscribeServer<EnemyDeathEvent>(OnEnemyDeath);
        EventBus.SubscribeServer<PointCapturedEvent>(OnPointCaptured);
    }

    public override void OnNetworkDespawn()
    {
        if (!IsServer) return;

        EventBus.UnsubscribeServer<PlayerDeathEvent>(OnPlayerDeath);
        EventBus.UnsubscribeServer<EnemyDeathEvent>(OnEnemyDeath);
        EventBus.UnsubscribeServer<PointCapturedEvent>(OnPointCaptured);
    }

    private void OnPlayerDeath(PlayerDeathEvent evt)
    {
        if (!_playerDeaths.ContainsKey(evt.VictimId))
            _playerDeaths[evt.VictimId] = 0;
        _playerDeaths[evt.VictimId]++;

        StartCoroutine(TryRespawnPlayer(evt.VictimId));
    }

    private void OnEnemyDeath(EnemyDeathEvent evt)
    {
        if (!_playerKills.ContainsKey(evt.KillerId))
            _playerKills[evt.KillerId] = 0;
        _playerKills[evt.KillerId]++;
    }

    private void OnPointCaptured(PointCapturedEvent evt)
    {
        _respawnUsed.Remove(evt.PointId);
    }

    public override void StartGame()
    {
        _isGameActive = true;
        _gameStartTime = Time.time;
        _respawnUsed = new Dictionary<ulong, bool>();
    }

    public override void EndGame(string reason)
    {
        _isGameActive = false;
    }

    private void Update()
    {
        if (!_isGameActive || !IsServer) return;

        bool allCaptured = true;
        foreach (var point in _points)
        {
            if (point.CurrentOwner != PointOwner.Friendly)
            {
                allCaptured = false;
                break;
            }
        }

        if (allCaptured)
            EndGame("所有点位已占领");
    }

    private IEnumerator TryRespawnPlayer(ulong playerId)
    {
        yield return new WaitForSeconds(_respawnDelay);

        var availablePoints = new List<CapturePoint>();
        foreach (var point in _points)
        {
            if (point.CurrentOwner == PointOwner.Friendly
                && !_respawnUsed.ContainsKey(point.NetworkObjectId))
            {
                availablePoints.Add(point);
            }
        }

        if (availablePoints.Count == 0)
        {
            EndGame("没有可用复活点");
            yield break;
        }

        var respawnPoint = availablePoints[Random.Range(0, availablePoints.Count)];
        _respawnUsed[respawnPoint.NetworkObjectId] = true;

        var playerObj = NetworkManager.Singleton.SpawnManager
            .GetPlayerNetworkObject(playerId);
        playerObj.transform.position = respawnPoint.transform.position;
        playerObj.GetComponent<PlayerHealth>().ResetHealthServerRpc();
    }

}
```

### 7.4 积分模式实现

```csharp
// GameLogic/Gameplay/GameMode/ScoreMode.cs
public class ScoreMode : GameModeBase
{
    [SerializeField] private float _respawnDelay = 5f;
    [SerializeField] private Transform _defaultSpawnPoint;

    private NetworkVariable<float> _remainingTime = new();
    private Dictionary<ulong, int> _playerScores = new();

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        EventBus.SubscribeServer<PlayerDeathEvent>(OnPlayerDeath);
        EventBus.SubscribeServer<EnemyDeathEvent>(OnEnemyDeath);
    }

    public override void OnNetworkDespawn()
    {
        if (!IsServer) return;

        EventBus.UnsubscribeServer<PlayerDeathEvent>(OnPlayerDeath);
        EventBus.UnsubscribeServer<EnemyDeathEvent>(OnEnemyDeath);
    }

    private void OnPlayerDeath(PlayerDeathEvent evt)
    {
        if (!_playerScores.ContainsKey(evt.VictimId))
            _playerScores[evt.VictimId] = 0;
        _playerScores[evt.VictimId] = Mathf.Max(0, _playerScores[evt.VictimId] - 50);

        StartCoroutine(TryRespawnPlayer(evt.VictimId));
    }

    private void OnEnemyDeath(EnemyDeathEvent evt)
    {
        if (!_playerScores.ContainsKey(evt.KillerId))
            _playerScores[evt.KillerId] = 0;
        _playerScores[evt.KillerId] += 100;
    }

    public override void StartGame()
    {
        _isGameActive = true;
        if (IsServer)
        {
            _remainingTime.Value = _gameDuration;
            StartCoroutine(TimerRoutine());
        }
    }

    private IEnumerator TimerRoutine()
    {
        while (_remainingTime.Value > 0 && _isGameActive)
        {
            _remainingTime.Value -= Time.deltaTime;
            yield return null;
        }

        if (_isGameActive)
            EndGame("时间到");
    }

    private IEnumerator TryRespawnPlayer(ulong playerId)
    {
        yield return new WaitForSeconds(_respawnDelay);
        var playerObj = NetworkManager.Singleton.SpawnManager
            .GetPlayerNetworkObject(playerId);
        if (playerObj != null)
        {
            playerObj.transform.position = _defaultSpawnPoint.position;
            playerObj.GetComponent<PlayerHealth>().ResetHealthServerRpc();
        }
    }

    public override void EndGame(string reason)
    {
        _isGameActive = false;
        // 按积分排名...
    }
}
```

---

## 8. Phase 6: 网络同步

### 8.1 网络管理器

```csharp
// GameLogic/Core/CustomNetworkManager.cs
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public class CustomNetworkManager : MonoBehaviour
{
    [SerializeField] private GameObject _playerPrefab;

    private void Start()
    {
        NetworkManager.Singleton.OnServerStarted += OnServerStarted;
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
    }

    /// <summary>创建 Host (服务器+客户端)</summary>
    public void StartHost()
    {
        NetworkManager.Singleton.StartHost();
    }

    /// <summary>作为客户端加入</summary>
    public void StartClient(string ip, ushort port = 7777)
    {
        var transport = NetworkManager.Singleton
            .GetComponent<UnityTransport>();
        transport.ConnectionData.Address = ip;
        transport.ConnectionData.Port = port;

        NetworkManager.Singleton.StartClient();
    }

    private void OnServerStarted()
    {
        Debug.Log("服务器已启动");
    }

    private void OnClientConnected(ulong clientId)
    {
        Debug.Log($"客户端 {clientId} 已连接");

        // 为连接的客户端生成玩家
        if (NetworkManager.Singleton.IsServer)
        {
            var player = Instantiate(_playerPrefab);
            player.GetComponent<NetworkObject>()
                .SpawnAsPlayerObject(clientId);
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        Debug.Log($"客户端 {clientId} 已断开");
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnServerStarted -= OnServerStarted;
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
    }
}
```

### 8.2 局域网发现与连接 UI

在 `MainMenu.unity` 场景中创建简单的连接 UI:

- **Host 按钮**: 调用 `StartHost()`
- **Client 按钮 + IP 输入框**: 输入 Host IP，调用 `StartClient(ip)`

### 8.3 网络同步要点检查清单

| 同步内容 | 同步方式 | 说明 |
|----------|----------|------|
| 玩家位置/旋转 | `NetworkTransform` | 挂载在 Player 预制体上 |
| 玩家生命值 | `NetworkVariable<float>` | 服务器权威 |
| 武器射击 | `ServerRpc` | 客户端请求, 服务器执行 |
| 子弹生成 | `ServerRpc` + `NetworkObject.Spawn()` | 服务器生成并同步 |
| 敌人状态 | `NetworkVariable<EnemyState>` | 服务器权威 |
| 敌人位置 | `NetworkTransform` + `NavMeshAgent` | 服务器控制 AI |
| 点位状态 | `NetworkVariable<PointOwner>` | 服务器权威 |
| 游戏状态 | `NetworkVariable<GameState>` | 服务器权威 |
| 计分板 | `NetworkVariable<int>` / `NetworkList` | 服务器权威 |

### 8.4 单机模式的网络处理

**关键原则**: 单机 = Host 模式 + 0 个远程客户端。

```csharp
// 在 MainMenu 中
public void StartSinglePlayer()
{
    NetworkManager.Singleton.StartHost();  // 单人就是 Host
    // 加载游戏场景...
}
```

这样保证单人模式和联机模式使用完全相同的代码路径，后续联机不会有兼容问题。

---

## 9. Phase 7: UI 系统

### 9.1 主菜单场景

`MainMenu.unity` 需要以下 UI 元素:

- **标题** (TextMeshPro)
- **单人游戏按钮** → 调用 `StartHost()` + 加载 GameLevel
- **创建房间按钮** → 调用 `StartHost()`
- **加入房间按钮** → 显示 IP 输入框 + 确认按钮
- **IP 输入框** (TMP_InputField)

### 9.2 游戏内 HUD

在 `GameLevel.unity` 创建 HUD Canvas:

```
HUD (Canvas - Screen Space Overlay)
├── Crosshair (Image)                     # 准星
├── HealthBar (Slider)                    # 生命值
├── AmmoDisplay (TMP_Text)               # 弹药 (30/30)
├── ScoreDisplay (TMP_Text)              # 积分
├── Timer (TMP_Text)                     # 剩余时间
├── CaptureProgress (Slider)             # 占点进度 (仅占点模式)
├── Minimap (RawImage)                   # 小地图
└── KillFeed (ScrollView)                # 击杀信息
```

```csharp
// GameLogic/UI/HUD.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUD : MonoBehaviour
{
    [SerializeField] private Slider _healthBar;
    [SerializeField] private TMP_Text _ammoText;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _timerText;
    [SerializeField] private Slider _captureProgress;

    private void Start()
    {
        var player = NetworkManager.Singleton.LocalClient
            .PlayerObject;
        var health = player.GetComponent<PlayerHealth>();

        health.OnHealthChanged += (current, max) =>
        {
            _healthBar.value = current / max;
        };
    }

    public void UpdateAmmo(int current, int max)
    {
        _ammoText.text = $"{current}/{max}";
    }

    public void UpdateTimer(float remaining)
    {
        int minutes = Mathf.FloorToInt(remaining / 60);
        int seconds = Mathf.FloorToInt(remaining % 60);
        _timerText.text = $"{minutes:00}:{seconds:00}";
    }

    public void ShowCaptureProgress(float progress)
    {
        _captureProgress.gameObject.SetActive(progress > 0);
        _captureProgress.value = progress;
    }
}
```

### 9.3 计分板 / 游戏结束面板

```csharp
// GameLogic/UI/GameOverPanel.cs
using UnityEngine;
using TMPro;

public class GameOverPanel : MonoBehaviour
{
    [SerializeField] private GameObject _panelRoot;
    [SerializeField] private TMP_Text _resultTitle;
    [SerializeField] private Transform _rankingContainer;
    [SerializeField] private GameObject _rankingEntryPrefab;

    private void Start()
    {
        EventBus.SubscribeClient<GameOverEvent>(OnGameOver);
        _panelRoot.SetActive(false);
    }

    private void OnGameOver(GameOverEvent evt)
    {
        _panelRoot.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        // 填充排名数据...
    }

    private void OnDestroy()
    {
        EventBus.UnsubscribeClient<GameOverEvent>(OnGameOver);
    }
}
```

---

## 10. Phase 8: 美术与音效整合

> 注: 此阶段可以用临时资源 (方块人、胶囊体) 代替，不影响玩法验证。

### 10.1 美术资源规格 (Demo 阶段)

| 资源 | 规格建议 | 临时替代 |
|------|----------|----------|
| 玩家角色 | 1-2K 面, Humanoid Rig | Unity 自带 Capsule |
| 武器模型 | 500-1K 面 | Cube |
| 敌人模型 | 1-2K 面 | 不同颜色的 Capsule |
| 场景 | ProBuilder 搭建 | 基本几何体 |
| 粒子特效 | URP Shader Graph + VFX Graph | 默认粒子 |

### 10.2 音效清单

| 音效 | 触发条件 |
|------|----------|
| 脚步声 | 玩家移动 |
| 枪声 | 每种武器开火 |
| 弹壳落地 | 射击后 (子弹类型武器) |
| 命中反馈 | 子弹击中敌人 |
| 受伤 | 玩家/敌人受击 |
| 击杀确认 | 击杀敌人 |
| 占领成功 | 点位变为友方 |
| 点位警报 | 点位变为敌对 |
| 复活 | 玩家复活 |
| 游戏结束 | 胜利/失败 |
| BGM | 游戏进行中循环 |

### 10.3 动画清单

| 动画 | 说明 |
|------|------|
| Idle | 待机 |
| Walk | 行走 |
| Sprint | 奔跑 |
| Fire | 射击 (每种武器不同) |
| Reload | 换弹 |
| Hit | 受击 |
| Death | 死亡 |
| Capture | 占领点位 (手势/蹲下) |

> 推荐使用 Mixamo 获取临时动画资源，或使用 Unity Asset Store 的免费动画包。

---

## 11. Phase 9: 打磨与优化

### 11.1 性能优化

| 优化项 | 方法 |
|--------|------|
| 遮挡剔除 | Window > Rendering > Occlusion Culling |
| LOD | 为角色/敌人模型设置 LOD Group |
| 对象池 | 子弹、特效、敌人使用对象池减少 GC |
| URP 优化 | 减少实时光源数量，使用烘焙光照 |
| 网络带宽 | 合理设置 `NetworkTransform` 的插值/更新频率 |
| Addressables | 后期引入，按需加载资源 |

### 11.2 对象池实现

```csharp
// GameLogic/Core/ObjectPool.cs
using System.Collections.Generic;
using UnityEngine;

public class ObjectPool : MonoBehaviour
{
    [SerializeField] private GameObject _prefab;
    [SerializeField] private int _initialSize = 20;

    private Queue<GameObject> _pool = new();

    private void Awake()
    {
        for (int i = 0; i < _initialSize; i++)
            CreateNew();
    }

    private void CreateNew()
    {
        var obj = Instantiate(_prefab, transform);
        obj.SetActive(false);
        _pool.Enqueue(obj);
    }

    public GameObject Get()
    {
        if (_pool.Count == 0) CreateNew();
        var obj = _pool.Dequeue();
        obj.SetActive(true);
        return obj;
    }

    public void Return(GameObject obj)
    {
        obj.SetActive(false);
        obj.transform.SetParent(transform);
        _pool.Enqueue(obj);
    }
}
```

### 11.3 URP 后处理 (Post Processing)

1. 在场景中创建 `Volume` (GameObject > Volume > Global Volume)
2. 添加以下效果 (按需):
   - **Bloom** — 枪口火焰、爆炸辉光
   - **Color Adjustments** — 整体画面色调
   - **Vignette** — 画面边缘压暗
   - **Depth of Field** — 瞄准时模糊背景 (可选)

### 11.4 构建测试

```
File > Build Settings > Build
```

选择 `Windows, Mac, Linux` 平台，勾选 `Development Build` 方便调试。

**联机测试方法**:
1. Build 一个客户端版本
2. Editor 中运行 Host
3. 启动 Build 版本作为 Client 连接

---

## 12. 附录: 类设计参考

### 12.1 需要创建的核心类汇总

```
GameLogic/Core/
├── AppMain.cs                 # 启动引导
├── GameManager.cs              # 游戏状态管理 (NetworkBehaviour)
├── CustomNetworkManager.cs     # 网络管理器
├── EventBus.cs                 # 事件总线 (static, Server/Client 上下文感知)
├── SceneLoader.cs             # 场景加载器 (static, 封装 Unity + NGO 场景加载)
└── ObjectPool.cs              # 对象池

GameLogic/Gameplay/Player/
├── PlayerController.cs         # 玩家移动/旋转 (NetworkBehaviour)
├── PlayerHealth.cs            # 玩家生命值 (NetworkBehaviour)
├── PlayerInventory.cs         # 武器背包 (NetworkBehaviour)
├── PlayerAnimator.cs          # 动画控制
└── PlayerNetworkSetup.cs      # 网络初始化/权限设置

GameLogic/Gameplay/Weapon/
├── WeaponData.cs              # 武器配置 (ScriptableObject)
├── WeaponBase.cs              # 武器基类 (NetworkBehaviour)
└── WeaponRecoil.cs            # 后坐力

GameLogic/Gameplay/Enemy/
├── EnemyData.cs               # 敌人配置 (ScriptableObject)
├── EnemyAI.cs                 # 敌人AI状态机 (NetworkBehaviour)
└── EnemySpawnManager.cs       # 敌人生成管理 (NetworkBehaviour)

GameLogic/Gameplay/Projectile/
└── Bullet.cs                  # 子弹 (NetworkBehaviour)

GameLogic/Gameplay/Point/
└── CapturePoint.cs            # 地图点位 (NetworkBehaviour)

GameLogic/Gameplay/GameMode/
├── GameModeBase.cs            # 游戏模式基类 (NetworkBehaviour)
├── CapturePointMode.cs        # 占点模式
└── ScoreMode.cs              # 积分模式

GameLogic/Gameplay/Combat/
└── IDamageable.cs             # 伤害接口

GameLogic/UI/
├── MainMenu.cs                # 主菜单
├── HUD.cs                     # 游戏HUD
├── Scoreboard.cs              # 计分板
└── GameOverPanel.cs           # 结算面板
```

### 12.2 通信方式汇总

| 层 | 事件 | 结构体 | 通信方式 |
|----|------|--------|----------|
| Server | 游戏状态变化 | `GameStateChangedEvent` | `EventBus.PublishServer` (GameManager → EnemySpawnManager) |
| Server | 玩家死亡 | `PlayerDeathEvent` | `EventBus.PublishServer` (PlayerHealth → GameMode) |
| Server | 敌人死亡 | `EnemyDeathEvent` | `EventBus.PublishServer` (EnemyAI → GameMode) |
| Server | 点位被占领 | `PointCapturedEvent` | `EventBus.PublishServer` (CapturePoint → GameMode) |
| Client | 游戏结束 | `GameOverEvent` | `ClientRpc` → `EventBus.PublishClient` (GameManager → UI) |
| Client | 玩家复活 | — | `ClientRpc` (GameMode → 指定客户端) |
| Client | 射击/命中特效 | — | `ClientRpc` (WeaponBase → 所有客户端) |

> **两层 EventBus + NGO RPC 的分工**: Server 层事件通过 `EventBus.PublishServer` 在服务器组件间解耦通信；跨网络消息走 NGO RPC；RPC 到达客户端后在回调中通过 `EventBus.PublishClient` 触发本地 UI 响应。

### 12.3 推荐的开发顺序

```
Week 1:  Phase 0 + Phase 1  → URP配置, AppMain, EventBus, GameManager, SceneLoader
Week 2:  Phase 2            → 玩家控制器, 摄像机, 生命值
Week 3:  Phase 3            → 武器系统, 射击/换弹, 子弹
Week 4:  Phase 4            → 敌人AI, 生成器
Week 5:  Phase 5            → 点位系统, 游戏模式
Week 6:  Phase 6            → 网络同步联调, 局域网测试
Week 7:  Phase 7            → UI系统 (HUD, 菜单, 结算)
Week 8:  Phase 8 + Phase 9  → 美术音效替换, 优化, 打磨
```

### 12.4 关键注意事项

1. **所有游戏逻辑在 Server 端执行** — 包括伤害计算、AI 移动、点位状态切换，这是 Host 模式的核心原则
2. **每新建一个场景, 立即加入 Build Settings** — 避免后期发现场景无法加载
3. **ScriptableObject 用于数据配置, 不要存运行时状态** — 武器参数、敌人属性等用 SO, 运行时血量、位置等用 NetworkVariable
4. **先跑通单机再搞联机** — 单机 = Host，代码流程完全一致，所以单机能跑通就意味着 Host 模式能跑通
5. **Cinemachine 的 Brain 要放在 Main Camera 上** — 且 Main Camera 标签必须是 `MainCamera`
6. **URP 的 Asset 要正确挂载** — `Project Settings > Graphics > Scriptable Render Pipeline Settings`，否则渲染效果不生效
7. **使用 `NetworkBehaviour` 而非 `MonoBehaviour`** — 所有需要网络同步的组件都应继承 `NetworkBehaviour`
8. **警惕 `[ServerRpc]` 的调用方** — 默认只有 Owner 能调用 ServerRpc，若需非 Owner 调用，加 `RequireOwnership = false`
9. **后期扩展建议** — 引入 Addressables 做资源热更新；引入 Unity 的 Localization 包做多语言；引入 Unity Gaming Services (UGS) 做远程联机

---

> **编写日期**: 2026-05-04
> **下一阶段**: 按照 Phase 0 → Phase 1 顺序开始开发，Phase 0 的 URP 配置为当前最优先任务。
