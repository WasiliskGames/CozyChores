using UnityEngine;

public sealed class YardDaylight : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light sun;

    [Header("Lighting")]
    [SerializeField, Min(0f)] private float startIntensity = 1.2f;
    [SerializeField, Min(0f)] private float endIntensity = 0.3f;
    [SerializeField] private Color startColor = Color.white;
    [SerializeField] private Color endColor = new Color(0.5f, 0.58f, 0.8f);
    [SerializeField, Min(0.01f)] private float smoothTime = 3f;

    private YardGoals _goals;
    private float _progress;
    private float _velocity;

    private void Awake()
    {
        _goals = GetComponent<YardGoals>();
        _progress = _goals.Progress;
        Apply();
    }

    private void Update()
    {
        float target = _goals.Progress;
        if (Mathf.Approximately(_progress, target))
            return;

        _progress = Mathf.SmoothDamp(_progress, target, ref _velocity, smoothTime);
        Apply();
    }

    private void Apply()
    {
        if (sun == null)
            return;

        sun.intensity = Mathf.Lerp(startIntensity, endIntensity, _progress);
        sun.color = Color.Lerp(startColor, endColor, _progress);
    }
}
