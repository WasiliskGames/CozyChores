using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public sealed class ShovelUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerShovel shovel;
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text fillText;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color fullColor = Color.yellow;

    [Header("Visibility")] [SerializeField, Min(0f)]
    private float hideDelay = 2f;

    [SerializeField, Min(0.01f)] private float fadeInDuration = 0.15f;
    [SerializeField, Min(0.01f)] private float fadeOutDuration = 0.4f;

    private CanvasGroup _canvasGroup;
    private float _hideTime;

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        if (shovel == null || fillImage == null)
        {
            Debug.Log("Shovel UI are not assigned", this);
            enabled = false;
            return;
        }

        shovel.LoadChanged += OnLoadChanged;
        UpdateFill(shovel.FillRatio);

        _canvasGroup.alpha = 0f;
        _hideTime = 0f;
    }

    private void OnDisable()
    {
        if (shovel != null)
            shovel.LoadChanged -= OnLoadChanged;
    }

    private void Update()
    {
        if (shovel.IsDigging)
            Show();

        bool isVisible = Time.unscaledTime < _hideTime;

        float targetAlpha = isVisible ? 1f : 0f;
        float duration = isVisible ? fadeInDuration : fadeOutDuration;

        _canvasGroup.alpha = Mathf.MoveTowards(_canvasGroup.alpha, targetAlpha, Time.unscaledDeltaTime / duration);
    }

    private void OnLoadChanged(float fillRatio)
    {
        UpdateFill(fillRatio);
        Show();
    }

    private void Show()
    {
        _hideTime = Time.unscaledTime + hideDelay;
    }

    private void UpdateFill(float fillRatio)
    {
        fillImage.fillAmount = fillRatio;
        fillImage.color = fillRatio >= 1f ? fullColor : normalColor;

        if (fillText != null)
            fillText.SetText("{0}%", Mathf.FloorToInt(fillRatio * 100f));
    }
}