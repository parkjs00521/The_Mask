using UnityEngine;

public enum FlowAction
{
    GoToBoot,
    GoToTitle,
    GoToInGame,
    GoToResult,
    ReloadCurrentScene,
    QuitGame
}

public class SceneTransitionButton : MonoBehaviour
{
    [SerializeField] private FlowAction action;

    public void Execute()
    {
        RunFlowController flow = RunFlowController.Instance;
        
        if (flow == null)
        {
            Debug.LogWarning("[SceneTransitionButton] RunFlowController를 찾을 수 없습니다.");
            return;
        }

        switch (action)
        {
            case FlowAction.GoToBoot:
                flow.GoToBoot();
                break;

            case FlowAction.GoToTitle:
                flow.GoToTitle();
                break;

            case FlowAction.GoToInGame:
                flow.GoToInGame();
                break;

            case FlowAction.GoToResult:
                flow.GoToResult();
                break;

            case FlowAction.ReloadCurrentScene:
                flow.ReloadCurrentScene();
                break;

            case FlowAction.QuitGame:
                flow.QuitGame();
                break;

            default:
                Debug.LogWarning($"[SceneTransitionButton] 처리되지 않은 FlowAction입니다. action={action}");
                break;
        }
    }
}
