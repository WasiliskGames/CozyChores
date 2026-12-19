using System;
using UnityEngine;

[RequireComponent(typeof(PlayerInputReader))]
public sealed class PlayerShovel : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SnowSurface snowSurface;
    [SerializeField] private Transform shovelPoint;

    [Header("Shovel Settings")]
    [SerializeField, Min(0.01f)] private float shovelRadius = 0.96f;
    [SerializeField, Min(0.01f)] private float capacity = 1.65f;

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;

    private PlayerInputReader _inputReader;
    private Vector3 _previousPosition;

    public SnowSurface Surface => snowSurface;
    public float Load { get; private set; }
    public float Capacity => capacity;
    public float FillRatio => Mathf.Clamp01(Load / capacity);
    public float AvailableVolume => Mathf.Max(0f, capacity - Load);
    public bool IsFull => Load >= capacity;
    public bool IsEmpty => Load <= 0f;
    public bool IsThrowing { get; private set; }
    public bool IsDigging { get; private set; }

    public event Action<Vector3, Vector3, float> SnowCleared;
    public event Action<float> LoadChanged;

    private void Awake()
    {
        _inputReader = GetComponent<PlayerInputReader>();
    }

    private void Start()
    {
        if (snowSurface == null || shovelPoint == null)
        {
            Debug.Log("Shovel are not assigned", this);
            enabled = false;
        }
    }

    private void LateUpdate()
    {
        if (!_inputReader.IsDigging || IsFull || IsThrowing)
        {
            IsDigging = false;
            return;
        }

        if (!IsDigging)
            BeginDigging();

        Dig();
    }

    private void BeginDigging()
    {
        IsDigging = true;
        _previousPosition = shovelPoint.position;
    }

    private void Dig()
    {
        Vector3 currentPosition = shovelPoint.position;
        float removedVolume = snowSurface.SweepSnow(_previousPosition, currentPosition, shovelRadius, AvailableVolume);
        _previousPosition = currentPosition;

        if (removedVolume <= 0f)
            return;

        SetLoad(Load + removedVolume);

        if (IsFull)
            IsDigging = false;

        SnowCleared?.Invoke(currentPosition, shovelPoint.forward, removedVolume);
    }

    private void SetLoad(float value)
    {
        float newLoad = Mathf.Clamp(value, 0f, capacity);

        if (Load == newLoad)
            return;

        Load = newLoad;
        LoadChanged?.Invoke(FillRatio);
    }

    public bool TryBeginThrow()
    {
        if (IsThrowing || IsEmpty || !isActiveAndEnabled)
            return false;

        IsDigging = false;
        IsThrowing = true;
        return true;
    }

    public void FinishThrow(bool success)
    {
        if (!IsThrowing)
            return;

        IsThrowing = false;

        if (success)
            Empty();
    }

    public void Empty()
    {
        IsDigging = false;
        SetLoad(0f);
    }

    private void OnDisable()
    {
        IsDigging = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || shovelPoint == null)
            return;

        Gizmos.color = IsFull ? Color.red : IsDigging ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(shovelPoint.position, shovelRadius);
        Gizmos.DrawLine(transform.position, shovelPoint.position);
    }
}