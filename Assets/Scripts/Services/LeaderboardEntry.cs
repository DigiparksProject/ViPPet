using Firebase.Firestore;

[FirestoreData]
public class LeaderboardEntry
{
    [FirestoreProperty] public string userId { get; set; }
    [FirestoreProperty] public string userName { get; set; }

    [FirestoreProperty] public double score { get; set; }

    [FirestoreProperty] public double timeSeconds { get; set; } = 0;
    [FirestoreProperty] public int points { get; set; } = 0;

    [FirestoreProperty] public Timestamp completedAt { get; set; }
}