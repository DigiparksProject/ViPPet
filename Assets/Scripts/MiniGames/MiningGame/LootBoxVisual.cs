using System;
using System.Collections;
using UnityEngine;

public class LootBoxVisual : MonoBehaviour
{
    [SerializeField] private float maxShakeRotation = 30f;
    [SerializeField] private AnimationCurve shakeCurve;
    [SerializeField] private AnimationCurve openCurve;
    [SerializeField] private ParticleSystem shakeParticles;
    [SerializeField] private ParticleSystem explodeParticles;
    [SerializeField] private AudioSource ShakeSFX;
    [SerializeField] private AudioSource OpenLootBoxExplodeSFX;
    [SerializeField] private AudioSource[] OpenLootBoxSFX;
    [SerializeField] private GameObject[] geodeCrystalModels;
    private float shakeIntensity = 1.0f;
    private LootBoxTier visualTier;
    private Quaternion originalRotation;
    private Vector3 originalScale;
    private Coroutine shakeRoutine;
    private Coroutine explosionRoutine;

    public Action OnExplosionFinished;
    public float ShakeIntensity { get => shakeIntensity; set => shakeIntensity = value; }

    private void Awake()
    {
        foreach (var model in geodeCrystalModels)
        {
            model.SetActive(false);
        }
        explodeParticles.Stop();
    }

    public void StartShake()
    {
        if (shakeRoutine != null)
        {
            return;
        }

        originalRotation = Quaternion.identity;
        shakeRoutine = StartCoroutine(ShakeLootBox());
        shakeParticles.Play();
        if (ShakeSFX != null)
            {
            ShakeSFX.Play();
            }
        }

    public void StopShake()
    {
        if (shakeRoutine == null)
        {
            return;
        }

        StopCoroutine(shakeRoutine);
        shakeRoutine = null;
        shakeParticles.Stop();
        ShakeSFX.Stop();

        transform.localRotation = originalRotation;
    }


    public void OpenLootBox(LootBoxTier tier)
    {
        if (explosionRoutine != null)
        {
            return;
        }

        visualTier = tier;
        explosionRoutine = StartCoroutine(ExplodeAndOpen());
        OpenLootBoxExplodeSFX.Play();
    }

    private IEnumerator ShakeLootBox()
    {
        float time = 0f;

        while (true)
        {
            time += Time.deltaTime;

            float curveValue = shakeCurve.Evaluate(time * shakeIntensity);

            float angle = curveValue * maxShakeRotation;

            transform.localRotation = originalRotation * Quaternion.Euler(0f, angle, 0f);

            yield return null;
        }
    }

    private IEnumerator ExplodeAndOpen()
    {
        float time = 0f;

        originalScale = transform.localScale;

        Keyframe lastkey = openCurve[openCurve.length - 1];
        float lastKeyTime = lastkey.time;

        while(time < lastKeyTime)
        {
            time += Time.deltaTime;

            float curveValue = openCurve.Evaluate(time);

            transform.localScale = originalScale * (curveValue + 1f);

            yield return null;
        }

        explodeParticles.Play();
        OnExplosionFinished?.Invoke();

        SpawnOpenedGeode();
    }

    private void SpawnOpenedGeode()
    {
        transform.localScale = originalScale;

        //Disable current model
        Renderer r = GetComponent<Renderer>();
        r.enabled = false;

        //Show crystal model
        switch(visualTier)
        {
            case LootBoxTier.Common:
                geodeCrystalModels[0].SetActive(true);
                OpenLootBoxSFX[0].Play();
                break;
            case LootBoxTier.Uncommon:
                geodeCrystalModels[1].SetActive(true);
                OpenLootBoxSFX[1].Play();
                break;
            case LootBoxTier.Rare:
                geodeCrystalModels[2].SetActive(true);
                OpenLootBoxSFX[2].Play();
                break;
            case LootBoxTier.Epic:
                geodeCrystalModels[3].SetActive(true);
                OpenLootBoxSFX[3].Play();
                break;
            case LootBoxTier.Legendary:
                geodeCrystalModels[4].SetActive(true);
                OpenLootBoxSFX[4].Play();
                break;
        }
    }
}
