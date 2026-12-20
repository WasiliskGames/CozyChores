using System;
using UnityEngine;

[RequireComponent(typeof(YardInteractor))]
public sealed class HearthActivity : YardActivity
{
    [Header("References")]
    [SerializeField] private Transform stump;
    [SerializeField] private Transform stove;

    [Header("Firewood")]
    [SerializeField, Min(1)] private int requiredLogs = 5;
    [SerializeField, Min(1)] private int requiredSparks = 3;

    [Header("Timing")]
    [SerializeField, Range(0.1f, 0.6f)] private float targetWidth = 0.3f;
    [SerializeField, Min(0.1f)] private float sweepSpeed = 0.8f;

    private YardInteractor _interactor;
    private float _elapsed;
    private int _sparks;
    private bool _pickedUp;

    public int Logs { get; private set; }
    public int RequiredLogs => requiredLogs;
    public bool Loaded { get; private set; }
    public bool Viewing { get; private set; }
    public bool Lit { get; private set; }
    public bool Playing { get; private set; }
    public bool Missed { get; private set; }
    public override bool Busy => Playing || Viewing;
    public override bool Carrying => !Loaded && _pickedUp;
    public override Transform Target => Loaded || Carrying ? stove : stump;
    public float Cursor => Mathf.PingPong(_elapsed * sweepSpeed, 1f);
    public float TargetWidth => targetWidth;
    public event Action Changed;



    public override string Prompt
    {
        get
        {
            if (Lit)
                return Viewing ? "E   Back to the yard" : "E   Warm up";

            if (Playing)
                return Loaded ? $"Space   Kindle   {_sparks}/{requiredSparks}     E   Stop" :
                    $"Space   Chop   {Logs}/{requiredLogs}     E   Stop";

            if (Carrying)
                return _interactor.InReach(this) ? "E   Load the stove" : "Take the wood to the stove";

            if (Loaded)
                return "E   Light the stove";

            return Logs == requiredLogs ? "E   Pick up firewood" : "E   Chop firewood";
        }
    }

    private void Awake()
    {
        _interactor = GetComponent<YardInteractor>();
    }

    public override void Interact()
    {
        if (!_interactor.InReach(this))
            return;

        if (Lit)
            Viewing = !Viewing;
        else if (Playing)
        {
            Cancel();
        }
        else if (Carrying)
            Loaded = true;
        else if (!Loaded && Logs == requiredLogs)
            _pickedUp = true;
        else
        {
            Playing = true;
            _elapsed = 0f;
            Missed = false;
        }

        Changed?.Invoke();
    }

    private void Update()
    {
        if (!Playing || Time.timeScale == 0f)
            return;

        _elapsed += Time.deltaTime;
        if (_interactor.StrikePressed)
            Strike();
    }

    private void Strike()
    {
        Missed = Mathf.Abs(Cursor - 0.5f) > targetWidth * 0.5f;
        _elapsed = 0f;
        if (!Missed)
        {
            if (Loaded)
            {
                _sparks++;
                Lit = _sparks >= requiredSparks;
                Viewing = Lit;
            }
            else
                Logs++;

            if (Lit || (!Loaded && Logs == requiredLogs))
                Playing = false;
        }

        Changed?.Invoke();
    }

    public override void Cancel()
    {
        Playing = false;
        Viewing = false;
        Missed = false;
    }

    private void OnDisable()
    {
        Cancel();
    }
}
