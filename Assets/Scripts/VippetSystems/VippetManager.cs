using UnityEngine;

public class VippetManager : MonoBehaviour
{
    //A manager that handles the different Vippet-subsystems.

    public static VippetManager Instance;

    private VippetBaseApperance baseAppearance;
    private VippetEmote emoteSystem;

    [HideInInspector] public bool hasSpawnedVippetCustomAppearance = false;

    public bool isPodiumMode = false;

    private void Start()
    {
        if (!isPodiumMode)
        {
    
            baseAppearance = GetComponent<VippetBaseApperance>();
            baseAppearance.Initialize();

            if (baseAppearance.CustomVippetAppearanceExists())
            {
                baseAppearance.SpawnCustomVippetCharacter();
                hasSpawnedVippetCustomAppearance = true;
            }

        }

        emoteSystem = GetComponent<VippetEmote>();
        //No initialization exists yet.
    }
}
