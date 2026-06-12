using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class RunFlowController : MonoBehaviour
{
    public static RunFlowController Instance { get; private set; }
    private void Awake()
    {
        // [Singleton 1단계] 중복 인스턴스 제거
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // [Singleton 2단계] 전역 참조 등록
        Instance = this;

        // [Singleton 3단계] 씬 변경 후에도 유지
        DontDestroyOnLoad(gameObject);
    }

    [Header("Scene's Name")]
    [SerializeField] private string bootSceneName = "TestBoot";
    [SerializeField] private string titleSceneName = "TestTitle";
    [SerializeField] private string inGameSceneName = "TestInGame";
    [SerializeField] private string resultSceneName = "TestResult";


    public bool debugBootPressedThisFrame;
    public bool debugTitlePressedThisFrame;
    public bool debugInGamePressedThisFrame;
    public bool debugResultPressedThisFrame;

    private void Update()
    {
        debugBootPressedThisFrame = Input.GetKeyDown(KeyCode.F1);
        debugTitlePressedThisFrame = Input.GetKeyDown(KeyCode.F2);
        debugInGamePressedThisFrame = Input.GetKeyDown(KeyCode.F3);
        debugResultPressedThisFrame = Input.GetKeyDown(KeyCode.F4);

        if (debugBootPressedThisFrame)
        {
            Debug.Log("F1 Pressed");
            GoToBoot();
        }

        if (debugTitlePressedThisFrame)
        {
            Debug.Log("F2 Pressed");
            GoToTitle();
        }

        if (debugInGamePressedThisFrame)
        {
            Debug.Log("F3 Pressed");
            GoToInGame();
        }

        if (debugResultPressedThisFrame)
        {
            Debug.Log("F4 Pressed");
            GoToResult();
        }
    }

    public bool GoToBoot()
    {
        return LoadSceneByName(bootSceneName);
    }

    public bool GoToTitle()
    {
        return LoadSceneByName(titleSceneName);
    }

    public bool GoToInGame()
    {
        return LoadSceneByName(inGameSceneName);
    }

    public bool GoToResult()
    {
        return LoadSceneByName(resultSceneName);
    }

    public bool QuitGame()
    {
        if (GameSceneManager.Instance == null)
        {
            Debug.LogWarning("[RunFlowController] GameSceneManager 인스턴스가 없어 게임 종료를 중단합니다.");
            return false;
        }

        GameSceneManager.Instance.QuitGame();
        return true;
    }

    public bool ReloadCurrentScene()
    {
        if (GameSceneManager.Instance == null)
        {
            Debug.LogWarning("[RunFlowController] GameSceneManager 인스턴스가 없어 씬 재시작을 중단합니다.");
            return false;
        }

        GameSceneManager.Instance.ReloadCurrentScene();
        return true;
    }

    public bool LoadSceneByName(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("[RunFlowController] sceneName이 비어 있어 씬 전환을 중단합니다.");
            return false;
        }

        if (GameSceneManager.Instance == null)
        {
            Debug.LogWarning("[RunFlowController] GameSceneManager 인스턴스가 없어 씬 전환을 중단합니다.");
            return false;
        }

        GameSceneManager.Instance.LoadSceneByName(sceneName);
        return true;
    }
}
