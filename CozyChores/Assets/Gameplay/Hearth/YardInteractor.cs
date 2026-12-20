using UnityEngine;

[DefaultExecutionOrder(-20)]
public sealed class YardInteractor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInputReader player;
    [SerializeField] private YardActivity[] activities;

    [Header("Interaction")]
    [SerializeField, Min(0.1f)] private float reach = 2f;

    private PlayerShovel _shovel;

    public event System.Action Interacted;
    public YardActivity Focus { get; private set; }
    public Transform Player => player != null ? player.transform : null;

    private void Awake()
    {
        if (player != null)
            _shovel = player.GetComponent<PlayerShovel>();

        foreach (YardActivity activity in activities)
        {
            if (activity != null)
                activity.Interactor = this;
        }
    }

    private void Update()
    {
        if (player == null || Time.timeScale == 0f)
            return;

        if (player.Riding || player.CanRide || (_shovel != null && _shovel.IsThrowing))
        {
            Focus = null;
            return;
        }

        YardActivity previous = Focus;
        Focus = FindNearest();
        if (previous != null && previous != Focus && previous.Busy)
            previous.Cancel();

        if (Focus != null && InReach(Focus) && player.TryConsumeInteraction())
        {
            Interacted?.Invoke();
            Focus.Interact();
        }

        player.SetActivity(Focus != null && Focus.Busy, Focus != null && Focus.Carrying);
    }

    private YardActivity FindNearest()
    {
        float nearest = reach * reach;
        YardActivity result = null;
        foreach (YardActivity activity in activities)
        {
            if (activity == null || !activity.isActiveAndEnabled || activity.Target == null)
                continue;

            float distance = activity.DistanceSquared(player.transform.position);
            if (activity.Carrying)
                return activity;

            if (distance > nearest)
                continue;

            nearest = distance;
            result = activity;
        }

        return result;
    }

    public bool InReach(YardActivity activity)
    {
        return player != null && activity.Target != null &&
               activity.DistanceSquared(player.transform.position) <= reach * reach;
    }

    public bool StrikePressed => player != null && player.StrikePressed;

    private void OnDisable()
    {
        if (Focus != null)
            Focus.Cancel();

        Focus = null;
        if (player != null)
            player.SetActivity(false, false);
    }
}
