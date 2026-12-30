using UnityEngine;

public class MiningPickAxe : MonoBehaviour
{
    public Color[] UpgradeStagesColors;
    public float animationSpeed = 1f;
    public float animationSpeedIncrease = 0.5f;

    private Animator animator;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    public void StartAnimation()
    {
        if (animator != null)
        {
            animator.SetBool("Digging", true);
        }
    }

    public void StopAnimation()
    {
        if (animator != null)
        {
            animator.SetBool("Digging", false);
        }
    }

    public void UpgradeToStage(int stage)
    {
        GetComponent<SpriteRenderer>().color = UpgradeStagesColors[stage];
    }

}
