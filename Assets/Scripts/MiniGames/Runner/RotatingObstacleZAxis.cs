using UnityEngine;

public class RotatingObstacleZAxis : MonoBehaviour
{
    public float rotationSpeed = 180f;

    void Start()
    {
        int randomStep = Random.Range(0, 4);
        float angle = randomStep * 90f;

        transform.localRotation *= Quaternion.Euler(0f, 0f, angle);
    }

    void Update()
    {
        if (RunnerGameManager.Instance.state != GameState.Playing)
            return;

        transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
    }
}