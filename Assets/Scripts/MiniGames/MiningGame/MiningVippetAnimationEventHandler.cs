using UnityEngine;

public class MiningVippetAnimationEventHandler : MonoBehaviour
{
    public GameObject pickAxeSparksVFX;
    [SerializeField] AudioSource SFXPlayer;
    [SerializeField] AudioClip[] PickAxeSFX;

    private ParticleSystem sparksParticles;

    private void Awake()
    { 
        sparksParticles = pickAxeSparksVFX.GetComponent<ParticleSystem>();
    }

    public void PickAxeSparksEvent()
    {
        int RandomPickAxeSFXIndex = UnityEngine.Random.Range(0, (PickAxeSFX.Length));

        sparksParticles.Play();
        SFXPlayer.PlayOneShot(PickAxeSFX[RandomPickAxeSFXIndex]);
    }
}
