using System;
using System.Collections;
using UnityEngine;

public class KarateChopBlock : MonoBehaviour
{
    public float hitPointsPerStage = 10;
    public float minImpactToDamageValue = 3f;
    public int damageStages = 3;
    public MeshFilter logMesh;
    public Mesh[] meshDamageStages;
    public Transform handPosition;
    public ParticleSystem impactParticlesLow;
    public ParticleSystem impactParticlesMedium;
    [HideInInspector] public Action BlockDamaged;
    [HideInInspector] public Action BlockDestroyedEvent;
    public ParticleSystem impactParticlesHigh;
    public ParticleSystem impactParticlesNoDamage;
    public ParticleSystem impactParticlesBlockDestroyed;

    public AudioSource WoodChopSFXAudioSource;
    public AudioClip ChopNotBrokenSFX;
    public AudioClip[] WoodChopImpactSFX;
    public AudioClip[] WoodPiecesBreakSFX;

    private Coroutine visualChoppingSequenceRoutine;
    private ChopResultGrade latestChopResult;

    public KarateVippet vippet;
    private float currentStageHitPoints;
    private int damageMeshIterator;
    private bool waitingForDestruction = false;

    private bool initialized = false;
    private AimTarget aimTarget;
    private bool blockDestroyed = false;

    public Transform HandPosition
    {
        get { return handPosition; } 
    }

    public bool BlockDestroyed { get => blockDestroyed; set => blockDestroyed = value; }

    private void Start()
    {
        aimTarget = GetComponentInChildren<AimTarget>();
    }

    public void IsActiveBlock(bool active)
    {
        vippet.ToggleActivation(active);
    }

    public void Initialize()
    {
        vippet = GetComponentInChildren<KarateVippet>();
        currentStageHitPoints = hitPointsPerStage;
        damageMeshIterator = 0;

        initialized = true;
    }

    public void ResetValuesForRestart()
    {
        damageStages = 3;
        currentStageHitPoints = hitPointsPerStage;
        damageMeshIterator = 0;
        logMesh.mesh = meshDamageStages[damageMeshIterator];
        waitingForDestruction = false;
        BlockDestroyed = false;
        logMesh.gameObject.SetActive(true);
        GetComponent<BoxCollider>().enabled = true;
    }

    public void StartChargingChop()
    {
        aimTarget.ActivateTarget();
        vippet.StartChargingChopAnimation();
    }

    public void StopChargingChop(bool fullChop)
    {
        /*
        if(fullChop)
        {
            //Play Punch animation
            vippet.ExecuteChopAnimation();
        }
        else
        {
            //Revert to normal without punching
            vippet.StopChargingChopAnimation();
        }*/

        //Debug.Log( aimTarget.EvaluateRelease());
    }

    public void ExecuteChop(ChopResultGrade resultGrade)
    {
        latestChopResult = resultGrade;

        if (visualChoppingSequenceRoutine == null)
        {
            visualChoppingSequenceRoutine = StartCoroutine(VisualChoppingSequence());
        }
        else
        {
            Debug.LogError("Error! Visualized chopping sequence routine is already running");
        }
    }

    private IEnumerator VisualChoppingSequence()
    {
        Debug.Log("Chop executed with grade:" + latestChopResult);
        aimTarget.ResetAimTarget();
        yield return null;

        vippet.ExecuteChopAnimation();
        yield return new WaitForSeconds(1);

        PlayParticles(latestChopResult);

        yield return new WaitForSeconds(0.1f);
        ApplyDamageToBlock(latestChopResult);

        yield return null;
        visualChoppingSequenceRoutine = null;
    }

    private void PlayParticles(ChopResultGrade resultGrade)
    {
        switch (resultGrade)
        {
            case ChopResultGrade.Perfect:
                impactParticlesHigh.Play(); //Big impact High particle system.
                break;
            case ChopResultGrade.Good:
                impactParticlesMedium.Play(); //Medium impact Medium particle system.
                break;
            case ChopResultGrade.Okay:
                impactParticlesLow.Play(); //Otherwise Low particle system.
                break;
            default:
                impactParticlesNoDamage.Play();
                break;

        }
    }

    private void ApplyDamageToBlock(ChopResultGrade resultGrade)
    {
        float damage = 0;

        switch (resultGrade)
        {
            case ChopResultGrade.Perfect:
                damage = 20;
                break;
            case ChopResultGrade.Good:
                damage = 10;
                break;
            case ChopResultGrade.Okay:
                damage = 5;
                break;
            default:
                damage = 0;
                break;
        }

        CheckDestruction(damage);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (initialized)
        {
            /*
            if (collision.collider.GetComponent<KarateChopHand>() && !waitingForDestruction)
            {
                CalculateDamage(Mathf.Abs(collision.relativeVelocity.y));
            }
            */
        }
    }

    private void CalculateDamage(float impactForce)
    {
        Debug.Log(impactForce);
        float damage = 0;
        int vippetStrength = PlayerPrefs.GetInt("VippetStrength");

        if (impactForce > minImpactToDamageValue)
        {
            //Refine damage calculation based on strength when balacing gameplay experience later.
            damage += impactForce * (vippetStrength + 1);

            if (damage >= 9)
            {
                impactParticlesHigh.Play(); //Big impact High particle system.
            }
            else if (damage >= 6)
            {
                impactParticlesMedium.Play(); //Medium impact Medium particle system.
            }
            else
            {
                impactParticlesLow.Play(); //Otherwise Low particle system.
            }

            if (vippet != null)
            {
                //vippet.PlayHitAnimation();
            }

            if (BlockDamaged != null)
            {
                BlockDamaged.Invoke();
            }
        }
        else
        {
            Debug.Log("Chop too weak - no damage made");
            impactParticlesNoDamage.Play();
        }

        CheckDestruction(damage);
    }

    private void CheckDestruction(float damage)
    {
        float damageRemaining = damage;
        

        while (damageRemaining > 0)
        {
            if(damageRemaining >= currentStageHitPoints)
            {
                damageRemaining -= currentStageHitPoints;
                damageStages--;

                if (damageStages > 0)
                {
                    currentStageHitPoints = hitPointsPerStage;
                    IncreaseVisibleDestructionOnMaterial();
                    Debug.Log("Block Visibly Damaged");

                    if (WoodChopSFXAudioSource != null)
                    {
                        WoodChopSFXAudioSource.PlayOneShot(ChopNotBrokenSFX);
                    }
                }
                else
                {
                    if (waitingForDestruction == false)
                    {
                        Debug.Log("Block Destroyed");
                        impactParticlesBlockDestroyed.Play();

                        int RandomSFXWoodChopIndex = UnityEngine.Random.Range(0, (WoodChopImpactSFX.Length));
                        if (WoodChopSFXAudioSource != null)
                        {
                            WoodChopSFXAudioSource.PlayOneShot(WoodChopImpactSFX[RandomSFXWoodChopIndex]);
                        }

                        if (WoodChopSFXAudioSource != null)
                        {
                            WoodChopSFXAudioSource.PlayOneShot(WoodPiecesBreakSFX[RandomSFXWoodChopIndex]);
                        }


                        StartCoroutine(WaitAndDestroy());
                    }
                }
            }
            else
            {
                currentStageHitPoints -= damageRemaining;
                damageRemaining = 0;

                if (WoodChopSFXAudioSource != null)
                {
                    WoodChopSFXAudioSource.PlayOneShot(ChopNotBrokenSFX);
                }

                Debug.Log("Minor damage, block has " + currentStageHitPoints + " hp remaining for this stage.");
            }
        }
    }

    private void IncreaseVisibleDestructionOnMaterial()
    {
        damageMeshIterator++;
        logMesh.mesh = meshDamageStages[damageMeshIterator];
    }

    private IEnumerator WaitAndDestroy()
    {
        waitingForDestruction = true;
        logMesh.gameObject.SetActive(false);
        GetComponent<BoxCollider>().enabled = false;

        //while(impactParticlesLow.isPlaying 
        //    || impactParticlesMedium.isPlaying 
        //    || impactParticlesLow.isPlaying 
        //    || impactParticlesBlockDestroyed.isPlaying)
        //{
        //    yield return new WaitForSeconds(0.1f);
        //}
        if (BlockDestroyedEvent != null)
        {
            BlockDestroyed = true;
            BlockDestroyedEvent.Invoke();
        }
        yield return null;
    }
}
