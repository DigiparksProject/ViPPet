using System.Collections;
using UnityEngine;

public class OnKarateGameStartupManager : MonoBehaviour
{
    //Handled game flow when starting up KarateChop minigame.

    private void Start()
    {
        StartCoroutine(InitializeSystems());
    }

    public void RestartGame()
    {
        //Reset systems one by one.

        //Vippet models
        KarateVippet[] kvs = FindObjectsByType<KarateVippet>(FindObjectsSortMode.None);
        foreach (var kv in kvs)
        {
            kv.ResetValuesForRestart();
        }

        //Blocks
        KarateChopBlock[] kbs = FindObjectsByType<KarateChopBlock>(FindObjectsSortMode.None);
        foreach (var kb in kbs)
        {
            kb.ResetValuesForRestart();
        }

        //Controller
        FindFirstObjectByType<KarateChopController>().ResetValuesForRestart();

        //UI
        FindFirstObjectByType<KarateChopUI>().ResetValuesForRestart();
    }

    public void ShowRewardScreen()
    {
        float timeResult = KarateChopController.Instance.timer;
        MinigameSession.End(timeResult, ScoreType.Time, "MiniGame1", RestartGame);
    }


    private IEnumerator InitializeSystems()
    {
        Debug.Log("Initializing systems...");
        yield return new WaitForSeconds(0.1f);

        //Initialize vippet models
        KarateVippet[] kvs = FindObjectsByType<KarateVippet>(FindObjectsSortMode.None);
        foreach (var kv in kvs)
        {
            kv.Initialize();
        }

        yield return null;

        //Initialize karate blocks
        KarateChopBlock[] kbs = FindObjectsByType<KarateChopBlock>(FindObjectsSortMode.None);
        foreach (var kb in kbs)
        {
            kb.Initialize();
        }

        yield return null;

        //Initialize controller
        FindFirstObjectByType<KarateChopController>().Initialize();

        yield return null;

        //Initialize UI
        FindFirstObjectByType<KarateChopUI>().Initialize();

        yield return null;

        Debug.Log("All systems initialized!");
    }
}
