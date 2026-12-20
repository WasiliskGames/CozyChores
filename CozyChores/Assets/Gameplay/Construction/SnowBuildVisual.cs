using TMPro;
using UnityEngine;

[RequireComponent(typeof(SnowBuildSite))]
[DisallowMultipleComponent]
public sealed class SnowBuildVisual : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SnowSurface snowSurface;
    [SerializeField] private GameObject marker;
    [SerializeField] private SnowBuildRing ring;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private GameObject completedModel;

    [Header("Construction")]
    [SerializeField] private GameObject[] stages = System.Array.Empty<GameObject>();
    [SerializeField, Min(0f)] private float pileHeight = 1.2f;

    private SnowBuildSite _site;
    private float _height;
    private float _radius;
    private Vector3 _center;

    private void Awake()
    {
        _site = GetComponent<SnowBuildSite>();
    }

    private void OnEnable()
    {
        _center = transform.position;
        _radius = _site.BuildRadius;
        _site.ProgressChanged += UpdateVisual;
        if (snowSurface != null)
            snowSurface.MeshGenerated += OnMeshGenerated;

        UpdateVisual(_site.Progress);
    }

    private void OnDisable()
    {
        _site.ProgressChanged -= UpdateVisual;
        if (snowSurface != null)
            snowSurface.MeshGenerated -= OnMeshGenerated;

        SetHeight(0f);
    }

    private void OnMeshGenerated()
    {
        _height = 0f;
        UpdateVisual(_site.Progress);
    }

    private void UpdateVisual(float progress)
    {
        bool complete = _site.IsComplete;
        SetHeight(complete || stages.Length > 0 ? 0f : pileHeight * progress);

        int activeStage = Mathf.FloorToInt(progress * stages.Length);
        for (int i = 0; i < stages.Length; i++)
        {
            if (stages[i] != null)
                stages[i].SetActive(!complete && i == activeStage);
        }

        if (marker != null)
            marker.SetActive(!complete);

        if (ring != null)
            ring.SetRadius(_radius);

        if (completedModel != null)
            completedModel.SetActive(complete);

        if (progressText != null)
            progressText.SetText("{0}%", Mathf.FloorToInt(progress * 100f));
    }

    private void SetHeight(float height)
    {
        if (snowSurface == null || _height == height)
            return;

        snowSurface.AdjustBuildPile(_center, _radius, height - _height);
        _height = height;
    }
}
