using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private Transform target;

    [SerializeField] private PlayerInputReader inputReader;

    [Header("Follow Settings")] [SerializeField, Min(0.01f)]
    private float smoothTime = 0.32f;

    [SerializeField] private Vector3 focusOffset = new Vector3(0f, 0f, 2.8f);

    [Header("Camera Settings")] [SerializeField, Range(10f, 80f)]
    private float pitch = 27f;

    [SerializeField, Min(1f)] private float distance = 26f;

    [Header("Zoom Settings")] [SerializeField, Min(0.1f)]
    private float initialZoom = 6.3f;

    [SerializeField, Min(0.1f)] private float minZoom = 4.4f;
    [SerializeField, Min(0.1f)] private float maxZoom = 14.2f;
    [SerializeField, Min(0.01f)] private float zoomStep = 0.86f;
    [SerializeField, Min(0.01f)] private float zoomSmoothTime = 0.35f;

    private Transform _seat;
    private float _seatZoom;
    private Camera _camera;

    private Vector3 _focus;
    private Vector3 _focusVelocity;

    private float _targetZoom;
    private float _zoomVelocity;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        _camera.orthographic = true;
    }

    private void Start()
    {
        if (target == null || inputReader == null)
        {
            Debug.Log("Camera are not assigned", this);
            enabled = false;
            return;
        }

        _targetZoom = Mathf.Clamp(initialZoom, minZoom, maxZoom);
        _camera.orthographicSize = _targetZoom;

        SnapToTarget();
    }

    private void Update()
    {
        HandleZoomInput();
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        UpdateFocus();
        UpdateZoom();
        UpdateCameraPosition();
    }

    public void FocusOnSeat(Transform seat, float zoom)
    {
        _seat = seat;
        _seatZoom = zoom;
    }

    private void HandleZoomInput()
    {
        if (_seat != null)
            return;

        float scroll = inputReader.ZoomInput;
        if (Mathf.Approximately(scroll, 0f))
            return;

        float zoomDelta = Mathf.Clamp(scroll, -1f, 1f) * zoomStep;
        _targetZoom = Mathf.Clamp(_targetZoom - zoomDelta, minZoom, maxZoom);
    }

    private void UpdateFocus()
    {
        Vector3 targetFocus = _seat != null ? _seat.position + _seat.up * 0.65f : target.position + focusOffset;

        _focus = Vector3.SmoothDamp(_focus, targetFocus, ref _focusVelocity, smoothTime);
    }

    private void UpdateZoom()
    {
        _camera.orthographicSize = Mathf.SmoothDamp(_camera.orthographicSize, _seat != null ? _seatZoom : _targetZoom, ref _zoomVelocity, zoomSmoothTime);
    }

    private void UpdateCameraPosition()
    {
        Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);
        Vector3 position = _focus - rotation * Vector3.forward * distance;

        transform.SetPositionAndRotation(position, rotation);
    }

    public void SnapToTarget()
    {
        if (target == null)
            return;

        _focus = target.position + focusOffset;
        _focusVelocity = Vector3.zero;

        UpdateCameraPosition();
    }

    private void OnValidate()
    {
        maxZoom = Mathf.Max(minZoom, maxZoom);
        initialZoom = Mathf.Clamp(initialZoom, minZoom, maxZoom);
    }
}