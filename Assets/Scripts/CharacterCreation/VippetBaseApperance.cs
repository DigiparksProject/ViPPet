using UnityEditor;
using UnityEngine;

public class VippetBaseApperance : MonoBehaviour
{
    public RuntimeAnimatorController overrideAnimatorController;
    public GameObject vippetVariantPrefab;
    [HideInInspector] public string appearance_id;

    public void Initialize()
    {
        LoadVippetApperance();
    }

    private void LoadVippetApperance()
    {
        //New Fallback for easier MiniGame Testing
        //Fix this to use correct model!!!
        if (LoadAndSaveManager.Instance != null)
        {
            appearance_id = LoadAndSaveManager.Instance.LoadVippetVariantID();
        }
        else
        {
            Debug.LogWarning("No LoadAndSaveManager found. Using fallback appearance.");
            appearance_id = "vippet_variant_1";
        }


        if (appearance_id != null)
        {
            VippetVariant[] vippetVariantAssets = Resources.LoadAll<VippetVariant>("");

            foreach (VippetVariant v in vippetVariantAssets)
            {
                if (v.id == appearance_id)
                {
                    vippetVariantPrefab = v.variantPrefab;
                }
            }
        }
    }

    // Add this method to VippetBaseAppearance
    public void InitializeWithId(string id)
    {
        appearance_id = id;

        VippetVariant[] vippetVariantAssets = Resources.LoadAll<VippetVariant>("");

        foreach (VippetVariant v in vippetVariantAssets)
        {
            if (v.id == appearance_id)
            {
                vippetVariantPrefab = v.variantPrefab;
                break;
            }
        }
    }

    public void SpawnCustomVippetCharacter()
    {
        if (vippetVariantPrefab != null)
        {
            GameObject instance = Instantiate(vippetVariantPrefab, this.transform);

            if (overrideAnimatorController != null)
            {
                Animator anim = instance.GetComponentInChildren<Animator>();
                if (anim != null)
                {
                    anim.runtimeAnimatorController = overrideAnimatorController;
                }
                else
                {
                    Debug.LogWarning("No Animator found on spawned Vippet instance.");
                }
            }
        }
    }

    public bool CustomVippetAppearanceExists()
    {
        if (vippetVariantPrefab != null)
        {
            return true;
        }
        else
        {
            return false;
        }
    }
}
