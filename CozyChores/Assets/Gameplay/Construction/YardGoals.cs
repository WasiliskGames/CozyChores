using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class YardGoals : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SnowBuildSite[] snowmen = Array.Empty<SnowBuildSite>();
    [SerializeField] private SnowBuildSite slide;

    [SerializeField] private HearthActivity hearth;

    [SerializeField] private SnowYardZones yardZones;

    [SerializeField] private TeaActivity tea;

    public TeaActivity Tea => tea;
    public SnowYardZones YardZones => yardZones;
    public HearthActivity Hearth => hearth;

    [Header("Goals")]
    [SerializeField, Min(1)] private int requiredSnowmen = 1;

    private SnowSlideRide _ride;
    public bool SlideRidden => _ride != null && _ride.HasRidden;

    private readonly HashSet<SnowBuildSite> _sites = new();

    public int SnowmenBuilt { get; private set; }
    public int RequiredSnowmen => requiredSnowmen;
    public bool SlideBuilt => slide != null && slide.IsComplete;
    public bool ConstructionComplete => SnowmenBuilt >= requiredSnowmen && SlideBuilt;

    public int CompletedCount =>
        (SnowmenBuilt >= requiredSnowmen ? 1 : 0) +
        (SlideRidden ? 1 : 0) +
        (hearth != null && hearth.Lit ? 1 : 0) +
        (tea != null && tea.HasHadTea ? 1 : 0) +
        (yardZones != null && yardZones.IsComplete ? 1 : 0);

    public bool AllComplete => ConstructionComplete && SlideRidden &&
        (hearth == null || hearth.Lit) && (tea == null || tea.HasHadTea) &&
        (yardZones == null || yardZones.IsComplete);

    public int TotalCount =>
        1 + 1 +
        (hearth != null ? 1 : 0) +
        (tea != null ? 1 : 0) +
        (yardZones != null ? 1 : 0);

    public float Progress => TotalCount == 0 ? 1f : (float)CompletedCount / TotalCount;

    public event Action Changed;

    private void OnEnable()
    {
        foreach (SnowBuildSite site in snowmen)
        {
            if (site != null && site != slide && _sites.Add(site))
                site.Completed += Refresh;
        }

        if (slide != null)
            slide.Completed += Refresh;

        if (slide != null && slide.TryGetComponent(out _ride))
            _ride.Finished += Refresh;

        if (hearth != null)
            hearth.Changed += Refresh;

        if (yardZones != null)
            yardZones.Changed += Refresh;

        if (tea != null)
            tea.Completed += Refresh;

        Refresh();
    }

    private void OnDisable()
    {
        foreach (SnowBuildSite site in _sites)
        {
            if (site != null)
                site.Completed -= Refresh;
        }

        if (_ride != null)
            _ride.Finished -= Refresh;

        if (hearth != null)
            hearth.Changed -= Refresh;

        if (yardZones != null)
            yardZones.Changed -= Refresh;

        if (tea != null)
            tea.Completed -= Refresh;

        _sites.Clear();
        if (slide != null)
            slide.Completed -= Refresh;
    }

    private void Refresh()
    {
        SnowmenBuilt = 0;
        foreach (SnowBuildSite site in _sites)
        {
            if (site != null && site.IsComplete)
                SnowmenBuilt++;
        }

        Changed?.Invoke();
    }
}
