using UnityEngine;
using TMPro;

public class LeaderboardSlotUI : MonoBehaviour
{
    [Header("슬롯 내부 text 컴포넌트")]
    [SerializeField] private TMP_Text rankText;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text scoreText;

    /// <summary>
    /// 데이터를 받아 슬롯 텍스트를 세팅해 주는 함수
    /// </summary>
    public void SetSlotData(int rank, string playerName, int score)
    {
        if (rankText != null) rankText.text = rank.ToString();
        if (nameText != null) nameText.text = playerName;
        if (scoreText != null) scoreText.text = $"{score:#,##0}";
    }
}