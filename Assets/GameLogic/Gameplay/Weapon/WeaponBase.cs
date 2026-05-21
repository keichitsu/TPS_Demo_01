// Desc: 武器基类
// Func : 服务器权威的武器逻辑。支持 Hitscan（射线）和 Projectile（子弹生成）两种模式，
//        处理射击、换弹、弹药管理，通过 ClientRpc 同步射击特效到所有客户端。
//        Auto/Semi/Burst 三种开火模式。
// Time: 2026-05-21

using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class WeaponBase : NetworkBehaviour
{
    [SerializeField] protected WeaponData _data;
    [SerializeField] protected Transform _firePoint;
    [SerializeField] protected ParticleSystem _muzzleFlash;
    [SerializeField] protected AudioSource _fireSound;

    private NetworkVariable<int> _currentAmmo = new();
    private NetworkVariable<bool> _isReloading = new();

    protected float _lastFireTime;
    private int _burstCount;

    public WeaponData Data => _data;
    public int CurrentAmmo => _currentAmmo.Value;
    public bool IsReloading => _isReloading.Value;
    public float ReloadProgress => _data != null && _isReloading.Value
        ? Mathf.Clamp01(1f - (_lastReloadEnd - Time.time) / _data.ReloadTime)
        : 0f;

    private float _lastReloadEnd;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            _currentAmmo.Value = _data.MagazineSize;

        _currentAmmo.OnValueChanged += (oldVal, newVal) =>
            OnAmmoChanged?.Invoke(newVal, _data.MagazineSize);

        _isReloading.OnValueChanged += (oldVal, newVal) =>
            OnReloadChanged?.Invoke(newVal);
    }

    public event System.Action<int, int> OnAmmoChanged;
    public event System.Action<bool> OnReloadChanged;

    // ==================== 公共 API（客户端调用） ====================

    public virtual bool CanFire()
    {
        return !_isReloading.Value
            && _currentAmmo.Value > 0
            && Time.time - _lastFireTime >= _data.FireRate;
    }

    /// <summary>由 PlayerInventory 调用，请求射击</summary>
    public void Fire(Vector3 direction, Vector3 origin)
    {
        if (!CanFire()) return;

        _lastFireTime = Time.time;

        if (_data.Type == WeaponType.Projectile)
        {
            if (_data.BulletPrefab != null)
                FireProjectileServerRpc(direction, origin);
        }
        else
        {
            FireHitscanServerRpc(direction, origin);
        }
    }

    public void Reload()
    {
        if (_isReloading.Value) return;
        ReloadServerRpc();
    }

    // ==================== ServerRpc ====================

    [ServerRpc]
    private void FireHitscanServerRpc(Vector3 direction, Vector3 origin)
    {
        if (!CanFireServer()) return;
        ConsumeAmmo();

        var finalDir = ApplySpread(direction);

        if (Physics.Raycast(origin, finalDir, out var hit, _data.Range))
        {
            var damageable = hit.collider.GetComponentInParent<IDamageable>();
            if (damageable != null)
                damageable.TakeDamage(_data.Damage, OwnerClientId);

            // 命中特效
            HitEffectClientRpc(hit.point, hit.normal);
        }

        FireEffectClientRpc();
    }

    [ServerRpc]
    private void FireProjectileServerRpc(Vector3 direction, Vector3 origin)
    {
        if (!CanFireServer()) return;
        ConsumeAmmo();

        var finalDir = ApplySpread(direction);
        var bullet = Instantiate(_data.BulletPrefab, origin, Quaternion.LookRotation(finalDir));
        var bulletObj = bullet.GetComponent<NetworkObject>();
        bulletObj.Spawn();
        bulletObj.TrySetParent(NetworkObject, false);

        var bulletScript = bullet.GetComponent<Bullet>();
        if (bulletScript != null)
            bulletScript.Initialize(finalDir, _data.Damage, OwnerClientId, _data.BulletSpeed);

        FireEffectClientRpc();
    }

    [ServerRpc]
    private void ReloadServerRpc()
    {
        if (_isReloading.Value) return;
        StartCoroutine(ReloadRoutine());
    }

    // ==================== ClientRpc ====================

    [ClientRpc]
    private void FireEffectClientRpc()
    {
        _muzzleFlash?.Play();
        _fireSound?.Play();
    }

    [ClientRpc]
    private void HitEffectClientRpc(Vector3 point, Vector3 normal)
    {
        // 后续接入命中 VFX / 弹孔
    }

    // ==================== Server 内部 ====================

    private bool CanFireServer()
    {
        return !_isReloading.Value
            && _currentAmmo.Value > 0
            && Time.time - _lastFireTime >= _data.FireRate
            && (_data.FireMode != FireMode.Burst || _burstCount < 3);
    }

    private void ConsumeAmmo()
    {
        _currentAmmo.Value--;

        if (_data.FireMode == FireMode.Burst)
        {
            _burstCount++;
            if (_burstCount >= 3 || _currentAmmo.Value <= 0)
                _burstCount = 0;
        }
    }

    private Vector3 ApplySpread(Vector3 direction)
    {
        if (_data.Spread <= 0f) return direction;

        var rand = Random.insideUnitSphere * _data.Spread;
        return (direction + rand).normalized;
    }

    private IEnumerator ReloadRoutine()
    {
        _isReloading.Value = true;
        _lastReloadEnd = Time.time + _data.ReloadTime;

        yield return new WaitForSeconds(_data.ReloadTime);

        _currentAmmo.Value = _data.MagazineSize;
        _isReloading.Value = false;
    }
}
