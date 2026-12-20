using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(HearthActivity), typeof(YardInteractor))]
public sealed class HearthView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform stack;
    [SerializeField] private Transform bundle;
    [SerializeField] private GameObject interior;
    [SerializeField] private GameObject flames;
    [SerializeField] private GameObject fire;
    [SerializeField] private Light glow;

    [Header("Carry")]
    [SerializeField] private float carryHeight = 0.48f;
    [SerializeField, Min(0f)] private float carryReach = 0.32f;

    private HeroVisual _hero;
    private PlayerMovement _movement;
    private SortingGroup _heroGroup;
    private SpriteRenderer _bundleSprite;
    private SpriteRenderer _stackSprite;
    private Transform _bundleParent;
    private int _stackOrder;
    private HearthActivity _hearth;
    private YardInteractor _interactor;
    private Vector3 _stackScale;

    private void Awake()
    {
        _hearth = GetComponent<HearthActivity>();
        _interactor = GetComponent<YardInteractor>();
        _stackScale = stack.localScale;
        _bundleParent = bundle.parent;
        _bundleSprite = bundle.GetComponent<SpriteRenderer>();
        _stackSprite = stack.GetComponent<SpriteRenderer>();
        _stackOrder = _stackSprite.sortingOrder;
    }

    private void Start()
    {
        if (_interactor.Player == null)
            return;

        _movement = _interactor.Player.GetComponent<PlayerMovement>();
        _hero = _interactor.Player.GetComponentInChildren<HeroVisual>();
        if (_hero != null)
            _heroGroup = _hero.GetComponent<SortingGroup>();
    }

    private void OnEnable()
    {
        _hearth.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        _hearth.Changed -= Refresh;
        ReleaseBundle();
        _stackSprite.sortingOrder = _stackOrder;
    }

    private void Refresh()
    {
        stack.gameObject.SetActive(_hearth.Logs > 0 && !_hearth.Carrying && !_hearth.Loaded);
        stack.localScale = _stackScale * Mathf.Sqrt((float)_hearth.Logs / _hearth.RequiredLogs);
        if (_hearth.Carrying)
            bundle.gameObject.SetActive(true);
        else
            ReleaseBundle();
        flames.SetActive(_hearth.Lit);
        fire.SetActive(_hearth.Lit);
    }

    private void LateUpdate()
    {
        interior.SetActive(_hearth.Loaded && _hearth.Busy && Time.timeScale > 0f);
        if (_hearth.Carrying && _interactor.Player != null)
            UpdateBundle();
        else if (stack.gameObject.activeSelf && _heroGroup != null)
            UpdateStack();

        if (_hearth.Lit)
            glow.intensity = 2f + Mathf.PerlinNoise(Time.time * 6f, 0f);
    }

    private void UpdateBundle()
    {
        if (_heroGroup == null || _movement == null)
        {
            bundle.position = _interactor.Player.position + Vector3.up * carryHeight - _interactor.Player.forward * carryReach;
            return;
        }

        Transform hero = _hero.transform;
        if (bundle.parent != hero)
        {
            bundle.SetParent(hero, true);
            bundle.localRotation = Quaternion.identity;
            _bundleSprite.sortingLayerID = _heroGroup.sortingLayerID;
        }

        Vector3 back = hero.InverseTransformDirection(-_movement.Forward);
        bundle.localPosition = Vector3.up * carryHeight + back * carryReach;
        _bundleSprite.sortingOrder = back.z < -0.35f ? 2 : -5;
    }

    private void UpdateStack()
    {
        Vector3 depth = Vector3.ProjectOnPlane(_hero.transform.forward, Vector3.up);
        bool inFront = Vector3.Dot(_interactor.Player.position - stack.position, depth) < 0f;
        _stackSprite.sortingOrder = _heroGroup.sortingOrder + (inFront ? -1 : 1);
    }

    private void ReleaseBundle()
    {
        if (bundle == null)
            return;

        bundle.gameObject.SetActive(false);
        if (bundle.parent != _bundleParent)
            bundle.SetParent(_bundleParent, true);
    }
}
