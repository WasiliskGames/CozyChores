using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(HearthActivity), typeof(YardInteractor))]
public sealed class HearthUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text caption;
    [SerializeField] private RectTransform track;
    [SerializeField] private RectTransform zone;
    [SerializeField] private Image cursor;

    private HearthActivity _hearth;
    private YardInteractor _interactor;
    private YardActivity _last;
    private bool _dirty;

    private void Awake()
    {
        _hearth = GetComponent<HearthActivity>();
        _interactor = GetComponent<YardInteractor>();
    }

    private void OnEnable()
    {
        _hearth.Changed += Invalidate;
        Invalidate();
    }

    private void Invalidate()
    {
        _dirty = true;
    }

    private void OnDisable()
    {
        _hearth.Changed -= Invalidate;
        panel.SetActive(false);
    }

    private void LateUpdate()
    {
        YardActivity focus = _interactor.Focus;
        bool visible = focus != null && focus.Target != null && Time.timeScale > 0f;
        panel.SetActive(visible);
        if (!visible)
        {
            _last = null;
            return;
        }

        if (_dirty || _last != focus || focus != _hearth || !focus.Busy)
        {
            caption.text = focus.Prompt;
            _last = focus;
            _dirty = false;
        }

        bool playing = focus == _hearth && _hearth.Playing;
        track.gameObject.SetActive(playing);
        if (!playing)
            return;

        zone.sizeDelta = new Vector2(track.rect.width * _hearth.TargetWidth, zone.sizeDelta.y);
        cursor.rectTransform.anchoredPosition = Vector2.right * ((_hearth.Cursor - 0.5f) * track.rect.width);
        cursor.color = _hearth.Missed ? new Color(0.8f, 0.2f, 0.1f) : new Color(0.2f, 0.13f, 0.1f);
    }
}
