using UnityEngine;

public class MovingObstacleYAxis : MonoBehaviour
{
    public float maxOffSet = 2f;
    public float speed = 2f;

    private Vector3 startLocalPos;
    private float t;

    void Start()
    {
        startLocalPos = transform.localPosition;
    }

    void Update()
    {
        if (RunnerGameManager.Instance.state != GameState.Playing)
            return;

        t += Time.deltaTime;

        float obstacleHeight = 0.5f;

        float offset = Mathf.Abs(Mathf.Sin(t * speed)) * maxOffSet;
        float newY = startLocalPos.y + offset;

        float maxY = startLocalPos.y + maxOffSet;
        newY = Mathf.Clamp(newY, obstacleHeight, maxY);

        transform.localPosition = new Vector3(startLocalPos.x, newY, startLocalPos.z);
    }
}