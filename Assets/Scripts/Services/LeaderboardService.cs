using Firebase.Firestore;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class LeaderboardService : MonoBehaviour
{

    public static LeaderboardService Instance;

    private FirebaseFirestore db;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitFirestore();
    }

    void InitFirestore()
    {
        db = FirebaseFirestore.DefaultInstance;
    }

    public async Task<List<LeaderboardEntry>> GetLeaderboard(
        string questId,
        bool descending,
        int limit = 50)
    {
        List<LeaderboardEntry> results = new List<LeaderboardEntry>();

        CollectionReference leaderboardRef = db
            .Collection("quests")
            .Document(questId)
            .Collection("leaderboard");

        Query query;

        if (descending)
        {
            query = leaderboardRef
                .OrderByDescending("score")
                .OrderBy("completedAt");
        }
        else
        {
            query = leaderboardRef
                .OrderBy("score")
                .OrderBy("completedAt");
        }

        query = query.Limit(limit);

        QuerySnapshot snapshot = await query.GetSnapshotAsync();

        foreach (DocumentSnapshot doc in snapshot.Documents)
        {
            if (!doc.Exists) continue;

            LeaderboardEntry entry = doc.ConvertTo<LeaderboardEntry>();
            results.Add(entry);
        }

        return results;
    }

    public async Task SubmitScore(string questId, LeaderboardEntry entry)
    {
        DocumentReference docRef = db
            .Collection("quests")
            .Document(questId)
            .Collection("leaderboard")
            .Document(entry.userId);

        await docRef.SetAsync(entry, SetOptions.MergeAll);

        Debug.Log("Score submitted!");
    }
}