using UnityEngine;

public class TitleSoundManager : MonoBehaviour
{
    [Header("타이틀 씬 사운드")]
    [SerializeField] private AudioClip titleBGM;
    [SerializeField] private AudioClip buttonSFX;

    [Header("PlayerPrefs 기본값")]
    [Range(0f, 1f)]
    [SerializeField] private float defaultBGMVolume = 0.5f;

    [Range(0f, 1f)]
    [SerializeField] private float defaultSFXVolume = 1f;

    [SerializeField] private bool defaultBGMEnabled = true;
    [SerializeField] private bool defaultSFXEnabled = true;

    [SerializeField] private SoundManager soundManager;

    private const string BGM_VOLUME_KEY = "SoundOption_BGM_Volume";
    private const string BGM_ENABLED_KEY = "SoundOption_BGM_Enabled";
    private const string SFX_VOLUME_KEY = "SoundOption_SFX_Volume";
    private const string SFX_ENABLED_KEY = "SoundOption_SFX_Enabled";

    private void Awake()
    {
        soundManager = SoundManager.Instance;

        if (soundManager == null)
        {
            Debug.LogWarning($"[TitleSoundManager] SoundManager.Instance is null. object={name}");
            return;
        }

        ApplySavedVolumeToSoundManager();
    }

    private void Start()
    {
        if (soundManager == null)
        {
            return;
        }

        if (titleBGM == null)
        {
            Debug.LogWarning($"[TitleSoundManager] titleBGM is null. object={name}");
            return;
        }

        // 타이틀 씬에서는 전투 BGM이 필요 없으므로 combatClip은 null로 전달
        soundManager.InitializeBGM(titleBGM, null);
    }

    public void PlayButtonSFX()
    {
        if (soundManager == null)
        {
            Debug.LogWarning($"[TitleSoundManager] SoundManager is null. object={name}");
            return;
        }

        if (buttonSFX == null)
        {
            Debug.LogWarning($"[TitleSoundManager] buttonSFX is null. object={name}");
            return;
        }

        // SoundManager.Play2DSFX 내부에서 이미 sfxVolume이 곱해짐.
        // 따라서 SoundOptionController가 SoundManager.SFXVolume을 바꿨다면 기본값 1f로 충분.
        soundManager.Play2DSFX(buttonSFX);
    }

    public void RefreshVolumeFromOption()
    {
        if (soundManager == null)
        {
            soundManager = SoundManager.Instance;
        }

        if (soundManager == null)
        {
            return;
        }

        ApplySavedVolumeToSoundManager();
    }

    private void ApplySavedVolumeToSoundManager()
    {
        float bgmVolume = PlayerPrefs.GetFloat(BGM_VOLUME_KEY, defaultBGMVolume);
        float sfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, defaultSFXVolume);

        bool bgmEnabled = PlayerPrefs.GetInt(BGM_ENABLED_KEY, defaultBGMEnabled ? 1 : 0) == 1;
        bool sfxEnabled = PlayerPrefs.GetInt(SFX_ENABLED_KEY, defaultSFXEnabled ? 1 : 0) == 1;

        soundManager.BGMVolume = bgmEnabled ? bgmVolume : 0f;
        soundManager.SFXVolume = sfxEnabled ? sfxVolume : 0f;
    }
}
