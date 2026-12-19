using UnityEngine;

public sealed class PlayerInputReader : MonoBehaviour
{
    private InputSystem_Actions _inputActions;
    
    public Vector2 MoveInput => _inputActions.Player.Move.ReadValue<Vector2>();
    public Vector2 PointerPosition => _inputActions.Player.Point.ReadValue<Vector2>();
    public float ZoomInput => _inputActions.Player.Zoom.ReadValue<float>();
    public bool IsDigging => _inputActions.Player.RemoveSnow.IsPressed();
    public bool ThrowPressed => _inputActions.Player.AddSnow.WasPressedThisFrame();
    public bool InteractPressed => _inputActions.Player.Interact.WasPressedThisFrame();

    private void Awake()
    {
        _inputActions = new InputSystem_Actions();
    }

    private void OnEnable()
    {
        _inputActions.Player.Enable();
    }

    private void OnDisable()
    {
        _inputActions.Player.Disable();
    }

    private void OnDestroy()
    {
        _inputActions?.Dispose();
    }
}