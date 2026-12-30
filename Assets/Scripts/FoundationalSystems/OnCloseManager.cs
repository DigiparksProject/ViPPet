using System;
using UnityEngine;

public class OnCloseManager : MonoBehaviour
{
    private void OnApplicationQuit()
    {
        Debug.Log("On quit Save");
        LoadAndSaveManager.Instance.History?.LogGameEnded();
        SaveTime();
        LoadAndSaveManager.Instance.SaveAll();
    }

    private void OnApplicationPause(bool paused)
    {
        #if !UNITY_EDITOR
            if (paused) {
                Debug.Log("On pause save");
                LoadAndSaveManager.Instance.History?.LogGamePaused();
                SaveTime();
                LoadAndSaveManager.Instance.SaveAll();
            }
            else {
                // Back from the background: needs decay for the time the app was away.
                LoadAndSaveManager.Instance?.ApplyTimeAway();
            }
        #endif
    }

    private void SaveTime()
    {
        // Same key LoadAndSaveManager reads on startup (it used to write "lastPlayed", which nothing read).
        LoadAndSaveManager.Instance.SaveLastPlayedTime();
    }
}
