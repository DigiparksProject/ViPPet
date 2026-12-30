using UnityEngine;
using UnityEngine.SceneManagement;

// Drop into any minigame scene to load the shared end screen additively (hidden until MinigameSession.End).
// No manual unload: SceneTransitionManager unloads all non-active scenes when leaving the minigame.
public class EndGameSceneLoader : MonoBehaviour
{
    [SerializeField] private string endGameSceneName = "EndGameScene";

    void Start()
    {
        if (!SceneManager.GetSceneByName(endGameSceneName).isLoaded)
        {
            SceneManager.LoadSceneAsync(endGameSceneName, LoadSceneMode.Additive);
        }
    }
}
