using UnityEngine;

public class MovingObstacleXAxis : MonoBehaviour
{
    public float maxOffSet = 3.5f;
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

        float offset = Mathf.Sin(t * speed) * maxOffSet;

        float newX = startLocalPos.x + offset;
        newX = Mathf.Clamp(newX, -maxOffSet, maxOffSet);

        transform.localPosition = new Vector3(newX, startLocalPos.y, startLocalPos.z);
    }
}