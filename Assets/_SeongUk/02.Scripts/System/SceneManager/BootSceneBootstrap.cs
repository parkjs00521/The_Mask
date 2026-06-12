using UnityEngine;

[DisallowMultipleComponent]
public class BootSceneBootstrap : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private RunFlowController runFlowController;
    [SerializeField] private string initialSceneName = "TestTitle";
    [SerializeField] private bool loadInitialSceneOnStart = true;

    [Header("Debug")]
    [SerializeField] private bool enableDebugInput = true;

    private void Awake()
    {
        runFlowController = FindFirstObjectByType<RunFlowController>();
    }

    private void Start()
    {
        if (loadInitialSceneOnStart)
        {
            LoadInitialScene();
        }
    }

    private void Update()
    {
        if (!Application.isPlaying || !enableDebugInput)
        {
            return;
        }

        if (runFlowController.debugTitlePressedThisFrame)
        {
            LoadInitialScene();
        }
    }

    [ContextMenu("Debug/Load Initial Scene")]
    public void LoadInitialScene()
    {
        if (runFlowController == null)
        {
            Debug.LogWarning("[BootSceneBootstrap] RunFlowController 참조가 없어 초기 씬 로드를 중단합니다.");
            return;
        }

        runFlowController.LoadSceneByName(initialSceneName);
    }
}
