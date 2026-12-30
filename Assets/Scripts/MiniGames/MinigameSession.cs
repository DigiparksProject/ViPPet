using System;
using UnityEngine;

public enum ScoreType { Points, Time } // Points: higher is better. Time: lower is better.

// Single handoff between map, minigame and end screen.
// Map calls Begin(quest), the minigame calls End(score...), the end screen listens to Ended.
public static class MinigameSession
{
    public static Quest Quest { get; private set; } // Null when launched without the map (test buttons/editor).
    public static float Score { get; private set; }
    public static float? LastScore { get; private set; } // Previous run's score this session (play again). Null on first run.
    public static ScoreType ScoreType { get; private set; }
    public static string LeaderboardId { get; private set; }
    public static Action OnPlayAgain { get; private set; } // Null hides Play Again.
    public static bool HasEnded { get; private set; }
    public static bool RewardCollected { get; private set; } // Quest reward is granted once per session, not per Play Again.

    public static event Action Ended;

    public static void Begin(Quest quest)
    {
        Quest = quest;
        Score = 0;
        LastScore = null;
        HasEnded = false;
        RewardCollected = false;
    }

    public static void End(float score, ScoreType type, string leaderboardId, Action onPlayAgain = null)
    {
        if (HasEnded)
            LastScore = Score;

        Score = score;
        ScoreType = type;
        LeaderboardId = leaderboardId;
        OnPlayAgain = onPlayAgain;
        HasEnded = true;

        Ended?.Invoke();
    }

    public static void MarkRewardCollected()
    {
        RewardCollected = true;
    }

    public static void Reset()
    {
        Quest = null;
        Score = 0;
        LastScore = null;
        LeaderboardId = null;
        OnPlayAgain = null;
        HasEnded = false;
        RewardCollected = false;
    }

    public static bool IsBetter(float a, float b)
    {
        return ScoreType == ScoreType.Points ? a > b : a < b;
    }

    public static bool IsNewBest => LastScore == null || IsBetter(Score, LastScore.Value);

    public static string FormatScore(double score)
    {
        if (ScoreType == ScoreType.Time)
        {
            TimeSpan t = TimeSpan.FromSeconds(score);
            return $"{(int)t.TotalMinutes}:{t.Seconds:00}.{t.Milliseconds / 100}";
        }

        return Mathf.RoundToInt((float)score).ToString();
    }

    public static string ScoreUnit => ScoreType == ScoreType.Time ? "Time" : "Points";
}
