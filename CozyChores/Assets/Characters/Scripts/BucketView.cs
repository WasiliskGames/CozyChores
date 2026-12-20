using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class BucketView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SortingGroup arm;
    [SerializeField] private Transform hand;
    [SerializeField] private SpriteRenderer bucket;

    [Header("Carry")]
    [SerializeField] private float armAngle = -34f;
    [SerializeField, Min(0f)] private float handleHeight = 0.35f;

    private Quaternion _previousRotation;
    private bool _visible;

    public void Show()
    {
        if (_visible)
            return;

        _previousRotation = arm.transform.localRotation;
        _visible = true;
        bucket.gameObject.SetActive(true);
    }

    public void Hide()
    {
        if (!_visible)
            return;

        _visible = false;
        arm.transform.localRotation = _previousRotation;
        bucket.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (!_visible)
            return;

        arm.transform.localRotation = Quaternion.Euler(0f, 0f, armAngle);
        bucket.transform.localPosition = transform.InverseTransformPoint(hand.position) - Vector3.up * handleHeight;
        bucket.sortingOrder = arm.sortingOrder - 1;
    }
}
