using UnityEngine;

public class OptionUI : MonoBehaviour
{
    [Header("Option UI")]
    [SerializeField] private GameObject optionPanel;

    [SerializeField] private bool isOptionOpen;

    private void Start()
    {
        CloseOption();
    }

    public void ToggleOption()
    {
        isOptionOpen = !isOptionOpen;
        optionPanel.SetActive(isOptionOpen);
    }

    public void OpenOption()
    {
        isOptionOpen = true;
        optionPanel.SetActive(true);
    }

    public void CloseOption()
    {
        isOptionOpen = false;
        optionPanel.SetActive(false);
    }
}
