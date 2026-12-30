using UnityEngine;

public class KarateVippet : MonoBehaviour
{
    public Transform vippetSpawnPosition;
    public RuntimeAnimatorController animatorController;
    public float armHeightModifier = 0.5f;

    private GameObject vippetVariantPrefab;
    private GameObject spawnedVippetModel;
    private Animator animator;
    public Transform aimTarget;
    private bool isChargingChop = false;

    private bool initialized = false;

    public void Initialize()
    {
        LoadVippetApperance();

        spawnedVippetModel = Instantiate(vippetVariantPrefab, vippetSpawnPosition);
        spawnedVippetModel.transform.parent = transform;

        animator = GetComponentInChildren<Animator>();
        animator.runtimeAnimatorController = animatorController;

        ToggleActivation(false);

        initialized = true;
    }

    public void ResetValuesForRestart()
    {
        ToggleActivation(false);
    }

    public void ToggleActivation(bool active)
    {
        spawnedVippetModel.SetActive(active);

        animator.SetTrigger("ActivateBlock");
    }

    public void StartChargingChopAnimation()
    {
        //Enter correct anim state if target is found
        if(aimTarget  != null && isChargingChop == false)
        {
            animator.SetTrigger("StartCharging");
            isChargingChop = true;
        }
    }

    public void StopChargingChopAnimation()
    {
        if (isChargingChop)
        {
            //aimTarget = null;
            animator.SetTrigger("StopCharging");

            isChargingChop = false;
        }
    }

    public void ExecuteChopAnimation()
    {
        if (isChargingChop)
        {
            //aimTarget = null;
            //animator.SetFloat("RaiseClaw", 1);
            animator.SetTrigger("Chop");
            isChargingChop = false;
        }
    }

    private void LateUpdate()
    {
        if (initialized)
        {
            if (isChargingChop)
            {
                float armHeight = aimTarget.position.y * armHeightModifier;
                armHeight = Mathf.Clamp01(armHeight);
                animator.SetFloat("RaiseClaw", armHeight);
            }
        }
    }

    private void LoadVippetApperance()
    {
        string appearance_id = LoadAndSaveManager.Instance.LoadVippetVariantID();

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
        else
        {
            Debug.LogError("Error! Failed to load vippet appearance!");
        }
    }
}
