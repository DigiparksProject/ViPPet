using UnityEngine;

public class CustomParticleTrigger : MonoBehaviour
{
    // Subsystem goes here
    public ParticleSystem SubParticleSystem;

    // How many particles you want the subsystem to spawn?
    public int spawnCount = 1;

    private ParticleSystem LeadParticleSystem;
    private ParticleSystem.Particle[] particles;

    void Start()
    {
        LeadParticleSystem = GetComponent<ParticleSystem>();

        // Ensure System B triggers the callback when particles die
        var main = LeadParticleSystem.main;
        main.stopAction = ParticleSystemStopAction.Callback;
    }

    // This triggers when Particle System B finishes its loop or all particles die
    void OnParticleSystemStopped()
    {
        if (SubParticleSystem != null)
        {
            // Spawns particles at Particle System A's own current position
            SubParticleSystem.Emit(spawnCount);
        }
    }
}