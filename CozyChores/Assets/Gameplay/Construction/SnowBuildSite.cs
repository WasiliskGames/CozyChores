using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SnowBuildSite : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform aimPoint;

    [Header("Construction")]
    [SerializeField, Min(0.1f)] private float buildRadius = 1.5f;
    [SerializeField, Min(0.01f)] private float requiredShovels = 2.5f;

    private float _delivered;

    public float BuildRadius => buildRadius;
    public Vector3 Target => aimPoint != null ? aimPoint.position : transform.position;
    public float Progress => Mathf.Clamp01(_delivered / requiredShovels);
    public bool IsComplete => _delivered >= requiredShovels;

    public event Action<float> ProgressChanged;
    public event Action Completed;

    public bool TryGetAimDistance(Vector3 groundPoint, Ray pointerRay, out float distance)
    {
        distance = float.PositiveInfinity;
        if (!isActiveAndEnabled || IsComplete)
            return false;

        Vector3 offset = groundPoint - transform.position;
        offset.y = 0f;
        distance = offset.magnitude;

        if (aimPoint != null)
        {
            Vector3 toTarget = Target - pointerRay.origin;
            float alongRay = Vector3.Dot(toTarget, pointerRay.direction);
            if (alongRay > 0f)
                distance = Mathf.Min(distance, Vector3.Distance(Target, pointerRay.GetPoint(alongRay)));
        }

        return distance <= buildRadius;
    }

    public bool TryAddSnow(float shovelLoads)
    {
        if (!isActiveAndEnabled || IsComplete || shovelLoads <= 0f)
            return false;

        _delivered = Mathf.Min(_delivered + shovelLoads, requiredShovels);
        ProgressChanged?.Invoke(Progress);

        if (IsComplete)
            Completed?.Invoke();

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, buildRadius);
        if (aimPoint != null)
            Gizmos.DrawLine(transform.position, Target);
    }
}
