using System;
using UnityEngine;

[RequireComponent(typeof(PlayerShovel))]
[RequireComponent(typeof(PlayerInputReader))]
public sealed class SnowThrower : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private SnowSurface snowSurface;
    [SerializeField] private Transform throwPoint;
    [SerializeField] private Transform projectile;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private SnowBuildSite[] buildSites = new SnowBuildSite[0];

    [Header("Throw Settings")]
    [SerializeField, Min(0.1f)] private float throwRange = 6f;
    [SerializeField, Min(0.01f)] private float flightDuration = 0.52f;
    [SerializeField, Min(0f)] private float arcHeight = 2.25f;
    [SerializeField, Min(0.01f)] private float projectileSize = 0.42f;

    private PlayerInputReader _inputReader;
    private PlayerShovel _shovel;
    private Vector3 _startPosition;
    private Vector3 _landingPosition;
    private float _flightTime;
    private float _throwVolume;
    private SnowBuildSite _destination;

    public SnowSlideRide FindSlide()
    {
        foreach (SnowBuildSite site in buildSites)
        {
            if (site != null && site.TryGetComponent(out SnowSlideRide slide))
                return slide;
        }

        return null;
    }

    public bool IsFlying { get; private set; }

    public event Action ThrowStarted;
    public event Action<Vector3> SnowLanded;

    private void Awake()
    {
        _inputReader = GetComponent<PlayerInputReader>();
        _shovel = GetComponent<PlayerShovel>();
    }

    private void Start()
    {
        if (mainCamera == null || snowSurface == null || throwPoint == null || projectile == null)
        {
            Debug.LogError("Snow thrower references are not assigned.", this);
            enabled = false;
            return;
        }

        projectile.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (IsFlying)
            UpdateFlight(Time.deltaTime);
        else if (_inputReader.ThrowPressed)
            TryThrow();
    }

    private void TryThrow()
    {
        if (_shovel.IsEmpty || !TryGetLandingPoint(out Vector3 landingPosition, out SnowBuildSite destination))
            return;

        if (!_shovel.TryBeginThrow())
            return;

        _startPosition = throwPoint.position;
        _landingPosition = landingPosition;
        _destination = destination;
        _throwVolume = _shovel.Load;
        _flightTime = 0f;
        IsFlying = true;

        projectile.position = _startPosition;
        projectile.localScale = Vector3.one * (projectileSize * Mathf.Pow(_shovel.FillRatio, 1f / 3f));
        projectile.gameObject.SetActive(true);
        ThrowStarted?.Invoke();
    }

    private bool TryGetLandingPoint(out Vector3 landingPosition, out SnowBuildSite destination)
    {
        landingPosition = default;
        destination = null;
        Ray ray = mainCamera.ScreenPointToRay(_inputReader.PointerPosition);

        if (!Physics.Raycast(ray, out RaycastHit hit, 1000f, groundLayer, QueryTriggerInteraction.Ignore))
            return false;

        destination = FindBuildSite(hit.point, ray);
        Vector3 point = destination != null ? destination.transform.position : hit.point;
        Vector3 offset = point - transform.position;
        offset.y = 0f;

        if (destination != null)
        {
            if (offset.sqrMagnitude > throwRange * throwRange)
                return false;

            landingPosition = destination.Target;
            return true;
        }

        Vector3 target = transform.position + Vector3.ClampMagnitude(offset, throwRange);
        return snowSurface.TryGetSurfacePoint(target, out landingPosition);
    }

    private SnowBuildSite FindBuildSite(Vector3 groundPoint, Ray pointerRay)
    {
        SnowBuildSite nearest = null;
        float bestDistance = float.PositiveInfinity;

        foreach (SnowBuildSite site in buildSites)
        {
            if (site == null || !site.TryGetAimDistance(groundPoint, pointerRay, out float distance))
                continue;

            if (distance >= bestDistance)
                continue;

            nearest = site;
            bestDistance = distance;
        }

        return nearest;
    }

    private void UpdateFlight(float deltaTime)
    {
        _flightTime += deltaTime;

        float progress = Mathf.Clamp01(_flightTime / flightDuration);
        float height = 4f * arcHeight * progress * (1f - progress);

        projectile.position = Vector3.Lerp(_startPosition, _landingPosition, progress) + Vector3.up * height;

        if (progress < 1f)
            return;

        bool success = ReferenceEquals(_destination, null)
            ? snowSurface.TryDepositSnow(_landingPosition, _throwVolume)
            : _destination != null && _destination.TryAddSnow(_throwVolume / _shovel.Capacity);
        FinishFlight(success);

        if (success)
            SnowLanded?.Invoke(_landingPosition);
    }

    private void FinishFlight(bool success)
    {
        IsFlying = false;
        _destination = null;

        if (projectile != null)
            projectile.gameObject.SetActive(false);

        if (_shovel != null)
            _shovel.FinishThrow(success);
    }

    private void OnDisable()
    {
        if (IsFlying)
            FinishFlight(false);
    }
}
