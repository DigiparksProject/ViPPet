using UnityEngine;

public class NeedDecayRunner : MonoBehaviour
{
    [SerializeField] private VippetNeedSystem needSystem;

    private float lastRealtime;

    private void Start()
    {
        lastRealtime = Time.realtimeSinceStartup;
    }

    private void Update()
    {
        float now = Time.realtimeSinceStartup;
        float realDelta = now - lastRealtime;
        lastRealtime = now;

        needSystem.TickRealtime(realDelta);
    }
}