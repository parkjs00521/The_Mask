using System.Collections.Generic;
using UnityEngine;

public class LeaderboardViewUI : MonoBehaviour
{
    [Header("동적 생성 설정")]
    [SerializeField] private GameObject slotPrefab;       // 1단계에서 만든 LeaderboardSlotUI 프리팹
    [SerializeField] private Transform contentParent;     // ScrollView -> Viewport -> Content 오브젝트의 Transform

    private List<GameObject> activeSlots = new List<GameObject>();

    private void OnEnable()
    {
        // 랭킹 창이 켜질 때마다 실시간으로 리더보드를 새로 드로우합니다.
        DisplayLeaderboard();
    }

    /// <summary>
    /// PlayerPrefs에서 긁어온 랭킹 리스트를 ScrollView에 동적으로 바인딩하는 핵심 렌더러
    /// </summary>
    public void DisplayLeaderboard()
    {
        if (slotPrefab == null || contentParent == null) return;
        if (LeaderboardManager.Instance == null) return;

        // 1. 기존에 지저분하게 남아있던 찌꺼기 슬롯 UI들을 싹 청소(Destroy)합니다.
        ClearOldSlots();

        // 2. LeaderboardManager(PlayerPrefs)에서 현재 정렬된 스코어 리스트를 긁어옵니다.
        var scoreList = LeaderboardManager.Instance.GetHighScores();

        // 3. 데이터 개수만큼 루프를 돌며 슬롯 생성
        for (int i = 0; i < scoreList.Count; i++)
        {
            // Content 부모 아래로 프리팹 인스턴스화
            GameObject spawnedSlot = Instantiate(slotPrefab, contentParent);
            activeSlots.Add(spawnedSlot);

            // 컴포넌트를 서칭하여 정밀 데이터 주입
            if (spawnedSlot.TryGetComponent<LeaderboardSlotUI>(out var slotScript))
            {
                int rank = i + 1; // 0번 인덱스 = 1등
                slotScript.SetSlotData(rank, scoreList[i].playerName, scoreList[i].score);
            }
        }
    }

    private void ClearOldSlots()
    {
        foreach (var slot in activeSlots)
        {
            if (slot != null) Destroy(slot);
        }
        activeSlots.Clear();

        // 만약 리스트 외부에서 수동으로 생성된 자식이 있을 수 있으니 확실하게 한 번 더 밀어줍니다.
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }
    }
}