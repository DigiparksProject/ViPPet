using System;
using System.Collections;
using UnityEngine;

public enum LootBoxTier
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary,
}

public class LootBox : MonoBehaviour
{
    public Action<int> OnLootBoxOpened;
    public ParticleSystem explodeParticles;
    public int minReward = 0;
    public int maxReward = 100;
    public float primingUntilOpenTime = 1.5f;
    public float gracePeriodTime = 0.5f;

    [HideInInspector] public int goldReward;
    private LootBoxTier rarityTier;
    private float primingAmount;
    private bool gracePeriodActive;
    private LootBoxVisual lbVisual;

    private void Awake()
    {
        lbVisual = GetComponentInChildren<LootBoxVisual>();
        lbVisual.OnExplosionFinished += HandleLootBoxExploded;

        RandomizeRarity();

        StartCoroutine(GracePeriodTimer());
    }
    public void SetLootBoxPriming(bool primeForOpening)
    {
        if (!gracePeriodActive)
        {
            if (primeForOpening == true)
            {
                lbVisual.StartShake();
                lbVisual.ShakeIntensity = 12f;

                primingAmount += Time.deltaTime;
            }
            else if (primeForOpening == false)
            {
                lbVisual.StopShake();
                primingAmount = 0f;
            }

            if (primingAmount >= primingUntilOpenTime)
            {
                OpenLootBox();
            }
        }
    }
    public void OpenLootBox()
    {
        lbVisual.OpenLootBox(rarityTier);
    }

    public void HandleLootBoxExploded()
    {
        FindFirstObjectByType<ShakeDetector>().OnShakeDetected -= HandleShakeDetection;
        lbVisual.StopShake();
        OnLootBoxOpened?.Invoke(goldReward);
        lbVisual.OnExplosionFinished -= HandleLootBoxExploded;
    }

    public void DestroyLootBox()
    {
        StartCoroutine(WaitAndDestroy(0.1f));
    }

    private void RandomizeRarity()
    {
        int rarity = UnityEngine.Random.Range(0, 100);

        if(rarity >= 95) //Legendary Tier
        {
            rarityTier = LootBoxTier.Legendary;
            goldReward = 100;
            return;
        }
        else if(rarity >= 80) //Epic Tier
        {
            rarityTier = LootBoxTier.Epic;
            goldReward = 80;
            return;
        }
        else if(rarity >= 60)
        {
            rarityTier = LootBoxTier.Rare;
            goldReward = 60;
            return;
        }
        else if(rarity >= 40)
        {
            rarityTier = LootBoxTier.Uncommon;
            goldReward = 40;
            return;
        }
        else
        {
            rarityTier = LootBoxTier.Common;
            goldReward = 20;
            return;
        }
    }

    private void HandleShakeDetection(bool shakeDetected)
    {
        //Add check for shake intensity
        SetLootBoxPriming(shakeDetected);
    }

    private IEnumerator WaitAndDestroy(float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        Destroy(gameObject);
    }

    private IEnumerator GracePeriodTimer()
    {
        gracePeriodActive = true;

        yield return new WaitForSeconds(gracePeriodTime);

        //Subscribe for shake detection on mobile device.
        FindFirstObjectByType<ShakeDetector>().OnShakeDetected += HandleShakeDetection;
        gracePeriodActive = false; //redundant?
    }
}
