using UnityEngine;

[RequireComponent(typeof(PlayerInputReader))]
public sealed class PlayerShovel : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private SnowSurface snowSurface;
    [SerializeField] private Transform shovelPoint;
    [Header("Shovel Settings")] [SerializeField, Min(0.01f)]
    private float shovelRadius = 0.96f;
    [SerializeField, Min(0.01f)] private float shovelStrength = 2f;
    [Header("Debug")] [SerializeField] private bool showGizmos = true;

    private PlayerInputReader _inputReader;

    public bool IsDigging { get; private set; }

    private void Awake()
    {
        _inputReader = GetComponent<PlayerInputReader>();
    }

    private void Start()
    {
        if (snowSurface == null || shovelPoint == null)
        {
            Debug.LogError("Shovel references are not assigned.", this);
            enabled = false;
        }
    }

    private void LateUpdate()
    {
        IsDigging = _inputReader.IsDigging;

        if (!IsDigging)
            return;

        Dig(Time.deltaTime);
    }

    private void Dig(float deltaTime)
    {
        float amount = shovelStrength * deltaTime;

        snowSurface.ModifySnow(shovelPoint.position, shovelRadius, -amount);
    }

    private void OnDisable()
    {
        IsDigging = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || shovelPoint == null)
            return;

        Gizmos.color = IsDigging ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(shovelPoint.position, shovelRadius);
        Gizmos.DrawLine(transform.position, shovelPoint.position);
    }
}