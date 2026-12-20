using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Animator))]
public sealed class HeroVisual : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private Transform facing;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private SpriteRenderer leftLeg;
    [SerializeField] private SpriteRenderer rightLeg;
    [SerializeField] private SpriteRenderer scarf;
    [SerializeField] private Transform leftShoulder;
    [SerializeField] private Transform rightShoulder;
    [SerializeField] private Transform leftHip;
    [SerializeField] private Transform rightHip;
    [SerializeField] private SortingGroup leftArm;
    [SerializeField] private SortingGroup rightArm;

    [Header("Views")]
    [SerializeField] private Sprite[] bodyViews;
    [SerializeField] private Sprite[] legViews;

    [Header("Walking")]
    [SerializeField, Min(0.01f)] private float referenceSpeed = 4.3f;

    private static readonly int Moving = Animator.StringToHash("Moving");
    private static readonly int Side = Animator.StringToHash("Side");
    private static readonly int Speed = Animator.StringToHash("Speed");

    private static readonly int Snow = Animator.StringToHash("Snow");

    private Animator _animator;
    private int _lastDirection = int.MinValue;
    private float _shoulderWidth;
    private float _stance;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _shoulderWidth = rightShoulder.localPosition.x;
        _stance = rightHip.localPosition.x;
    }

    private void Update()
    {
        if (movement == null)
            return;

        Vector3 velocity = movement.Velocity;
        float speed = new Vector2(velocity.x, velocity.z).magnitude;
        _animator.SetBool(Moving, movement.IsMoving);
        float normalizedSpeed = speed / (referenceSpeed * movement.SnowSpeedMultiplier);
        _animator.SetFloat(Speed, Mathf.Clamp(normalizedSpeed, 0.5f, 1.5f));
        _animator.SetFloat(Snow, movement.SnowResistance, 0.12f, Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (viewCamera == null || movement == null)
            return;

        transform.rotation = viewCamera.transform.rotation;
        Vector3 forward = transform.InverseTransformDirection(movement.Forward);
        int direction = Mathf.RoundToInt(Mathf.Atan2(forward.x, -forward.z) * 4f / Mathf.PI);
        if (direction == _lastDirection)
            return;

        _lastDirection = direction;
        int view = Mathf.Abs(direction);
        float side = view == 2 ? 1f : view == 0 || view == 4 ? 0f : 0.7f;
        
        facing.localScale = new Vector3(direction < 0 ? -1f : 1f, 1f, 1f);
        body.sprite = bodyViews[view];
        
        Sprite leg = legViews[view == 0 ? 0 : view == 4 ? 2 : 1];
        
        leftLeg.sprite = leg;
        rightLeg.sprite = leg;
        leftArm.sortingOrder = view == 0 ? 3 : -2;
        rightArm.sortingOrder = view == 4 ? -2 : 4;
        scarf.sortingOrder = view >= 3 ? 5 : -1;
        
        SetWidth(leftShoulder, rightShoulder, _shoulderWidth * (1f - side));
        SetWidth(leftHip, rightHip, _stance * (1f - side));
        
        _animator.SetFloat(Side, side);
    }

    private static void SetWidth(Transform left, Transform right, float width)
    {
        Vector3 position = right.localPosition;
        position.x = width;
        right.localPosition = position;
        position.x = -width;
        left.localPosition = position;
    }
}
