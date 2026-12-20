using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public sealed class SpritesShadowCaster : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform[] spriteRoots = new Transform[0];

    [Header("Shadows")]
    [SerializeField, Range(0.01f, 1f)] private float alphaCutoff = 0.48f;

    private readonly List<SpriteRenderer> _shadows = new List<SpriteRenderer>();
    private Material _material;
    private static readonly int Cutoff = Shader.PropertyToID("_Cutoff");

    private void OnEnable()
    {
        if (_material != null)
        {
            SetShadowsEnabled(true);
            return;
        }

        Material template = Resources.Load<Material>("SpriteShadowMaterial");
        if (template == null || template.FindPass("ShadowCaster") < 0)
        {
            return;
        }

        _material = new Material(template);
        _material.SetFloat(Cutoff, alphaCutoff);

        var sources = new HashSet<SpriteRenderer>();
        if (spriteRoots.Length == 0)
            sources.UnionWith(GetComponentsInChildren<SpriteRenderer>(true));

        foreach (Transform root in spriteRoots)
        {
            if (root != null)
                sources.UnionWith(root.GetComponentsInChildren<SpriteRenderer>(true));
        }

        foreach (SpriteRenderer source in sources)
        {
            if (source.sprite == null || !source.enabled || source.forceRenderingOff ||
                source.shadowCastingMode != ShadowCastingMode.Off)
                continue;

            CreateShadow(source);
        }
    }

    private void CreateShadow(SpriteRenderer source)
    {
        var copy = new GameObject("Sprite Shadow");
        copy.layer = source.gameObject.layer;
        copy.transform.SetParent(source.transform, false);

        var shadow = copy.AddComponent<SpriteRenderer>();
        shadow.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        shadow.receiveShadows = false;
        shadow.sharedMaterial = _material;
        shadow.sprite = source.sprite;
        shadow.flipX = source.flipX;
        shadow.flipY = source.flipY;
        shadow.color = source.color;
        shadow.renderingLayerMask = source.renderingLayerMask;
        shadow.drawMode = source.drawMode;
        if (source.drawMode != SpriteDrawMode.Simple)
        {
            shadow.size = source.size;
            shadow.tileMode = source.tileMode;
        }

        _shadows.Add(shadow);
    }

    private void OnValidate()
    {
        if (_material != null)
            _material.SetFloat(Cutoff, alphaCutoff);
    }

    private void SetShadowsEnabled(bool value)
    {
        foreach (SpriteRenderer shadow in _shadows)
        {
            if (shadow != null)
                shadow.enabled = value;
        }
    }

    private void OnDisable()
    {
        SetShadowsEnabled(false);
    }

    private void OnDestroy()
    {
        foreach (SpriteRenderer shadow in _shadows)
        {
            if (shadow != null)
                Destroy(shadow.gameObject);
        }

        if (_material != null)
            Destroy(_material);
    }
}
