// Desc: 游戏状态管理器
// Func : 管理 Waiting/Countdown/Playing/GameOver 四阶段游戏状态机，通过 NetworkVariable + ClientRpc 在 Host 和 Client 间同步状态和事件
// Time: 2026-05-04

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
        if (Instance != null)
        {
            GetComponent<NetworkObject>().Despawn();
            return;
        }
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
        // 通过 ClientRpc 通知所有客户端游戏结束（UI 弹窗等）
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

public struct GameOverEvent
{

}
