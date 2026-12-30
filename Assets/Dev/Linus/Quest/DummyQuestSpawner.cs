using UnityEngine;

public class DummyQuestSpawner : MonoBehaviour
{
    public GameObject questMarkerPrefab;

    public void SpawnNewQuest()
    {
        if (QuestManager.instance.CanSpawnNewQuests())
        {
            //Ask questmanager for new quest data to pass with constructor.
            GameObject go = Instantiate(questMarkerPrefab);

            Quest questToSpawn = QuestManager.instance.GetRandomQuestData();
            go.GetComponent<DummyQuestMarker>().assignedQuestData = questToSpawn;
        }
        else
        {
            Debug.Log("No quests available to spawn!");
        }
    }
}
