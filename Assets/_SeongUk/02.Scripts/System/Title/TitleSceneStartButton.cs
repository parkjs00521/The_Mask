using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleSceneStartButton : MonoBehaviour
{
    [SerializeField] private TitleSoundManager titleSoundManager;
    [SerializeField] private RunFlowController runFlowController;
    //[SerializeField] private string sceneName = "InGameScene";
    [SerializeField] private float sceneLoadDelay = 0.15f;

    private void Awake()
    {
        runFlowController = RunFlowController.Instance;
    }

    public void OnClickStart()
    {
        StartCoroutine(ClickAndLoadSceneRoutine());
    }

    private IEnumerator ClickAndLoadSceneRoutine()
    {
        if (titleSoundManager != null)
        {
            titleSoundManager.PlayButtonSFX();
        }

        yield return new WaitForSecondsRealtime(sceneLoadDelay);

        runFlowController.GoToInGame();
    }
}
