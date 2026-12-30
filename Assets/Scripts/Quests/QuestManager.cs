using System.Collections.Generic;
using UnityEngine;

public class QuestManager : MonoBehaviour
{
    //Contains all quests present in game.
    //Listens to Quest Markers spawning and then assigns them with correct quest data.
    //Is called when minigame has been completed and is repsonsible for updating game progess and notifying other systems (levelUp, Inventory, Needs, etc.)

    public static QuestManager instance;

    public List<Quest> allQuests;
    public List<Quest> spawnableQuests;
    public List<Quest> activeQuests;

    private void Awake()
    {
        if(instance != null)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        //No cached references to the level/need/inventory systems: this object outlives scenes, so
        //CompleteQuest goes through LoadAndSaveManager each time (works in every scene).

        InitializeQuestData();
    }

    private void InitializeQuestData()
    {
        //TODO: Set up automatic population of allQuests-lists instead of being set up in inspector view.

        //Populate list of spawnable quests.
        //allQuests-list is used as a database and should not be altered during runtime.
        spawnableQuests = new List<Quest>();
        foreach (Quest quest in allQuests)
        {
            spawnableQuests.Add(quest);
        }
    }

    public bool CanSpawnNewQuests()
    {
        if(spawnableQuests.Count > 0)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    public Quest GetRandomQuestData() //Return a fully randomized quest.
    {
        int r = Random.Range(0, spawnableQuests.Count); //int max is exclusive
        Quest randomQuest = spawnableQuests[r];

        spawnableQuests.Remove(randomQuest);
        activeQuests.Add(randomQuest);

        return randomQuest;
    }

    public void CompleteQuest(Quest quest, bool questSuccessful)
    {
        if (questSuccessful)
        {
            //Assign quest rewards - same rules as UIEndGameController.ApplyReward.
            LoadAndSaveManager save = LoadAndSaveManager.Instance;
            if (save == null)
            {
                Debug.LogWarning("Warning! No LoadAndSaveManager - quest rewards not granted");
            }
            else
            {
                switch (quest.questType)
                {
                    case QuestType.Needs:
                        if (save.Needs != null)
                            save.Needs.SetNeed(quest.affectedNeed, save.Needs.GetNeed(quest.affectedNeed) + quest.needValue);
                        else
                            Debug.LogWarning("Warning! Unable to find needs system - No need will be updated");
                        break;
                    case QuestType.Money:
                        save.AddMoney(quest.moneyAwarded); //Saved right away, works outside Main too.
                        break;
                    case QuestType.Training:
                    case QuestType.Competition:
                        if (save.Lvl != null)
                            save.Lvl.AddExperience(quest.xpAwarded);
                        else
                            Debug.LogWarning("Warning! Unable to find level system - XP won't be updated");
                        break;
                }
            }
        }

        //Make quest available to spawn again.
        spawnableQuests.Add(quest);
        activeQuests.Remove(quest);
    }
}
