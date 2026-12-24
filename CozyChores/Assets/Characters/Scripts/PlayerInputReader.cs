using UnityEngine;
using UnityEngine.InputSystem;

public sealed class PlayerInputReader : MonoBehaviour
{
    private InputSystem_Actions _inputActions;
    private int _interactionFrame = -1;
    private bool _menuOpen;
    private bool _waitForRelease;

    public Vector2 MoveInput => Busy || _menuOpen ? Vector2.zero : _inputActions.Player.Move.ReadValue<Vector2>();
    public Vector2 PointerPosition => _inputActions.Player.Point.ReadValue<Vector2>();
    public float ZoomInput => _menuOpen ? 0f : _inputActions.Player.Zoom.ReadValue<float>();
    public bool Busy { get; private set; }
    public bool Carrying { get; private set; }
    public bool UsingHands => Busy || Carrying;
    public bool StrikePressed => !_menuOpen && _inputActions.Player.Jump.WasPressedThisFrame();
    public bool Riding { get; set; }
    public bool CanRide { get; set; }
    public bool IsDigging => !UsingHands && !Riding && !_menuOpen && !_waitForRelease && _inputActions.Player.RemoveSnow.IsPressed();
    public bool ThrowPressed => !UsingHands && !Riding && !_menuOpen && !_waitForRelease && _inputActions.Player.AddSnow.WasPressedThisFrame();
    public bool InteractPressed => _interactionFrame != Time.frameCount && !_menuOpen && _inputActions.Player.Interact.WasPressedThisFrame();
    public bool HelpPressed => Keyboard.current?.tabKey.wasPressedThisFrame == true;
    public bool TasksPressed => Keyboard.current?.jKey.wasPressedThisFrame == true;
    public bool PausePressed => Keyboard.current?.escapeKey.wasPressedThisFrame == true || Keyboard.current?.qKey.wasPressedThisFrame == true;

    private void Awake()
    {
        _inputActions = new InputSystem_Actions();
    }

    private void OnEnable()
    {
        _inputActions.Player.Enable();
    }

    public bool TryConsumeInteraction()
    {
        if (!InteractPressed)
            return false;

        _interactionFrame = Time.frameCount;
        return true;
    }

    public void SetActivity(bool busy, bool carrying)
    {
        if (UsingHands && !busy && !carrying)
            _waitForRelease = true;

        Busy = busy;
        Carrying = carrying;
    }

    public void SetMenuOpen(bool open)
    {
        _menuOpen = open;
        _waitForRelease = !open;
    }

    private void LateUpdate()
    {
        if (_waitForRelease && !_inputActions.Player.RemoveSnow.IsPressed() && !_inputActions.Player.AddSnow.IsPressed())
            _waitForRelease = false;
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