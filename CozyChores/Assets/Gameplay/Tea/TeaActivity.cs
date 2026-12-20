using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class TeaActivity : YardActivity
{
    [Header("References")]
    [SerializeField] private HeroVisual standingHero;
    [SerializeField] private CameraFollow viewCamera;
    [SerializeField] private TeaSeat seat;

    [Header("Camera")]
    [SerializeField, Min(1f)] private float teaZoom = 2.4f;

    public override Transform Target => standingHero != null && seat != null ? transform : null;
    public override string Prompt => Busy ? "E   Stand up" : "E   Have tea";
    public override bool Busy => _seated;
    public bool HasHadTea { get; private set; }

    public event Action Completed;

    private bool _seated;

    private void OnEnable()
    {
        if (seat != null)
            seat.Sipped += OnSip;
    }

    private void OnDisable()
    {
        if (seat != null)
            seat.Sipped -= OnSip;

        Cancel();
    }

    public override void Interact()
    {
        if (_seated)
        {
            Cancel();
            return;
        }

        if (Target == null || !standingHero.gameObject.activeInHierarchy)
            return;

        _seated = true;
        standingHero.gameObject.SetActive(false);
        if (viewCamera != null)
        {
            seat.transform.rotation = viewCamera.transform.rotation;
            viewCamera.FocusOnSeat(seat.transform, teaZoom);
        }

        seat.gameObject.SetActive(true);
    }

    public override void Cancel()
    {
        if (!_seated)
            return;

        _seated = false;
        if (seat != null)
            seat.gameObject.SetActive(false);

        if (standingHero != null)
            standingHero.gameObject.SetActive(true);

        if (viewCamera != null)
            viewCamera.FocusOnSeat(null, teaZoom);
    }

    private void OnSip()
    {
        if (!_seated || HasHadTea)
            return;

        HasHadTea = true;
        Completed?.Invoke();
    }
}
