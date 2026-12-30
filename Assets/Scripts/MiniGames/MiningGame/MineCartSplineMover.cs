using System;
using UnityEngine;
using UnityEngine.Splines;

public class MineCartSplineMover : MonoBehaviour
{
    [SerializeField] private float speed = 0.1f;
    [SerializeField] private float speedIncreasePerUpgrade = 0.1f;

    [Header("Stop Point")]
    [Range(0f, 1f)]
    [SerializeField] private float stopPoint = 0.4f;
    [SerializeField] private GameObject geodeModel;

    public Action OnMineCartStopped;
    public Action OnMineCartFinished;
    private SplineContainer spline;
    private float progress = 0f;
    private bool canContinue = false;
    private bool initialized = false;

    public bool Initialized { get => initialized; set => initialized = value; }

    void Update()
    {
        if(initialized != true) //Make sure to not start moving before initialization is complete.
        {
            return;
        }
        
        // Stop at the designated point until triggered.
        if (progress >= stopPoint && !canContinue)
        {
            progress = stopPoint;
            MoveCart();

            OnMineCartStopped?.Invoke();
            return;
        }

        progress += Time.deltaTime * speed;

        // Don't go past the end.
        progress = Mathf.Min(progress, 1f);

        if (progress >= 1f)
        {
            OnMineCartFinished?.Invoke();
        }
        else
        {
            MoveCart();
        }
    }

    private void MoveCart()
    {
        Vector3 position = spline.EvaluatePosition(progress);
        Vector3 forward = spline.EvaluateTangent(progress);

        transform.position = position;

        if (forward.sqrMagnitude > 0.001f)
        {
            transform.rotation =
                Quaternion.LookRotation(forward, Vector3.up) *
                Quaternion.Euler(0f, 90f, 0f);
        }
    }

    // Call this from your trigger.
    public void ContinueCart()
    {
        canContinue = true;
    }

    public void AssignSpline(SplineContainer s)
    {
        spline = s;
    }

    public void ShowGeodeInMineCart()
    {
        geodeModel.SetActive(true);
    }

    public void DestroyMineCart()
    {
        Destroy(gameObject);
    }

    public void IncreaseSpeed()
    {
        speed += speedIncreasePerUpgrade;
    }

    public void StopMineCart()
    {
        speed = 0f;
    }
}
