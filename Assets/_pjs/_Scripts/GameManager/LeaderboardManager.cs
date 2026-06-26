using System;
using System.Collections.Generic;
using UnityEngine;

// JSON 직렬화를 위해 반드시 시스템 직렬화 속성을 달아줍니다.
[Serializable]
public struct LeaderboardEntry
{
    public string playerName;
    public int score;

    public LeaderboardEntry(string name, int score)
    {
        this.playerName = name;
        this.score = score;
    }
}

public class LeaderboardManager : MonoBehaviour
{
    public static LeaderboardManager Instance { get; private set; }

    public bool IsCleared { get; private set; } = false;

    private const string LEADERBOARD_KEY = "LocalLeaderboardData";
    [SerializeField] private int maxEntryCount = 5; // 상위 몇 등까지 기록할 것인가

    private List<LeaderboardEntry> highScores = new List<LeaderboardEntry>();

    private void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); LoadLeaderboard(); }
        else { Destroy(gameObject); }
    }

    /// <summary>
    /// 새로운 점수를 리더보드에 등록 시도하는 함수 (기존 기록보다 높으면 리스트 갱신 후 true 반환)
    /// </summary>
    public bool SubmitScore(string name, int newScore)
    {
        if (string.IsNullOrWhiteSpace(name)) name = "Unknown Driver";

        LeaderboardEntry newEntry = new LeaderboardEntry(name, newScore);
        highScores.Add(newEntry);

        // 점수 기준 내림차순(높은 순) 정렬
        highScores.Sort((a, b) => b.score.CompareTo(a.score));

        // 최대 기록 개수 초과 시 꼴등 잘라내기
        if (highScores.Count > maxEntryCount)
        {
            highScores.RemoveRange(maxEntryCount, highScores.Count - maxEntryCount);
        }

        SaveLeaderboard();

        // 방금 등록한 점수가 리더보드 리스트 안에 안착했는지 체크
        return highScores.Contains(newEntry);
    }

    public List<LeaderboardEntry> GetHighScores()
    {
        return highScores;
    }

    private void SaveLeaderboard()
    {
        // 리스트 데이터를 JSON 문자열로 변환하여 저장
        string json = JsonUtility.ToJson(new SerializationWrapper<LeaderboardEntry>(highScores));
        PlayerPrefs.SetString(LEADERBOARD_KEY, json);
        PlayerPrefs.Save();
    }

    private void LoadLeaderboard()
    {
        if (PlayerPrefs.HasKey(LEADERBOARD_KEY))
        {
            string json = PlayerPrefs.GetString(LEADERBOARD_KEY);
            var wrapper = JsonUtility.FromJson<SerializationWrapper<LeaderboardEntry>>(json);
            highScores = wrapper.targetList;
        }
        else
        {
            highScores = new List<LeaderboardEntry>();
        }
    }

    public void SetGameCleared(bool cleared)
    {
        IsCleared = cleared;
        Debug.Log($"[LeaderboardManager] 클리어 권한 상태 변경: {cleared}");
    }

    // 유니티 기본 JsonUtility는 List 직렬화를 지원하지 않으므로 감싸주는 래퍼 클래스가 필요합니다.
    [Serializable]
    private class SerializationWrapper<T>
    {
        public List<T> targetList;
        public SerializationWrapper(List<T> list) { targetList = list; }
    }
}