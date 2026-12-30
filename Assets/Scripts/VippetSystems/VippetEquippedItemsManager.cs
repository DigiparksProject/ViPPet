using UnityEngine;

public class VippetEquippedItemsManager : MonoBehaviour
{
    [SerializeField] private EquipmentLoadout currentEquipment;
    private SkinnedMeshRenderer backSlot;
    private SkinnedMeshRenderer faceSlot;
    private SkinnedMeshRenderer headSlot;
    private SkinnedMeshRenderer neckSlot;

    private void Start()
    {
        Initialize();
    }

    public void Initialize()
    {
        SetUpAttachmentSlots();
        MakeSlotsInvisible();
        UpdateAllEquippedItems();

        //Subscribe to Equipment changed
        currentEquipment.OnEquipmentChanged += HandleEquipmentChanged;
    }

    private void SetUpAttachmentSlots()
    {
        SkinnedMeshRenderer[] skinnedMeshesInChildren = GetComponentsInChildren<SkinnedMeshRenderer>();

        foreach (SkinnedMeshRenderer sm in skinnedMeshesInChildren)
        {
            //Check names of child meshes and make reference to correct attachment slots.
            switch(sm.name)
            {
                case ("cos_back_attach"):
                    backSlot = sm;
                    backSlot.gameObject.layer = LayerMask.NameToLayer("CosmeticEquipment");
                    break;
                case ("cos_face_attach"):
                    faceSlot = sm;
                    faceSlot.gameObject.layer = LayerMask.NameToLayer("CosmeticEquipment");
                    break;
                case ("cos_head_attach"):
                    headSlot = sm;
                    headSlot.gameObject.layer = LayerMask.NameToLayer("CosmeticEquipment");
                    break;
                case ("cos_neck_attach"):
                    neckSlot = sm;
                    neckSlot.gameObject.layer = LayerMask.NameToLayer("CosmeticEquipment");
                    break;
            }
        }

        if(backSlot !=null && faceSlot != null && headSlot != null & neckSlot != null)
        {
            Debug.Log("All slots for cosmetics successfully found!");
        }
        else
        {
            Debug.LogWarning("Warning! Something went wrong when setting up slots for attaching items. Cosmetics may not work properly!");
        }
    }

    private void MakeSlotsInvisible()
    {
        backSlot.gameObject.SetActive(false);
        faceSlot.gameObject.SetActive(false);
        headSlot.gameObject.SetActive(false);
        neckSlot.gameObject.SetActive(false);
    }

    private void UpdateAllEquippedItems()
    {
        UpdateCosmeticForSlot(headSlot, currentEquipment.GetEquippedHeadItem());
        UpdateCosmeticForSlot(faceSlot, currentEquipment.GetEquippedFaceItem());
        UpdateCosmeticForSlot(neckSlot, currentEquipment.GetEquippedNeckItem());
    }

    private void UpdateCosmeticForSlot(SkinnedMeshRenderer slot, Item item)
    {
        if(item == null)
        {
            slot.gameObject.SetActive(false);
            return; //No item found to attach. Make slot invisible and exit.
        }

        slot.gameObject.SetActive(true); //Make slot visible.

        GameObject itemPrefab = item.equipableModelPrefab;
        
        //Update Mesh
        Mesh cosmeticMesh = itemPrefab.GetComponentInChildren<MeshFilter>().sharedMesh;
        slot.sharedMesh = cosmeticMesh;

        //Update material
        Material cosmeticMaterial = itemPrefab.GetComponentInChildren<Renderer>().sharedMaterial;
        slot.material = cosmeticMaterial;
    }

    private void HandleEquipmentChanged()
    {
        UpdateAllEquippedItems(); //Fully reload all items
    }

    private void OnDestroy()
    {
        currentEquipment.OnEquipmentChanged -= HandleEquipmentChanged;
    }
}
