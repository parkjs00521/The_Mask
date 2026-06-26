using UnityEngine;

public class StageBGMInitializer : MonoBehaviour
{
    [Header("이 스테이지용 오디오 클립 에셋")]
    [SerializeField] private AudioClip normalStageBGM;
    [SerializeField] private AudioClip combatStageBGM;

    private void Start()
    {
        // 게임이 켜지면 SoundManager에 소스를 던져서 오디오 엔진 가동
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.InitializeBGM(normalStageBGM, combatStageBGM);
        }
    }
}