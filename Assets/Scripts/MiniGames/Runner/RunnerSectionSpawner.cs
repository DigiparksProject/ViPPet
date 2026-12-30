using System.Collections.Generic;
using UnityEngine;

public class RunnerSectionSpawner : MonoBehaviour
{
    [Header("Start Section (optional, obstacle-free runway)")]
    public Transform startSection;

    [Header("Section Pools (ordered 0..N — the whole sequence spawns as one block)")]
    public List<Transform> easySections;
    public List<Transform> mediumSections;
    public List<Transform> hardSections;
    public List<Transform> tunnelSections;

    [Header("Difficulty Progression")]
    public int randomBlocks = 3;         // easy/medium/hard blocks picked at random before settling into endless hard (randomized 2-3 at reset)
    public int initialSectionCount = 6;  // sections pre-filled at reset/start

    [Header("Tunnel Frequency")]
    // Difficulty blocks between tunnels. A tunnel spawns its whole sequence
    // in list order (e.g. entrance -> middle -> exit).
    public int tunnelIntervalMin = 2;
    public int tunnelIntervalMax = 4;

    [Header("Spawner Settings")]
    public float speedIncrease = 1f;
    public float speedMax = 15f;
    public float recycleBuffer = 5f;

    private const float sectionLength = 23.2f;

    private readonly List<Transform> sections = new List<Transform>();
    private readonly List<float> sectionLengths = new List<float>();
    private readonly Queue<Transform> pendingPieces = new Queue<Transform>();

    private int difficultyBlocksSpawned;  // easy/medium/hard blocks queued so far
    private int blocksUntilTunnel;        // difficulty blocks left before the next tunnel

    void Start()
    {
        if (startSection != null) startSection.gameObject.SetActive(false);
        DisableTemplates(easySections);
        DisableTemplates(mediumSections);
        DisableTemplates(hardSections);
        DisableTemplates(tunnelSections);

        ResetSections();
    }

    // The pool entries are the original scene objects, not prefab assets -
    // disable them so only their spawned clones are visible.
    void DisableTemplates(List<Transform> pool)
    {
        if (pool == null) return;
        foreach (Transform t in pool)
        {
            if (t != null) t.gameObject.SetActive(false);
        }
    }

    Transform SpawnClone(Transform template, float atZ)
    {
        Transform instance = Instantiate(template, transform);
        instance.gameObject.SetActive(true);
        instance.position = new Vector3(template.position.x, template.position.y, atZ);

        sections.Add(instance);
        sectionLengths.Add(sectionLength);
        return instance;
    }

    void Update()
    {
        if (RunnerGameManager.Instance.state != GameState.Playing)
            return;

        MoveSections();
        RecycleSectionsIfNeeded();
    }

    void MoveSections()
    {
        float speed = RunnerGameManager.Instance.gameSpeed;
        Vector3 move = Vector3.back * speed * Time.deltaTime;
        foreach (Transform section in sections)
        {
            section.position += move;
        }
    }

    void RecycleSectionsIfNeeded()
    {
        if (sections.Count == 0) return;

        Transform first = sections[0];
        float firstLength = sectionLengths[0];

        if (first.position.z + firstLength / 2 < -recycleBuffer)
        {
            Transform last = sections[sections.Count - 1];
            float lastLength = sectionLengths[sections.Count - 1];
            float nextZ = last.position.z + lastLength;

            sections.RemoveAt(0);
            sectionLengths.RemoveAt(0);
            Destroy(first.gameObject);

            SpawnNextSection(nextZ);

            RunnerGameManager.Instance.IncreaseBaseSpeed(speedIncrease);
            RunnerGameManager.Instance.AddScore(1);
        }
    }

    // Spawns one section piece. Whole pool sequences are queued a block at a
    // time so the runway always keeps one piece per recycled piece.
    void SpawnNextSection(float atZ)
    {
        if (pendingPieces.Count == 0)
            QueueNextBlock();

        if (pendingPieces.Count == 0) return;  // nothing configured — bail rather than spin

        SpawnClone(pendingPieces.Dequeue(), atZ);
    }

    // Chooses the next block (a full pool sequence) and queues every piece in order.
    void QueueNextBlock()
    {
        List<Transform> pool;

        if (blocksUntilTunnel <= 0 && HasEntries(tunnelSections))
        {
            blocksUntilTunnel = Random.Range(tunnelIntervalMin, tunnelIntervalMax + 1);
            pool = tunnelSections;
            Debug.Log($"[Runner] Tunnel block queued ({tunnelSections.Count} pieces), next tunnel in {blocksUntilTunnel} blocks");
        }
        else
        {
            blocksUntilTunnel--;
            pool = NextDifficultyPool();
            difficultyBlocksSpawned++;
        }

        if (!HasEntries(pool)) pool = hardSections;
        if (!HasEntries(pool)) return;

        foreach (Transform piece in pool)
        {
            if (piece != null) pendingPieces.Enqueue(piece);
        }
    }

    // First block is always easy; then random easy/medium/hard for the rest of
    // the first `randomBlocks` blocks; after that, endless hard.
    List<Transform> NextDifficultyPool()
    {
        if (difficultyBlocksSpawned == 0)
            return easySections;

        if (difficultyBlocksSpawned >= randomBlocks)
            return hardSections;

        return Random.Range(0, 3) switch
        {
            0 => easySections,
            1 => mediumSections,
            _ => hardSections,
        };
    }

    static bool HasEntries(List<Transform> pool) => pool != null && pool.Count > 0;

    public void ResetSections()
    {
        foreach (Transform section in sections)
        {
            if (section != null) Destroy(section.gameObject);
        }
        sections.Clear();
        sectionLengths.Clear();
        pendingPieces.Clear();

        difficultyBlocksSpawned = 0;
        blocksUntilTunnel = Random.Range(tunnelIntervalMin, tunnelIntervalMax + 1);
        randomBlocks = Random.Range(2, 4);

        float currentZ = 0f;

        if (startSection != null)
        {
            SpawnClone(startSection, currentZ);
            currentZ += sectionLength;
        }

        for (int i = 0; i < initialSectionCount; i++)
        {
            SpawnNextSection(currentZ);
            currentZ += sectionLength;
        }
    }
}
