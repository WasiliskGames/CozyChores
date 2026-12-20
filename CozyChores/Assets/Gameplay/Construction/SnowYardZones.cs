using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SnowYardZones : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform clearingArea;
    [SerializeField] private Transform dumpArea;
    [SerializeField] private Transform dumpMarker;

    [Header("Clearing")]
    [SerializeField, Range(90f, 95f)] private float completionPercent = 93f;

    [Header("Dump")]
    [SerializeField, Min(0.1f)] private float pileHeight = 3f;

    private readonly List<int> _indices = new();
    private readonly List<float> _weights = new();
    private bool[] _counted;
    private Matrix4x4 _clearingMatrix;
    private Matrix4x4 _dumpMatrix;
    private double _initial;
    private double _remaining;
    private float _residual;
    private float _cellArea;
    private float _area;
    private float _height;

    public int Percent { get; private set; }
    public bool IsComplete => Percent == 100;
    public float ClearedFraction => _initial > 0d ? Mathf.Clamp01((float)(1d - _remaining / _initial)) : 0f;
    public float DumpedVolume { get; private set; }
    public event Action Changed;

    public void BeginSurvey(int count, float residual, float cellArea)
    {
        _counted = new bool[count];
        _indices.Clear();
        _weights.Clear();
        _initial = 0d;
        _remaining = 0d;
        _area = 0f;
        _height = 0f;
        _residual = residual;
        _cellArea = cellArea;
        DumpedVolume = 0f;
        Percent = 0;
        if (clearingArea != null)
            _clearingMatrix = clearingArea.worldToLocalMatrix;

        if (dumpArea != null)
            _dumpMatrix = dumpArea.worldToLocalMatrix;
    }

    public void Survey(int index, Vector3 point, float depth)
    {
        if (dumpArea != null && Contains(_dumpMatrix, point, out Vector3 local))
        {
            float weight = Mathf.Max(0f, 1f - 4f * (local.x * local.x + local.z * local.z));
            if (weight > 0f)
            {
                _indices.Add(index);
                _weights.Add(weight * weight);
                _area += _cellArea * weight * weight;
            }

            return;
        }

        if (clearingArea == null || !Contains(_clearingMatrix, point, out _))
            return;

        _counted[index] = true;
        _initial += (double)Mathf.Max(0f, depth - _residual) * _cellArea;
    }

    public void EndSurvey()
    {
        _remaining = _initial;

        UpdateMarker();
        Changed?.Invoke();
    }

    private static bool Contains(Matrix4x4 matrix, Vector3 point, out Vector3 local)
    {
        local = matrix.MultiplyPoint3x4(point);
        return Mathf.Abs(local.x) <= 0.5f && Mathf.Abs(local.z) <= 0.5f;
    }

    public void TrackDepth(int index, float before, float after)
    {
        if (_counted == null || !_counted[index])
            return;

        _remaining += ((double)Mathf.Max(0f, after - _residual) - Mathf.Max(0f, before - _residual)) * _cellArea;
    }

    public void RefreshProgress()
    {
        if (IsComplete || _initial <= 0d)
            return;

        float progress = ClearedFraction * 100f / completionPercent;
        int percent = progress >= 0.999999f ? 100 : Mathf.FloorToInt(progress * 100f);
        if (percent == Percent)
            return;

        Percent = percent;
        Changed?.Invoke();
    }

    public bool Accepts(Vector3 point)
    {
        return dumpArea != null && _area > 0f && Contains(_dumpMatrix, point, out _);
    }

    public void Deposit(float volume, float[] heights, Action<int> updateVertex)
    {
        DumpedVolume += volume;
        float next = pileHeight * (1f - Mathf.Exp(-DumpedVolume / (_area * pileHeight)));
        float delta = next - _height;
        _height = next;
        for (int i = 0; i < _indices.Count; i++)
        {
            int index = _indices[i];
            heights[index] += delta * _weights[i];
            updateVertex(index);
        }

        UpdateMarker();
    }

    private void UpdateMarker()
    {
        if (dumpMarker == null)
            return;

        dumpMarker.gameObject.SetActive(dumpArea != null && _area > 0f);
        if (dumpArea != null)
            dumpMarker.position = dumpArea.position + Vector3.up * (1.2f + _height);
    }

    private void OnDrawGizmos()
    {
        DrawArea(clearingArea, Color.cyan);
        DrawArea(dumpArea, new Color(1f, 0.58f, 0.12f));
    }

    private static void DrawArea(Transform area, Color color)
    {
        if (area == null)
            return;

        Matrix4x4 matrix = Gizmos.matrix;
        Gizmos.matrix = area.localToWorldMatrix;
        Gizmos.color = color;
        Gizmos.DrawWireCube(Vector3.up * 0.35f, new Vector3(1f, 0.04f, 1f));
        Gizmos.matrix = matrix;
    }
}
