using UnityEngine;

[RequireComponent(typeof(SnowBuildSite))]
[DisallowMultipleComponent]
public sealed class WellActivity : YardActivity
{
    [Header("References")]
    [SerializeField] private Transform well;
    [SerializeField] private GameObject completedSlide;
    [SerializeField] private Material iceMaterial;

    private SnowBuildSite _site;
    private MeshRenderer _surface;
    private BucketView _bucket;
    private bool _carrying;

    public event System.Action Iced;
    public bool IsIced { get; private set; }
    public override bool Carrying => _carrying;
    public override Transform Target => IsIced || !_site.IsComplete ? null : _carrying ? transform : well;

    public override string Prompt
    {
        get
        {
            if (!_carrying)
                return "E   Fill the bucket";

            return Interactor.InReach(this) ? "E   Pour water on the slide" : "Take the water to the slide";
        }
    }

    private void Awake()
    {
        _site = GetComponent<SnowBuildSite>();
        if (completedSlide != null)
            _surface = completedSlide.GetComponentInChildren<MeshRenderer>(true);
    }

    public override float DistanceSquared(Vector3 position)
    {
        if (!_carrying || _surface == null)
            return base.DistanceSquared(position);

        Transform model = _surface.transform;
        Vector3 local = model.InverseTransformPoint(position);
        Vector3 closest = model.TransformPoint(_surface.localBounds.ClosestPoint(local));
        Vector3 offset = position - closest;
        offset.y = 0f;
        return offset.sqrMagnitude;
    }

    public override void Interact()
    {
        if (Interactor == null || !Interactor.InReach(this))
            return;

        if (_surface == null || iceMaterial == null)
        {
            Debug.LogWarning("Assign Completed Slide and Ice Material on Well Activity.", this);
            return;
        }

        if (_carrying)
        {
            _surface.sharedMaterial = iceMaterial;
            IsIced = true;
            Cancel();
            Iced?.Invoke();
            return;
        }

        if (_bucket == null)
            _bucket = Interactor.Player.GetComponentInChildren<BucketView>();

        if (_bucket == null)
        {
            Debug.LogWarning("Bucket View is missing on Hero.", this);
            return;
        }

        _carrying = true;
        _bucket.Show();
    }

    public override void Cancel()
    {
        if (_carrying && _bucket != null)
            _bucket.Hide();

        _carrying = false;
    }

    private void OnDisable()
    {
        Cancel();
    }
}
