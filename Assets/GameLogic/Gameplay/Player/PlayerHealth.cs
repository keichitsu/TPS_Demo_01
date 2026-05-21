// Desc: 玩家生命值（服务器权威）
// Func : 管理玩家血量，服务器端计算伤害并通过 NetworkVariable 同步到客户端。死亡时发布 PlayerDeathEvent
// Time: 2026-05-21

using Unity.Netcode;
using UnityEngine;

public class PlayerHealth : NetworkBehaviour, IDamageable
{
    [SerializeField] private float _maxHealth = 100f;

    private NetworkVariable<float> _currentHealth = new();

    public float MaxHealth => _maxHealth;
    public float CurrentHealth => _currentHealth.Value;
    public bool IsDead => _currentHealth.Value <= 0;

    public event System.Action OnDeath;
    public event System.Action<float, float> OnHealthChanged;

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

    public void TakeDamage(float damage, ulong attackerId)
    {
        TakeDamageServerRpc(damage, attackerId);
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

    [ServerRpc(RequireOwnership = false)]
    public void ResetHealthServerRpc()
    {
        _currentHealth.Value = _maxHealth;
    }
}

public struct PlayerDeathEvent
{
    public ulong VictimId;
    public ulong AttackerId;
}
