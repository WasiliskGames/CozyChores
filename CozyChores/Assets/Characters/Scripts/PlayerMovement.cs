using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInputReader))]
public sealed class PlayerMovement : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private Transform direction;

    [Header("Movement Settings")] [SerializeField, Min(0f)]
    private float moveSpeed = 4.3f;

    [SerializeField, Min(0f)] private float rotationSpeed = 480f;
    [SerializeField, Range(0f, 180f)] private float moveAngle = 50f;

    [Header("Snow Movement")]
    [SerializeField, Min(0f)] private float slowdownStartDepth = 0.1f;
    [SerializeField, Min(0f)] private float fullSlowdownDepth = 0.7f;
    [SerializeField, Range(0.1f, 1f)] private float deepSnowSpeedMultiplier = 0.5f;

    [Header("Gravity Settings")] [SerializeField]
    private float gravity = -20f;

    [SerializeField] private float groundedVelocity = -2f;

    private CharacterController _controller;
    private PlayerInputReader _inputReader;
    private SnowSurface _snowSurface;

    private float _verticalVelocity;

    public float SnowResistance { get; private set; }
    public float SnowSpeedMultiplier => Mathf.Lerp(1f, deepSnowSpeedMultiplier, SnowResistance);

    public Vector3 Forward => direction.forward;

    public Vector3 Velocity => _controller.velocity;

    public bool IsMoving => Velocity.x * Velocity.x + Velocity.z * Velocity.z > 0.001f;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _inputReader = GetComponent<PlayerInputReader>();

        if (TryGetComponent(out PlayerShovel shovel))
            _snowSurface = shovel.Surface;
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        Vector3 moveDirection = GetMoveDirection();

        Rotate(moveDirection, deltaTime);
        ApplyGravity(deltaTime);
        Move(moveDirection, deltaTime);
    }

    private Vector3 GetMoveDirection()
    {
        Vector2 input = _inputReader.MoveInput;
        Vector3 moveDirection = new Vector3(input.x, 0f, input.y);

        return Vector3.ClampMagnitude(moveDirection, 1f);
    }

    private void Rotate(Vector3 moveDirection, float deltaTime)
    {
        if (moveDirection.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);

        direction.rotation = Quaternion.RotateTowards(direction.rotation, targetRotation, rotationSpeed * deltaTime);
    }

    private void ApplyGravity(float deltaTime)
    {
        if (_controller.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = groundedVelocity;
        else
            _verticalVelocity += gravity * deltaTime;
    }

    private float GetSnowResistance()
    {
        if (_snowSurface == null || !_snowSurface.isActiveAndEnabled)
            return 0f;

        float depth = _snowSurface.GetSnowDepth(transform.position);
        float endDepth = Mathf.Max(fullSlowdownDepth, slowdownStartDepth + 0.001f);
        return Mathf.InverseLerp(slowdownStartDepth, endDepth, depth);
    }

    private void Move(Vector3 moveDirection, float deltaTime)
    {
        float angle = Vector3.Angle(direction.forward, moveDirection);

        if (angle > moveAngle)
            moveDirection = Vector3.zero;

        SnowResistance = moveDirection.sqrMagnitude > 0f ? GetSnowResistance() : 0f;
        Vector3 velocity = moveDirection * (moveSpeed * SnowSpeedMultiplier);

        velocity.y = _verticalVelocity;

        _controller.Move(velocity * deltaTime);
    }
}