using System;
using System.Collections;
using UnityEngine;

public class LootBoxCartMover : MonoBehaviour
{
    [SerializeField] private Transform startPosition;
    [SerializeField] private Transform visiblePosition;
    [SerializeField] private Transform endPosition;
    [SerializeField] private AnimationCurve enterCurve;
    [SerializeField] private AnimationCurve exitCurve;
    [SerializeField] private float moveDuration = 2f;

    public Action OnReachedEndPosition;
    private bool cartExiting = false;

    private Coroutine moveCoroutine;

    private void Awake()
    {
        transform.position = startPosition.position;
    }

    public void ResetValuesForRestart()
    {
        StopAllCoroutines();
        transform.position = startPosition.position;
    }

    public void MoveToBeVisible()
    {
        StartMove(visiblePosition);
    }

    public void MoveToEnd()
    {
        cartExiting = true;
        StartMove(endPosition);
    }

    public void ResetCart()
    {
        transform.position = startPosition.position;
        cartExiting = false;
    }

    private void StartMove(Transform target)
    {
        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
        }

        moveCoroutine = StartCoroutine(MoveTo(target));
    }


    private IEnumerator MoveTo(Transform target)
    {
        Vector3 start = transform.position;
        Vector3 end = target.position;

        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / moveDuration);

            // Apply the S-curve
            float curvedT = enterCurve.Evaluate(t);

            if(cartExiting == true)
            {
                //Override curve with exit curve value instead
                curvedT = exitCurve.Evaluate(t);
            }

            transform.position = Vector3.Lerp(start, end, curvedT);

            yield return null;
        }

        // Make sure we end exactly at the target
        transform.position = end;

        moveCoroutine = null;

        if(cartExiting)
        {
            OnReachedEndPosition?.Invoke();
            ResetCart();
        }
    }
}
