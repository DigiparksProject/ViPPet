using UnityEngine;

public class RotatingObstacleYAxis : MonoBehaviour
{
    public float rotationSpeed = 180f;

    void Start()
    {
        int randomStep = Random.Range(0, 4);
        float angle = randomStep * 90f;

        transform.localRotation = Quaternion.Euler(0f, angle, 0f);
    }

    void Update()
    {
        if (RunnerGameManager.Instance.state != GameState.Playing)
            return;

        transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f);
    }
}