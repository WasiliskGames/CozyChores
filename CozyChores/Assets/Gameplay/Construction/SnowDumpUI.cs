using TMPro;
using UnityEngine;

[RequireComponent(typeof(SnowYardZones))]
public sealed class SnowDumpUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text label;

    private SnowYardZones _zones;

    private void Awake()
    {
        _zones = GetComponent<SnowYardZones>();
    }

    private void OnEnable()
    {
        _zones.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        _zones.Changed -= Refresh;
    }

    private void Refresh()
    {
        if (label != null)
            label.SetText("Dump snow here   {0}%", _zones.Percent);
    }
}
