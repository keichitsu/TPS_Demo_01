// Desc: 子弹投射物
// Func : 用于 Projectile 类型武器的物理子弹。Server 端生成后沿指定方向飞行，碰撞时造成伤害并销毁。
//        通过 NetworkObject.Despawn 正确清理网络对象。
// Time: 2026-05-21

using System.Collections;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(NetworkObject))]
public class Bullet : NetworkBehaviour
{
    [SerializeField] private float _damage = 10f;
    [SerializeField] private float _lifetime = 5f;
    [SerializeField] private ParticleSystem _impactEffect;

    private Rigidbody _rigidbody;
    private ulong _ownerId;
    private bool _initialized;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
    }

    public void Initialize(Vector3 direction, float damage, ulong ownerId, float speed)
    {
        _damage = damage;
        _ownerId = ownerId;
        _rigidbody.velocity = direction.normalized * speed;
        _initialized = true;

        if (IsServer)
            StartCoroutine(AutoDespawn());
    }

    private IEnumerator AutoDespawn()
    {
        yield return new WaitForSeconds(_lifetime);
        if (IsServer)
            Despawn();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || !_initialized) return;

        // 不伤害发射者
        var otherNetObj = other.GetComponentInParent<NetworkObject>();
        if (otherNetObj != null && otherNetObj.OwnerClientId == _ownerId)
            return;

        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null)
            damageable.TakeDamage(_damage, _ownerId);

        ImpactClientRpc();
        Despawn();
    }

    [ClientRpc]
    private void ImpactClientRpc()
    {
        if (_impactEffect != null)
            _impactEffect.Play();
    }

    private void Despawn()
    {
        // 防止重复销毁
        StopAllCoroutines();
        GetComponent<NetworkObject>().Despawn();
    }
}
