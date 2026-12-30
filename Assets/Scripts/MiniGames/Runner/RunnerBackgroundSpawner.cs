using UnityEngine;

public class RunnerBackgroundSpawner : MonoBehaviour
{
    [Header("City Groups")]
    [SerializeField] private Transform left;
    [SerializeField] private Transform right;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1f;

    [Header("Loop")]
    [SerializeField] private float recycleDistance = 30f;
    [SerializeField] private float citySpacing = 20f;

    private Transform[] leftCities;
    private Transform[] rightCities;

    private void Awake()
    {
        SetupCities();
    }

    private void SetupCities()
    {
        leftCities = GetChildren(left);
        rightCities = GetChildren(right);
    }

    private Transform[] GetChildren(Transform parent)
    {
        Transform[] children = new Transform[parent.childCount];

        for (int i = 0; i < parent.childCount; i++)
        {
            children[i] = parent.GetChild(i);
        }

        return children;
    }

    private void Update()
    {
        if (RunnerGameManager.Instance.state != GameState.Playing)
            return;

        MoveCities(leftCities);
        MoveCities(rightCities);
    }

    private void MoveCities(Transform[] cities)
    {
        foreach (Transform city in cities)
        {
            city.Translate(
                Vector3.back * moveSpeed * Time.deltaTime,
                Space.World
            );
        }

        RecycleCity(cities);
    }

    private void RecycleCity(Transform[] cities)
    {
        // Find the city furthest behind.
        Transform furthestBehind = cities[0];

        foreach (Transform city in cities)
        {
            if (city.position.z < furthestBehind.position.z)
            {
                furthestBehind = city;
            }
        }

        // Recycle once the city has reached the recycle distance.
        if (furthestBehind.position.z <= transform.position.z - recycleDistance)
        {
            // Find the city furthest ahead.
            Transform furthestAhead = cities[0];

            foreach (Transform city in cities)
            {
                if (city.position.z > furthestAhead.position.z)
                {
                    furthestAhead = city;
                }
            }

            // Move the old city directly behind the furthest-ahead city.
            furthestBehind.position = new Vector3(
                furthestBehind.position.x,
                furthestBehind.position.y,
                furthestAhead.position.z + citySpacing
            );
        }
    }
}