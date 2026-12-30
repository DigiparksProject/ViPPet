using UnityEngine;

public class DummyQuestMarker : MonoBehaviour
{
    public Quest assignedQuestData { get; set; }

    private void OnEnable()
    {
        if (assignedQuestData != null)
        {
            Debug.Log("This questmarker holds the quest named: " + assignedQuestData.name);
        }
        else
        {
            Debug.Log("This quest marker has no assigned quest");
        }
    }
}
