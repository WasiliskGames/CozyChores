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

    [Header("Shovel Load")]
    [SerializeField, Range(0.1f, 1f)] private float fullShovelSpeedMultiplier = 0.7f;

    [Header("Gravity Settings")] [SerializeField]
    private float gravity = -20f;

    [SerializeField] private float groundedVelocity = -2f;

    private CharacterController _controller;
    private PlayerInputReader _inputReader;
    private PlayerShovel _shovel;
    private SnowSurface _snowSurface;

    private SnowSlideRide _slide;
    private float _verticalVelocity;
    private bool _directionVisible;
    private bool _hiddenForActivity;

    public bool Riding => _inputReader.Riding;

    public float SnowResistance { get; private set; }
    public float SnowSpeedMultiplier => Mathf.Lerp(1f, deepSnowSpeedMultiplier, SnowResistance);

    public Vector3 Forward => direction.forward;

    public Vector3 Velocity => Riding ? Vector3.zero : _controller.velocity;

    public bool IsMoving => Velocity.x * Velocity.x + Velocity.z * Velocity.z > 0.001f;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _inputReader = GetComponent<PlayerInputReader>();

        if (TryGetComponent(out SnowThrower thrower))
            _slide = thrower.FindSlide();

        if (TryGetComponent(out _shovel))
            _snowSurface = _shovel.Surface;
    }

    private void Update()
    {
        if (_inputReader.UsingHands && !_hiddenForActivity && direction != transform && direction.gameObject.activeSelf)
        {
            direction.gameObject.SetActive(false);
            _hiddenForActivity = true;
        }
        else if (!_inputReader.UsingHands && _hiddenForActivity)
        {
            direction.gameObject.SetActive(true);
            _hiddenForActivity = false;
        }

        float deltaTime = Time.deltaTime;
        if (UpdateRide(deltaTime))
            return;

        Vector3 moveDirection = GetMoveDirection();

        Rotate(moveDirection, deltaTime);
        ApplyGravity(deltaTime);
        Move(moveDirection, deltaTime);
    }

    private bool UpdateRide(float deltaTime)
    {
        _inputReader.CanRide = !_inputReader.UsingHands && _slide != null && _slide.CanRide(_controller) && (_shovel == null || !_shovel.IsThrowing);
        if (_inputReader.CanRide && _inputReader.InteractPressed)
        {
            _slide.BeginRide(_controller);
            _inputReader.Riding = true;
            _inputReader.CanRide = false;
            _directionVisible = direction.gameObject.activeSelf;
            direction.rotation = Quaternion.LookRotation(-_slide.transform.forward);
            if (direction.IsChildOf(transform) && direction != transform)
                direction.gameObject.SetActive(false);

            SnowResistance = 0f;
            _verticalVelocity = groundedVelocity;
        }

        if (!Riding)
            return false;

        if (_slide == null || !_slide.Ride(_controller, deltaTime))
            EndRide();

        return true;
    }

    private void EndRide()
    {
        _inputReader.Riding = false;
        if (direction != null && _directionVisible)
            direction.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (_inputReader == null)
            return;

        if (_hiddenForActivity && direction != null)
        {
            direction.gameObject.SetActive(true);
            _hiddenForActivity = false;
        }

        _inputReader.CanRide = false;
        if (!Riding)
            return;

        if (_slide != null)
            _slide.StopRide();

        EndRide();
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
        float loadMultiplier = _shovel == null ? 1f : Mathf.Lerp(1f, fullShovelSpeedMultiplier, _shovel.FillRatio);
        if (_inputReader.Carrying)
            loadMultiplier = fullShovelSpeedMultiplier;

        Vector3 velocity = moveDirection * (moveSpeed * SnowSpeedMultiplier * loadMultiplier);

        velocity.y = _verticalVelocity;

        if (_slide != null)
            _slide.Walk(_controller, velocity * deltaTime);
        else
            _controller.Move(velocity * deltaTime);
    }
}