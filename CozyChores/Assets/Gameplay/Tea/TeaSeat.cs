using System;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public sealed class TeaSeat : MonoBehaviour
{
    public event Action Drinking;
    public event Action Sipped;
    public event Action Pouring;
    public event Action Left;

    public void OnPour()
    {
        Pouring?.Invoke();
    }

    private void OnDisable()
    {
        Left?.Invoke();
    }

    public void OnDrink()
    {
        Drinking?.Invoke();
    }

    public void OnSip()
    {
        Sipped?.Invoke();
    }
}
