// Desc: TPS 玩家控制器
// Func : 处理玩家移动、旋转、跳跃和重力。
//        使用 CharacterController 驱动移动，摄像机相对方向输入，通过 NetworkTransform 组件同步位置。
//        本地 Owner 才有控制权，非 Owner 仅同步 Transform。
// Time: 2026-05-21

using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float _walkSpeed = 5f;
    [SerializeField] private float _sprintSpeed = 8f;
    [SerializeField] private float _rotationSmoothTime = 0.1f;
    [SerializeField] private float _acceleration = 20f;

    [Header("Jump & Gravity")]
    [SerializeField] private float _jumpHeight = 1.5f;
    [SerializeField] private float _gravityMultiplier = 2f;

    [Header("Ground Check")]
    [SerializeField] private float _groundCheckRadius = 0.25f;
    [SerializeField] private float _groundCheckOffset = 0.1f;
    [SerializeField] private LayerMask _groundLayer = 1;

    private CharacterController _characterController;
    private PlayerInput _playerInput;
    private PlayerAnimator _playerAnimator;

    // 输入状态
    private Vector2 _moveInput;
    private bool _sprintInput;

    // 运动状态
    private Vector3 _currentVelocity;
    private float _velocityY;
    private bool _isGrounded;
    private float _rotationVelocity;

    public Vector3 CurrentVelocity => _currentVelocity;
    public bool IsGrounded => _isGrounded;

    public override void OnNetworkSpawn()
    {
        _characterController = GetComponent<CharacterController>();
        _playerAnimator = GetComponent<PlayerAnimator>();

        if (!IsOwner)
        {
            _characterController.enabled = false;
            enabled = false;
            return;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        _playerInput = GetComponent<PlayerInput>();
        _playerInput.actions["Move"].performed += OnMove;
        _playerInput.actions["Move"].canceled += OnMove;
        _playerInput.actions["Sprint"].performed += OnSprint;
        _playerInput.actions["Sprint"].canceled += OnSprint;
        _playerInput.actions["Jump"].performed += OnJump;
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner || _playerInput == null) return;

        _playerInput.actions["Move"].performed -= OnMove;
        _playerInput.actions["Move"].canceled -= OnMove;
        _playerInput.actions["Sprint"].performed -= OnSprint;
        _playerInput.actions["Sprint"].canceled -= OnSprint;
        _playerInput.actions["Jump"].performed -= OnJump;
    }

    private void OnMove(InputAction.CallbackContext ctx) =>
        _moveInput = ctx.ReadValue<Vector2>();

    private void OnSprint(InputAction.CallbackContext ctx) =>
        _sprintInput = ctx.performed;

    private void OnJump(InputAction.CallbackContext ctx)
    {
        if (_isGrounded)
            _velocityY = Mathf.Sqrt(_jumpHeight * -2f * Physics.gravity.y * _gravityMultiplier);
    }

    private void Update()
    {
        if (!IsOwner) return;

        GroundCheck();
        ApplyGravity();
        Move();
    }

    private void GroundCheck()
    {
        var sphereCenter = transform.position + Vector3.down * _groundCheckOffset;
        _isGrounded = Physics.CheckSphere(sphereCenter, _groundCheckRadius, _groundLayer);

        if (_isGrounded && _velocityY < 0)
            _velocityY = -2f;
    }

    private void ApplyGravity()
    {
        if (!_isGrounded)
            _velocityY += Physics.gravity.y * _gravityMultiplier * Time.deltaTime;
    }

    private void Move()
    {
        var cameraTransform = Camera.main.transform;
        var forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        var right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;

        var inputDir = (forward * _moveInput.y + right * _moveInput.x).normalized;

        var targetSpeed = _sprintInput ? _sprintSpeed : _walkSpeed;
        var targetVelocity = inputDir * targetSpeed;

        _currentVelocity = Vector3.Lerp(
            _currentVelocity,
            targetVelocity,
            _acceleration * Time.deltaTime
        );

        _characterController.Move(_currentVelocity * Time.deltaTime);
        _characterController.Move(Vector3.up * _velocityY * Time.deltaTime);

        if (inputDir != Vector3.zero)
        {
            var targetRotation = Quaternion.LookRotation(inputDir);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                Time.deltaTime / _rotationSmoothTime
            );
        }

        // 驱动动画
        if (_playerAnimator != null)
        {
            var localVelocity = transform.InverseTransformDirection(_currentVelocity);
            _playerAnimator.SetMove(
                speed: _currentVelocity.magnitude,
                velocityX: localVelocity.x,
                velocityY: localVelocity.z,
                isGrounded: _isGrounded
            );
        }
    }
}
