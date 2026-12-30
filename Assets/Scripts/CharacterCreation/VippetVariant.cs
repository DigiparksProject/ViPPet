using UnityEngine;

[CreateAssetMenu(fileName = "VippetVariant", menuName = "Vippet/VippetVariant")]
public class VippetVariant : ScriptableObject
{
    public string id;
    public string variantName;
    public GameObject variantPrefab;

    [Tooltip("Egg shown in the character creation selection screen before the Vippet hatches.")]
    public GameObject eggPrefab;
}
