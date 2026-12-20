using TMPro;
using UnityEngine;

[DefaultExecutionOrder(200)]
public sealed class ShovelHints : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerShovel shovel;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private CanvasGroup bubble;
    [SerializeField] private RectTransform panel;
    [SerializeField] private TMP_Text caption;

    [Header("Timing")]
    [SerializeField, Min(1f)] private float duration = 3.5f;
    [SerializeField, Min(5f)] private float repeatDelay = 35f;
    [SerializeField, Min(0f)] private float headOffset = 1.65f;

    private PlayerInputReader _input;
    private float _nextDig;
    private float _nextThrow;
    private float _visibleUntil;
    private float _idleSince;
    private bool _threw;
    private bool _showingThrow;

    private void OnEnable()
    {
        _input = shovel != null ? shovel.GetComponent<PlayerInputReader>() : null;
        bubble.alpha = 0f;
        _nextDig = Time.time + 2f;
        _visibleUntil = 0f;
    }

    private void LateUpdate()
    {
        if (shovel == null || viewCamera == null || (_input != null && _input.UsingHands) || Time.timeScale == 0f)
        {
            bubble.alpha = 0f;
            return;
        }

        if (_input != null && (_input.CanRide || _input.Riding))
        {
            _visibleUntil = 0f;
            bubble.alpha = _input.Riding ? 0f : 1f;
            caption.text = "E   Ride the tube";
            FollowPlayer();
            return;
        }

        float now = Time.time;
        bool loaded = !shovel.IsEmpty;
        if (_threw && !loaded)
            _nextThrow = now + repeatDelay;

        _threw = shovel.IsThrowing;
        if (shovel.IsDigging || shovel.IsThrowing || loaded)
            _nextDig = now + repeatDelay;

        if (!loaded || shovel.IsDigging || shovel.IsThrowing)
            _idleSince = now;

        if (shovel.IsDigging || shovel.IsThrowing || _showingThrow != loaded)
            _visibleUntil = 0f;

        if (!shovel.IsThrowing && !shovel.IsDigging)
        {
            if (loaded && now >= _nextThrow && (shovel.IsFull || now - _idleSince > 1.5f))
            {
                Show(true);
                _nextThrow = now + repeatDelay;
            }
            else if (!loaded && now >= _nextDig)
            {
                Show(false);
                _nextDig = now + repeatDelay;
            }
        }

        bool visible = now < _visibleUntil;
        bubble.alpha = Mathf.MoveTowards(bubble.alpha, visible ? 1f : 0f, Time.deltaTime * 6f);
        if (bubble.alpha > 0f)
            FollowPlayer();
    }

    private void Show(bool throwing)
    {
        _showingThrow = throwing;
        caption.text = throwing ? "RMB   Throw snow" : "LMB / Space   Clear snow";
        _visibleUntil = Time.time + duration;
    }

    private void FollowPlayer()
    {
        Vector3 head = shovel.transform.position + viewCamera.transform.up * headOffset;
        Vector3 screen = viewCamera.WorldToScreenPoint(head);
        var parent = (RectTransform)panel.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out Vector2 point);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,
            viewCamera.WorldToScreenPoint(shovel.transform.position), null, out Vector2 center);
        point.y = Mathf.Max(point.y, center.y + 136f);
        Vector2 limit = (parent.rect.size - panel.rect.size) * 0.5f;
        panel.anchoredPosition = new Vector2(Mathf.Clamp(point.x, -limit.x, limit.x),
            Mathf.Clamp(point.y, -limit.y, limit.y));
    }
}
