using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class YardAudio : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private YardMenu hud;
    [SerializeField] private AudioSource music;
    [SerializeField] private AudioSource fire;
    [SerializeField] private AudioSource shovel;
    [SerializeField] private AudioSource throwing;
    [SerializeField] private AudioSource pouring;
    [SerializeField] private AudioSource riding;

    [Header("Footsteps")]
    [SerializeField] private AudioClip snowStep;
    [SerializeField, Range(0f, 1f)] private float stepVolume = 0.6f;
    [SerializeField, Min(0.1f)] private float stepDistance = 1.5f;

    [Header("Tea")]
    [SerializeField] private AudioClip drinkTea;

    [Header("Variations")]
    [SerializeField] private AudioClip[] pushSnow;
    [SerializeField] private AudioClip[] hops;
    [SerializeField] private AudioClip[] cheers;

    [Header("Interface")]
    [SerializeField] private AudioSource feedback;
    [SerializeField] private AudioClip highlight;
    [SerializeField] private AudioClip unlock;
    [SerializeField] private AudioClip success;
    [SerializeField] private AudioClip finale;
    [SerializeField] private AudioClip menuOpen;
    [SerializeField] private AudioClip menuClose;

    private YardMenu _menu;
    private YardGoals _goals;
    private YardInteractor _interactor;
    private WellActivity _well;
    private int _completed;
    private bool _built;
    private bool _woodReady;
    private bool _finished;
    private PlayerMovement _movement;
    private float _stepDelay;
    private PlayerShovel _playerShovel;
    private SnowThrower _thrower;
    private SnowSlideRide _slide;
    private HearthActivity _hearth;
    private TeaSeat _seat;
    private bool _started;
    private bool _paused;

    private void Awake()
    {
        YardMenu menu = hud != null ? hud : GetComponentInParent<YardMenu>();
        if (menu == null)
            menu = FindAnyObjectByType<YardMenu>();

        if (menu == null)
        {
            Debug.Log("Yard Menu is not assigned", this);
            return;
        }

        _menu = menu;
        if (menu.Player != null)
        {
            _movement = menu.Player.GetComponent<PlayerMovement>();
            _playerShovel = menu.Player.GetComponent<PlayerShovel>();
            _thrower = menu.Player.GetComponent<SnowThrower>();
            if (_thrower != null)
                _slide = _thrower.FindSlide();
        }

        YardGoals goals = menu.Goals;
        if (goals == null)
            return;

        _goals = goals;
        _hearth = goals.Hearth;
        if (_hearth != null)
            _interactor = _hearth.GetComponent<YardInteractor>();

        if (_slide != null)
            _well = _slide.GetComponent<WellActivity>();

        if (goals.Tea != null)
            _seat = goals.Tea.GetComponentInChildren<TeaSeat>(true);
    }

    private void OnEnable()
    {
        if (_goals != null)
        {
            _completed = _goals.CompletedCount;
            _built = _goals.SlideBuilt;
            _woodReady = WoodReady;
            _finished = _goals.AllComplete;
        }

        if (_menu != null)
            _menu.MenuChanged += OnMenu;

        if (_goals != null)
            _goals.Changed += OnGoalsChanged;

        if (_interactor != null)
            _interactor.Interacted += OnInteract;

        if (_well != null)
            _well.Iced += OnIced;

        if (_playerShovel != null)
            _playerShovel.SnowCleared += OnSnowCleared;

        if (_thrower != null)
            _thrower.ThrowStarted += OnThrow;

        if (_slide != null)
            _slide.RideStarted += OnRide;

        if (_seat != null)
        {
            _seat.Pouring += OnPour;
            _seat.Drinking += OnDrink;
            _seat.Left += StopTea;
        }

        if (_started)
            music.Play();
    }

    private void Start()
    {
        _started = true;
        music.Play();
    }

    private void OnDisable()
    {
        if (_menu != null)
            _menu.MenuChanged -= OnMenu;

        if (_goals != null)
            _goals.Changed -= OnGoalsChanged;

        if (_interactor != null)
            _interactor.Interacted -= OnInteract;

        if (_well != null)
            _well.Iced -= OnIced;

        if (_playerShovel != null)
            _playerShovel.SnowCleared -= OnSnowCleared;

        if (_thrower != null)
            _thrower.ThrowStarted -= OnThrow;

        if (_slide != null)
            _slide.RideStarted -= OnRide;

        if (_seat != null)
        {
            _seat.Pouring -= OnPour;
            _seat.Drinking -= OnDrink;
            _seat.Left -= StopTea;
        }

        music.Stop();
        fire.Stop();
        shovel.Stop();
        throwing.Stop();
        pouring.Stop();
        riding.Stop();
        StopAllCoroutines();
        feedback.Stop();
        _paused = false;
    }

    private void Update()
    {
        UpdateFootsteps();
        bool indoors = _hearth != null && _hearth.isActiveAndEnabled && _hearth.Lit && _hearth.Viewing;
        if (indoors && !fire.isPlaying)
            fire.Play();
        else if (!indoors && fire.isPlaying)
            fire.Stop();

        bool paused = Time.timeScale == 0f;
        if (_paused == paused)
            return;

        _paused = paused;
        SetPaused(shovel, paused);
        SetPaused(throwing, paused);
        SetPaused(pouring, paused);
        SetPaused(riding, paused);
    }

    private void UpdateFootsteps()
    {
        if (_movement == null || !_movement.isActiveAndEnabled || snowStep == null || Time.timeScale == 0f)
            return;

        _stepDelay -= Time.deltaTime;
        if (_stepDelay > 0f || !_movement.IsMoving || _playerShovel == null)
            return;

        SnowSurface surface = _playerShovel.Surface;
        if (surface == null || !surface.isActiveAndEnabled || surface.GetSnowDepth(_movement.transform.position) <= 0.01f)
            return;

        Vector3 velocity = _movement.Velocity;
        velocity.y = 0f;
        _stepDelay = Mathf.Clamp(stepDistance / velocity.magnitude, 0.28f, 0.7f);
        feedback.PlayOneShot(snowStep, stepVolume);
    }

    private static void SetPaused(AudioSource source, bool paused)
    {
        if (paused)
            source.Pause();
        else
            source.UnPause();
    }

    private void OnSnowCleared(Vector3 position, Vector3 direction, float volume)
    {
        if (!_paused && !shovel.isPlaying && volume > 0f)
            PlayVariation(shovel, pushSnow);
    }

    private void OnThrow()
    {
        shovel.Stop();
        PlayVariation(throwing, hops);
    }

    private bool WoodReady => _hearth != null && _hearth.Logs >= _hearth.RequiredLogs;

    private void OnMenu(bool open)
    {
        feedback.PlayOneShot(open ? menuOpen : menuClose);
    }

    private void OnInteract()
    {
        feedback.PlayOneShot(highlight);
    }

    private void OnIced()
    {
        StartCoroutine(PlayReward(success, false));
    }

    private void OnGoalsChanged()
    {
        bool unlocked = (!_built && _goals.SlideBuilt) || (!_woodReady && WoodReady);
        bool achieved = _goals.CompletedCount > _completed;
        bool final = !_finished && _goals.AllComplete;

        _built = _goals.SlideBuilt;
        _woodReady = WoodReady;
        _completed = _goals.CompletedCount;
        _finished |= final;

        if (achieved || final)
            StartCoroutine(PlayReward(success, final));
        else if (unlocked)
            StartCoroutine(PlayReward(unlock, false));
    }

    private IEnumerator PlayReward(AudioClip clip, bool final)
    {
        yield return new WaitForSecondsRealtime(0.15f);
        feedback.PlayOneShot(clip);
        if (!final)
            yield break;

        yield return new WaitForSecondsRealtime(clip.length);
        feedback.PlayOneShot(finale);
    }

    private void OnRide()
    {
        OnInteract();
        PlayVariation(riding, cheers);
    }

    private void OnPour()
    {
        pouring.Play();
    }

    private void OnDrink()
    {
        if (drinkTea != null)
            pouring.PlayOneShot(drinkTea);
    }

    private void StopTea()
    {
        pouring.Stop();
    }

    private static void PlayVariation(AudioSource source, AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0)
            return;

        int index = Random.Range(0, clips.Length);
        if (clips.Length > 1 && clips[index] == source.clip)
            index = (index + 1) % clips.Length;

        source.clip = clips[index];
        if (source.clip != null)
            source.Play();
    }
}
