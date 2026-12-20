using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public sealed class YardVolume : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider music;
    [SerializeField] private Slider effects;
    [SerializeField] private TMP_Text musicValue;
    [SerializeField] private TMP_Text effectsValue;

    private const string Music = "MusicVolume";
    private const string Effects = "EffectsVolume";

    private void Start()
    {
        music.SetValueWithoutNotify(PlayerPrefs.GetInt(Music, 70));
        effects.SetValueWithoutNotify(PlayerPrefs.GetInt(Effects, 85));
        SetMusic(music.value);
        SetEffects(effects.value);
    }

    private void OnEnable()
    {
        music.onValueChanged.AddListener(SetMusic);
        effects.onValueChanged.AddListener(SetEffects);
    }

    private void SetMusic(float value)
    {
        Apply(Music, musicValue, value);
    }

    private void SetEffects(float value)
    {
        Apply(Effects, effectsValue, value);
    }

    private void Apply(string parameter, TMP_Text label, float value)
    {
        float decibels = value <= 0f ? -80f : 20f * Mathf.Log10(value / 100f);
        mixer.SetFloat(parameter, decibels);
        label.SetText("{0}%", value);
        PlayerPrefs.SetInt(parameter, Mathf.RoundToInt(value));
    }

    private void OnDisable()
    {
        music.onValueChanged.RemoveListener(SetMusic);
        effects.onValueChanged.RemoveListener(SetEffects);
        PlayerPrefs.Save();
    }
}
