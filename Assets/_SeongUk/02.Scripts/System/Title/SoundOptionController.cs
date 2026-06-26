using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SoundOptionController : MonoBehaviour
{
    public enum SoundType
    {
        None,
        BGM,
        SFX,
    }

    [Header("UI References")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Toggle enableToggle;
    [SerializeField] private TMP_Text uiNameText;

    [Header("Option Type")]
    [SerializeField] private SoundType type = SoundType.None;

    [Header("Default Value")]
    [Range(0f, 1f)]
    [SerializeField] private float defaultVolume = 1f;
    [SerializeField] private bool defaultEnabled = true;
    [SerializeField] private string optionName = "Option Name";

    private float currentVolume;
    private bool currentEnabled;

    private string VolumeKey => $"SoundOption_{type}_Volume";
    private string EnabledKey => $"SoundOption_{type}_Enabled";


    private void Awake()
    {
        EnsureReferences();
        LoadOption();
        InitializeView();
    }


    private void OnEnable()
    {
        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        if (enableToggle != null)
        {
            enableToggle.onValueChanged.AddListener(OnToggleChanged);
        }
    }

    private void OnDisable()
    {
        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
        }

        if (enableToggle != null)
        {
            enableToggle.onValueChanged.RemoveListener(OnToggleChanged);
        }
    }

    private void Start()
    {
        ApplySoundOption();
    }

    private void OnValidate()
    {
        if (uiNameText != null)
        {
            uiNameText.text = optionName;
        }
    }

    private void EnsureReferences()
    {
        if (volumeSlider == null)
        {
            volumeSlider = GetComponentInChildren<Slider>(true);
        }

        if (enableToggle == null)
        {
            enableToggle = GetComponentInChildren<Toggle>(true);
        }

        if (uiNameText == null)
        {
            uiNameText = GetComponentInChildren<TMP_Text>(true);
        }
    }

    private void LoadOption()
    {
        currentVolume = PlayerPrefs.GetFloat(VolumeKey, defaultVolume);

        int enabledValue = PlayerPrefs.GetInt(EnabledKey, defaultEnabled ? 1 : 0);
        currentEnabled = enabledValue == 1;
    }

    private void SaveOption()
    {
        PlayerPrefs.SetFloat(VolumeKey, currentVolume);
        PlayerPrefs.SetInt(EnabledKey, currentEnabled ? 1 : 0);

        // 즉시 디스크 저장.
        // 옵션 메뉴처럼 사용자가 직접 바꾸는 설정은 Save를 호출해도 부담이 적습니다.
        PlayerPrefs.Save();
    }

    private void InitializeView()
    {
        if (uiNameText != null)
        {
            uiNameText.text = optionName;
        }

        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(currentVolume);
        }

        if (enableToggle != null)
        {
            enableToggle.SetIsOnWithoutNotify(currentEnabled);
        }

        UpdateSliderInteractable();
    }

    private void OnVolumeChanged(float value)
    {
        currentVolume = Mathf.Clamp01(value);

        ApplySoundOption();
        SaveOption();
    }

    private void OnToggleChanged(bool isOn)
    {
        currentEnabled = isOn;

        UpdateSliderInteractable();
        ApplySoundOption();
        SaveOption();
    }

    private void UpdateSliderInteractable()
    {
        if (volumeSlider == null || enableToggle == null)
        {
            return;
        }

        volumeSlider.interactable = enableToggle.isOn;
    }

    private void ApplySoundOption()
    {
        if (type == SoundType.None)
        {
            Debug.LogWarning($"[SoundOptionController] SoundType is None. object={name}");
            return;
        }

        if (volumeSlider == null)
        {
            Debug.LogWarning($"[SoundOptionController] Volume Slider is missing. object={name}");
            return;
        }

        if (enableToggle == null)
        {
            Debug.LogWarning($"[SoundOptionController] Enable Toggle is missing. object={name}");
            return;
        }

        if (SoundManager.Instance == null)
        {
            Debug.LogWarning($"[SoundOptionController] SoundManager.Instance is null. object={name}");
            return;
        }

        float appliedVolume = currentEnabled ? currentVolume : 0f;

        switch (type)
        {
            case SoundType.BGM:
                SoundManager.Instance.BGMVolume = appliedVolume;
                break;

            case SoundType.SFX:
                SoundManager.Instance.SFXVolume = appliedVolume;
                break;
        }
    }

    public void ResetToDefault()
    {
        currentVolume = defaultVolume;
        currentEnabled = defaultEnabled;

        InitializeView();
        ApplySoundOption();
        SaveOption();
    }
}
