using UnityEngine;

public class SoundOptionResetButton : MonoBehaviour
{
    [SerializeField] private SoundOptionController[] soundOptions;

    public void ResetAllSoundOptions()
    {
        foreach (SoundOptionController option in soundOptions)
        {
            if (option != null)
            {
                option.ResetToDefault();
            }
        }
    }
}
