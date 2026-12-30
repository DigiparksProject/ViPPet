using System.Collections;
using UnityEngine;
using UnityEngine.Splines;

public class MineCartLoadingBar : MonoBehaviour
{
    [SerializeField] MiningVippet vippetModel;
    [SerializeField] GameObject mineCartPrefab;
    [SerializeField] private Transform spawnPosition;
    [SerializeField] private SplineContainer spline;
    [SerializeField] private ParticleSystem miningParticles;

    //SFX ASSETS Start
    public AudioSource MineCartStartRollSFX;
    public AudioSource MineCartRollOutSFX;
    public AudioSource MineCartStopSqueakSFX;
    public AudioSource MineCartNewGeodeAppearDebrisSFX;
    public AudioSource MineCartNewGeodeAppearSFX;
    public AudioSource MineCartCloseRollInSFX;
    public AudioSource MineCartCloseRollOutSFX;
    //SFX Assets End

    private int upgradesCounter = 0;
    MineCartSplineMover activeMineCart;
    private Coroutine spawnGeodeRoutine;

    public void ResetValuesForRestart()
    {
        StopAllCoroutines();
        upgradesCounter = 0;
        activeMineCart = null;
        spawnGeodeRoutine = null;

    }

    public void StartLoadingBar()
    {
        SpawnMineCart();
        vippetModel.StartVippetAnimation();
    }

    public void StopLoadingBar()
    {
        vippetModel.StopVippetAnimation();
        activeMineCart.StopMineCart();
    }

    public void IncreaseTempoAfterUpgrade()
    {
        upgradesCounter++;
        activeMineCart.IncreaseSpeed();
        vippetModel.LevelUpPickAxe();
    }

    private void SpawnMineCart()
    {
        GameObject mc = Instantiate(mineCartPrefab);
        mc.transform.position = spawnPosition.position;

        activeMineCart = mc.GetComponent<MineCartSplineMover>();
        activeMineCart.AssignSpline(spline);
        activeMineCart.OnMineCartStopped += HandleMineCartStopped;

        activeMineCart.Initialized = true;

        if (MineCartStartRollSFX != null)
        {
            MineCartStartRollSFX.Play();
        }

        //Set speed based on upgrades
        for (int i = 0; i < upgradesCounter; i++)
        {
            activeMineCart.IncreaseSpeed();
        }
    }

    private void HandleMineCartStopped()
    {
        if (spawnGeodeRoutine == null)
        {
            spawnGeodeRoutine = StartCoroutine(SpawnGeodeInMineCart());
        }
    }

    private void HandleMineCartFinished()
    {
        ResetMineCart();

        //Tell Controller to spawn new lootbox()!
        FindAnyObjectByType<MiningGameController>().LootBoxReady = true;
        SpawnMineCart(); //Spawn new minecart
    }

    private void ResetMineCart()
    {
        activeMineCart.OnMineCartFinished -= HandleMineCartFinished;
        activeMineCart.DestroyMineCart();
        spawnGeodeRoutine = null;
    }

    private IEnumerator SpawnGeodeInMineCart()
    {
        miningParticles.Play();

        if (MineCartStopSqueakSFX != null)
        {
            MineCartStopSqueakSFX.Play();
        }
        if (MineCartNewGeodeAppearDebrisSFX != null)
        {
            MineCartNewGeodeAppearDebrisSFX.Play();
        }

        float waitTime = miningParticles.main.duration;

        yield return new WaitForSeconds(waitTime);

        activeMineCart.ShowGeodeInMineCart();
        activeMineCart.ContinueCart();

        if (MineCartNewGeodeAppearSFX != null)
        {
            MineCartNewGeodeAppearSFX.Play();
        }

        if (MineCartRollOutSFX != null)
        {
            MineCartRollOutSFX.Play();
        }

        activeMineCart.OnMineCartStopped -= HandleMineCartStopped;
        activeMineCart.OnMineCartFinished += HandleMineCartFinished;   
    }
}
