// Desc: 武器背包系统
// Func : 管理玩家持有的武器列表、当前武器切换、射击/换弹输入处理。
//        Server 端权威生成武器，ClientRpc 同步切换状态。
// Time: 2026-05-21

using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInventory : NetworkBehaviour
{
    [SerializeField] private List<WeaponBase> _startingWeapons = new();
    [SerializeField] private Transform _weaponSocket;

    private NetworkList<ulong> _weaponIds = new();
    private NetworkVariable<int> _currentWeaponIndex = new(0);

    private List<WeaponBase> _weapons = new();
    private PlayerInput _playerInput;

    public WeaponBase CurrentWeapon => _weapons.Count > 0
        ? _weapons[_currentWeaponIndex.Value] : null;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            foreach (var prefab in _startingWeapons)
            {
                var weaponInstance = Instantiate(prefab, _weaponSocket);
                var netObj = weaponInstance.GetComponent<NetworkObject>();
                netObj.SpawnWithOwnership(OwnerClientId);
                _weaponIds.Add(netObj.NetworkObjectId);
                _weapons.Add(weaponInstance);
            }
        }

        if (IsOwner)
        {
            _playerInput = GetComponent<PlayerInput>();
            if (_playerInput != null)
            {
                _playerInput.actions["Fire"].performed += OnFire;
                _playerInput.actions["Reload"].performed += OnReload;
                _playerInput.actions["SwitchWeapon"].performed += OnSwitchWeapon;
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner && _playerInput != null)
        {
            _playerInput.actions["Fire"].performed -= OnFire;
            _playerInput.actions["Reload"].performed -= OnReload;
            _playerInput.actions["SwitchWeapon"].performed -= OnSwitchWeapon;
        }
    }

    // ==================== 输入回调 ====================

    private void OnFire(InputAction.CallbackContext ctx)
    {
        if (CurrentWeapon == null || !IsOwner) return;

        var camera = Camera.main;
        if (camera == null) return;

        var fireOrigin = camera.transform.position;
        var fireDir = camera.transform.forward;

        CurrentWeapon.Fire(fireDir, fireOrigin);
    }

    private void OnReload(InputAction.CallbackContext ctx)
    {
        CurrentWeapon?.Reload();
    }

    private void OnSwitchWeapon(InputAction.CallbackContext ctx)
    {
        var val = ctx.ReadValue<float>();
        int dir = val > 0 ? 1 : -1;
        int newIndex = (_currentWeaponIndex.Value + dir) % _weapons.Count;
        if (newIndex < 0) newIndex = _weapons.Count - 1;
        SwitchWeaponServerRpc(newIndex);
    }

    // ==================== 武器切换 ====================

    [ServerRpc]
    public void SwitchWeaponServerRpc(int index)
    {
        if (index < 0 || index >= _weapons.Count) return;
        _currentWeaponIndex.Value = index;
        SwitchWeaponClientRpc(index);
    }

    [ClientRpc]
    private void SwitchWeaponClientRpc(int index)
    {
        for (int i = 0; i < _weapons.Count; i++)
            _weapons[i].gameObject.SetActive(i == index);
    }
}
