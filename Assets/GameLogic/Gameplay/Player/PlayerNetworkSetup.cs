// Desc: 玩家网络初始化
// Func : 处理 NetworkObject 生成时的初始化逻辑：
//        1. 注册到 NetworkManager 的 PlayerObject
//        2. 所有权控制（只有 Owner 激活 CharacterController 和 PlayerInput）
//        3. 为远程客户端禁用控制组件
// Time: 2026-05-21

using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerNetworkSetup : NetworkBehaviour
{
    [SerializeField] private GameObject[] _ownerOnlyObjects;

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            // 本地玩家：激活所有控制组件
            foreach (var obj in _ownerOnlyObjects)
                obj.SetActive(true);
        }
        else
        {
            // 远程玩家：禁用输入和控制组件
            var playerInput = GetComponent<PlayerInput>();
            if (playerInput != null)
                playerInput.enabled = false;

            var playerController = GetComponent<PlayerController>();
            if (playerController != null)
                playerController.enabled = false;

            foreach (var obj in _ownerOnlyObjects)
                obj.SetActive(false);
        }
    }
}
