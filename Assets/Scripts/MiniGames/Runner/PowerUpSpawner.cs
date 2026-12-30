using UnityEngine;

public class PowerUpSpawner : MonoBehaviour
{
    [Header("Power-Up Prefabs")]
    public GameObject boostPrefab;
    public GameObject doubleJumpPrefab;
    public GameObject shieldPrefab;

    [Header("Respawn Safety")]
    public float respawnDelay = 1f; // prevents re-spawning right under the player that just collected one

    private GameObject currentPowerUp;
    private float respawnTimer;

    void Start()
    {
        SpawnRandomPowerUp();
    }

    void Update()
    {
        if (RunnerGameManager.Instance.state != GameState.Playing)
            return;

        if (currentPowerUp == null)
        {
            respawnTimer += Time.deltaTime;

            if (respawnTimer >= respawnDelay)
            {
                SpawnRandomPowerUp();
            }
        }
    }

    void SpawnRandomPowerUp()
    {
        GameObject[] prefabs = { boostPrefab, doubleJumpPrefab, shieldPrefab };
        GameObject prefab = prefabs[Random.Range(0, prefabs.Length)];

        currentPowerUp = Instantiate(prefab, transform.position, transform.rotation, transform);
        respawnTimer = 0f;
    }
}
