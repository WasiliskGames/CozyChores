using UnityEngine;

public abstract class YardActivity : MonoBehaviour
{
    internal YardInteractor Interactor { get; set; }
    public abstract Transform Target { get; }
    public abstract string Prompt { get; }
    public virtual bool Busy => false;
    public virtual bool Carrying => false;
    public virtual float DistanceSquared(Vector3 position)
    {
        return (Target.position - position).sqrMagnitude;
    }

    public abstract void Interact();
    public virtual void Cancel() { }
}
