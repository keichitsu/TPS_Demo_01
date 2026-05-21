// Desc: 玩家动画控制器
// Func : 接收 PlayerController 和 PlayerHealth 的运动/状态数据，驱动 Animator 参数。
//        需要配合 Animator Controller 使用（参数: MoveSpeed, VelocityX, VelocityY, IsGrounded, Dead）
// Time: 2026-05-21

using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnimator : NetworkBehaviour
{
    [SerializeField] private Animator _animator;

    private static readonly int MoveSpeedParam = Animator.StringToHash("MoveSpeed");
    private static readonly int VelocityXParam = Animator.StringToHash("VelocityX");
    private static readonly int VelocityYParam = Animator.StringToHash("VelocityY");
    private static readonly int IsGroundedParam = Animator.StringToHash("IsGrounded");
    private static readonly int DeadParam = Animator.StringToHash("Dead");

    private PlayerHealth _health;
    private bool _isDead;

    private void Awake()
    {
        if (_animator == null)
            _animator = GetComponent<Animator>();

        _health = GetComponent<PlayerHealth>();
    }

    private void Start()
    {
        if (_health != null)
            _health.OnDeath += OnDeath;
    }

    /// <summary>每帧由 PlayerController 调用</summary>
    public void SetMove(float speed, float velocityX, float velocityY, bool isGrounded)
    {
        if (_isDead) return;

        _animator.SetFloat(MoveSpeedParam, speed);
        _animator.SetFloat(VelocityXParam, velocityX);
        _animator.SetFloat(VelocityYParam, velocityY);
        _animator.SetBool(IsGroundedParam, isGrounded);
    }

    private void OnDeath()
    {
        _isDead = true;
        _animator.SetTrigger(DeadParam);
    }

    private void OnDestroy()
    {
        if (_health != null)
            _health.OnDeath -= OnDeath;
    }
}
