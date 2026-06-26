using System.Collections;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("글로벌 볼륨 설정")]
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.5f;

    [Header("루프 사운드 채널")]
    private AudioSource footstepChannel;

    // 내부 전역 변수 (직접 접근 금지)
    private AudioSource _normalBGMChannel;
    private AudioSource _combatBGMChannel;
    private Coroutine bgmFadeCoroutine;     
    private bool isCombatState = false;

    // ★ [안전장치 프로퍼티] 내부 변수가 null이면 그 즉시 채널을 안전하게 동적 생성합니다.
    private AudioSource NormalBGMChannel
    {
        get
        {
            if (_normalBGMChannel == null) _normalBGMChannel = CreateBGMChannel("NormalBGM_Channel");
            return _normalBGMChannel;
        }
    }

    private AudioSource CombatBGMChannel
    {
        get
        {
            if (_combatBGMChannel == null) _combatBGMChannel = CreateBGMChannel("CombatBGM_Channel");
            return _combatBGMChannel;
        }
    }

    public float SFXVolume
    {
        get => sfxVolume;
        set => sfxVolume = Mathf.Clamp01(value);
    }
    public float BGMVolume 
    { 
        get => bgmVolume; 
        set 
        { 
            bgmVolume = Mathf.Clamp01(value);
            UpdateBGMVolume(); 
        } 
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    private AudioSource CreateBGMChannel(string channelName)
    {
        GameObject go = new GameObject(channelName);
        go.transform.SetParent(this.transform);
        AudioSource source = go.AddComponent<AudioSource>();
        source.loop = true;
        source.spatialBlend = 0f; 
        source.playOnAwake = false;
        source.volume = 0f;       
        return source;
    }

    public void InitializeBGM(AudioClip normalClip, AudioClip combatClip)
    {
        // 대문자 프로퍼티를 사용하여 null 에러 완벽 차단
        NormalBGMChannel.clip = normalClip;
        CombatBGMChannel.clip = combatClip;

        if (normalClip != null) { NormalBGMChannel.volume = bgmVolume; NormalBGMChannel.Play(); }
        if (combatClip != null) { CombatBGMChannel.volume = 0f; CombatBGMChannel.Play(); }
        
        isCombatState = false;
    }

    public void ChangeBGMState(bool toCombat, float fadeDuration = 1.5f)
    {
        if (isCombatState == toCombat) return;
        isCombatState = toCombat;

        if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
        bgmFadeCoroutine = StartCoroutine(CrossFadeBGMRoutine(toCombat, fadeDuration));
    }

    private IEnumerator CrossFadeBGMRoutine(bool toCombat, float duration)
    {
        float elapsedTime = 0f;
        
        float targetNormalVolume = toCombat ? 0f : bgmVolume;
        float targetCombatVolume = toCombat ? bgmVolume : 0f;

        // 대문자 프로퍼티를 사용하여 안전하게 실시간 volume 접근
        float startNormalVolume = NormalBGMChannel.volume;
        float startCombatVolume = CombatBGMChannel.volume;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / duration;

            NormalBGMChannel.volume = Mathf.Lerp(startNormalVolume, targetNormalVolume, t);
            CombatBGMChannel.volume = Mathf.Lerp(startCombatVolume, targetCombatVolume, t);

            yield return null;
        }

        NormalBGMChannel.volume = targetNormalVolume;
        CombatBGMChannel.volume = targetCombatVolume;
    }

    private void UpdateBGMVolume()
    {
        if (isCombatState)
        {
            CombatBGMChannel.volume = bgmVolume;
            NormalBGMChannel.volume = 0f;
        }
        else
        {
            NormalBGMChannel.volume = bgmVolume;
            CombatBGMChannel.volume = 0f;
        }
    }

    public void Play2DSFX(AudioClip clip, float volumeMultiplier = 1f)
    {
        if (clip == null) return;

        GameObject soundObj = new GameObject($"Temp2D_SFX_{clip.name}");
        AudioSource source = soundObj.AddComponent<AudioSource>();
        
        source.clip = clip;
        source.volume = sfxVolume * volumeMultiplier;
        source.spatialBlend = 0f; 
        source.playOnAwake = false;

        source.Play();
        Destroy(soundObj, clip.length);
    }

    public void Play3DSFX(AudioClip clip, Vector3 worldPosition, float volumeMultiplier = 1f)
    {
        if (clip == null) return;

        GameObject soundObj = new GameObject($"Temp3D_SFX_{clip.name}");
        soundObj.transform.position = worldPosition;

        AudioSource source = soundObj.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = sfxVolume * volumeMultiplier;
        
        source.spatialBlend = 1f;            
        source.minDistance = 3f;             
        source.maxDistance = 35f;            
        source.rolloffMode = AudioRolloffMode.Linear; 
        source.playOnAwake = false;

        source.Play();
        Destroy(soundObj, clip.length);
    }

    public void ToggleLoopingSFX(AudioClip clip, bool isPlaying, Transform playerTransform, float volumeMultiplier = 0.5f)
    {
        if (clip == null) return;

        if (footstepChannel == null)
        {
            GameObject go = new GameObject("PlayerFootstepChannel");
            go.transform.SetParent(playerTransform);
            go.transform.localPosition = Vector3.zero;

            footstepChannel = go.AddComponent<AudioSource>();
            footstepChannel.clip = clip;
            footstepChannel.loop = true; 
            footstepChannel.spatialBlend = 1f; 
            footstepChannel.minDistance = 2f;
            footstepChannel.maxDistance = 20f;
            footstepChannel.playOnAwake = false;
        }

        if (isPlaying)
        {
            if (!footstepChannel.isPlaying)
            {
                footstepChannel.volume = sfxVolume * volumeMultiplier;
                footstepChannel.Play();
            }
        }
        else
        {
            if (footstepChannel.isPlaying)
            {
                footstepChannel.Stop();
            }
        }
    }
}
