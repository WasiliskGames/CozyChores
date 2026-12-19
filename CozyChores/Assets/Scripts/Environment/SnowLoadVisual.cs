using UnityEngine;

public sealed class SnowLoadVisual : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerShovel shovel;
    [SerializeField] private Transform snowModel;

    [Header("Visual Settings")]
    [SerializeField] private Vector3 maxScale = new Vector3(0.85f, 0.5f, 0.65f);

    [SerializeField, Min(0.01f)] private float smoothTime = 0.08f;

    private Vector3 _scaleVelocity;
    private Vector3 _targetScale;

    private void OnEnable()
    {
        if (shovel == null || snowModel == null)
        {
            Debug.Log("Snow visual are not assigned", this);
            enabled = false;
            return;
        }

        shovel.LoadChanged += OnLoadChanged;
        OnLoadChanged(shovel.FillRatio);
        snowModel.localScale = _targetScale;
    }

    private void OnDisable()
    {
        if (shovel != null)
            shovel.LoadChanged -= OnLoadChanged;

        _scaleVelocity = Vector3.zero;
    }

    private void LateUpdate()
    {
        if (shovel.IsThrowing)
        {
            snowModel.localScale = Vector3.zero;
            _scaleVelocity = Vector3.zero;
            return;
        }

        snowModel.localScale = Vector3.SmoothDamp(snowModel.localScale, _targetScale, ref _scaleVelocity, smoothTime);
    }

    private void OnLoadChanged(float fillRatio)
    {
        float scaleFactor = Mathf.Pow(fillRatio, 1f / 3f);
        _targetScale = maxScale * scaleFactor;
    }
}