using UnityEngine;

public class MiningVippet : MonoBehaviour
{
    [SerializeField] private float miningAnimationSpeed = 0.5f;
    [SerializeField] private float speedIncreasePerUpgrade = 0.1f;
    [SerializeField] private GameObject[] pickAxeModels;
    [SerializeField] private ParticleSystem upgradeParticles;

    private Animator animator;
    private int currentPickAxeTier = 0;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();

        animator.SetFloat("miningSpeed", miningAnimationSpeed);

        UpdatePickAxeModel();
    }

    public void StartVippetAnimation()
    {
        animator.SetTrigger("StartDigging");
    }

    public void StopVippetAnimation()
    {
        animator.SetTrigger("StopDigging");
    }

    public void PlayLeveUpCelebration()
    {
        animator.SetTrigger("PickAxeLevelUp");
    }

    public void PlayBigCelebration()
    {
        animator.SetTrigger("CelebrateBig");
    }

    public void PlayMediumCelebration()
    {
        animator.SetTrigger("CelebrateMedium");
    }

    public void PlaySmallCelebration()
    {
        animator.SetTrigger("CelebrateSmall");
    }

    public void LevelUpPickAxe()
    {
        currentPickAxeTier++;
        UpdatePickAxeModel();
        IncreaseMiningSpeed();
        PlayLeveUpCelebration();
        upgradeParticles.Play();
    }

    private void IncreaseMiningSpeed()
    {
        miningAnimationSpeed += speedIncreasePerUpgrade;

        animator.SetFloat("miningSpeed", miningAnimationSpeed);
    }

    private void UpdatePickAxeModel()
    {
        foreach (var model in pickAxeModels)
        {
            model.SetActive(false);
        }

        if (currentPickAxeTier < pickAxeModels.Length)
        {
            pickAxeModels[currentPickAxeTier].SetActive(true);
        }
        else
        {
            Debug.LogWarning("Warning! Pickaxe model already displaying max tier");
            pickAxeModels[pickAxeModels.Length - 1].SetActive(true);
        }            
    }

    public void ResetAllValues()
    {
        currentPickAxeTier = 0;
        UpdatePickAxeModel();
        miningAnimationSpeed = 0.5f;
        animator.SetFloat("miningSpeed", miningAnimationSpeed);
    }
}
