using UnityEngine;
using UnityEngine.UI;
using Unity.Cinemachine; // ★ 시네머신 컴포넌트 제어를 위해 네임스페이스 장착

public class OptionsWindowUI : MonoBehaviour
{
    [Header("설정 창 UI 부모 패널")]
    [SerializeField] private GameObject optionsPanel;

    [Header("슬라이더 컴포넌트")]
    [SerializeField] private Slider masterBGMSlider;   
    [SerializeField] private Slider masterSFXSlider;   
    [SerializeField] private Slider mouseSensSlider;   

    [Header("Cinemachine 카메라 연동")]
    [Tooltip("마우스 감도를 적용할 시네머신 카메라들을 등록하세요.")]
    [SerializeField] private CinemachineCamera[] targetCameras;

    private PlayerController player;
    private bool isOptionsOpen = false;

    private void Awake()
    {
        if (optionsPanel != null) optionsPanel.SetActive(false);
    }

    private void Start()
    {
        player = FindFirstObjectByType<PlayerController>();

        if (masterBGMSlider != null) masterBGMSlider.onValueChanged.AddListener(OnBGMVolumeChanged);
        if (masterSFXSlider != null) masterSFXSlider.onValueChanged.AddListener(OnSFXVolumeChanged);
        
        if (mouseSensSlider != null) mouseSensSlider.onValueChanged.AddListener(OnCinemachineSensitivityChanged);

        InitializeSliderValues();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ToggleOptionsWindow(!isOptionsOpen);
        }
    }

    public void ToggleOptionsWindow(bool open)
    {
        isOptionsOpen = open;
        if (optionsPanel != null) optionsPanel.SetActive(open);

        if (player == null) player = FindFirstObjectByType<PlayerController>();

        if (open)
        {
            if (player != null)
            {
                player.SetMovementActive(false);
                player.UpdateCursorStateFromOptions(false);
            }
        }
        else
        {
            if (player != null)
            {
                player.SetMovementActive(true);
                player.UpdateCursorStateFromOptions(true);
            }
        }
    }

    private void InitializeSliderValues()
    {
        if (SoundManager.Instance != null)
        {
            if (masterBGMSlider != null) masterBGMSlider.value = SoundManager.Instance.BGMVolume;
            if (masterSFXSlider != null) masterSFXSlider.value = SoundManager.Instance.SFXVolume;
        }

        // 마우스 초기값은 슬라이더가 쥐고 있는 기본값(예: 1.0)으로 임시 스타트
        if (mouseSensSlider != null)
        {
            OnCinemachineSensitivityChanged(mouseSensSlider.value);
        }
    }

    private void OnBGMVolumeChanged(float value)
    {
        if (SoundManager.Instance != null) SoundManager.Instance.BGMVolume = value;
    }

    private void OnSFXVolumeChanged(float value)
    {
        if (SoundManager.Instance != null) SoundManager.Instance.SFXVolume = value;
    }

    private void OnCinemachineSensitivityChanged(float value)
    {
        if (targetCameras == null || targetCameras.Length == 0) return;

        foreach (var cam in targetCameras)
        {
            if (cam == null) continue;

            var axisController = cam.GetComponent<CinemachineInputAxisController>();
            if (axisController == null || axisController.Controllers == null) continue;

            int controllerCount = axisController.Controllers.Count;

            if (controllerCount > 0 && axisController.Controllers[0] != null)
            {
                var xDriver = axisController.Controllers[0];
                xDriver.Input.Gain = value;
                xDriver.Input.LegacyGain = value;
            }

            if (controllerCount > 1 && axisController.Controllers[1] != null)
            {
                var yDriver = axisController.Controllers[1];
                yDriver.Input.Gain = -value;
                yDriver.Input.LegacyGain = -value; 
            }
        }
    }

    public void OnClickCloseButton()
    {
        ToggleOptionsWindow(false);
    }
}