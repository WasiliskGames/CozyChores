using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class EnvironmentBillboards : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform[] spriteRoots = new Transform[0];

    [Header("Orientation")]
    [SerializeField] private bool preserveSideRotation = true;

    private readonly Dictionary<Transform, Quaternion> _originalRotations = new Dictionary<Transform, Quaternion>();
    private readonly Dictionary<SpriteRenderer, SpriteRenderer> _visuals = new Dictionary<SpriteRenderer, SpriteRenderer>();
    private Quaternion _lastRotation;

    private void OnEnable()
    {
        var sprites = new HashSet<SpriteRenderer>();
        foreach (Transform root in spriteRoots)
        {
            if (root != null)
                sprites.UnionWith(root.GetComponentsInChildren<SpriteRenderer>(true));
        }

        foreach (SpriteRenderer sprite in sprites)
        {
            Transform target = sprite.transform;
            if (sprite.forceRenderingOff || sprite.shadowCastingMode == ShadowCastingMode.ShadowsOnly || IsSideFacing(target))
                continue;

            if (target.childCount != 0 || target.TryGetComponent(out Collider _) ||
                target.TryGetComponent(out Collider2D _) || target.TryGetComponent(out Rigidbody _) ||
                target.TryGetComponent(out Rigidbody2D _))
            {
                SpriteRenderer visual = CreateVisual(sprite);
                _visuals.Add(sprite, visual);
                target = visual.transform;
            }

            _originalRotations.Add(target, target.rotation);
        }

        ApplyRotation(transform.rotation);
    }

    private bool IsSideFacing(Transform target)
    {
        return preserveSideRotation && Mathf.Abs(target.right.z) > 0.99f;
    }

    private static SpriteRenderer CreateVisual(SpriteRenderer source)
    {
        var child = new GameObject("Billboard Visual");
        child.layer = source.gameObject.layer;
        child.transform.SetParent(source.transform, false);

        var visual = child.AddComponent<SpriteRenderer>();
        visual.sprite = source.sprite;
        visual.sharedMaterials = source.sharedMaterials;
        visual.color = source.color;
        visual.flipX = source.flipX;
        visual.flipY = source.flipY;
        visual.drawMode = source.drawMode;
        if (source.drawMode != SpriteDrawMode.Simple)
        {
            visual.size = source.size;
            visual.tileMode = source.tileMode;
        }

        visual.sortingLayerID = source.sortingLayerID;
        visual.sortingOrder = source.sortingOrder;
        visual.spriteSortPoint = source.spriteSortPoint;
        visual.maskInteraction = source.maskInteraction;
        visual.shadowCastingMode = source.shadowCastingMode;
        visual.receiveShadows = source.receiveShadows;
        visual.renderingLayerMask = source.renderingLayerMask;
        visual.enabled = source.enabled;
        source.forceRenderingOff = true;
        return visual;
    }

    private void LateUpdate()
    {
        Quaternion rotation = transform.rotation;
        if (rotation != _lastRotation)
            ApplyRotation(rotation);
    }

    private void ApplyRotation(Quaternion rotation)
    {
        _lastRotation = rotation;

        foreach (var pair in _originalRotations)
        {
            if (pair.Key != null)
                pair.Key.rotation = rotation * pair.Value;
        }
    }

    private void OnDisable()
    {
        foreach (var pair in _originalRotations)
        {
            if (pair.Key != null)
                pair.Key.rotation = pair.Value;
        }

        _originalRotations.Clear();

        foreach (var pair in _visuals)
        {
            if (pair.Key != null)
                pair.Key.forceRenderingOff = false;

            if (pair.Value != null)
            {
                pair.Value.forceRenderingOff = true;
                Destroy(pair.Value.gameObject);
            }
        }

        _visuals.Clear();
    }
}
