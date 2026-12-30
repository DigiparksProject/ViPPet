using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class LoadingScreenController : MonoBehaviour
{
    public static LoadingScreenController Instance;

    private UIDocument document;

    public float iconAminTime = 3f;
    public float fadeTime = 0.2f;

    private VisualElement loadingOverlay;
    private Image loadingIcon;

    private IEnumerator loadingCoroutine;

    private void Awake()
    {
        if (Instance != null)
        {
            Debug.LogWarning("Warning! Another SceneTransitionManager already exists. Duplicate object has been destroyed");
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        loadingCoroutine = LoadingIconAnimation();

        document = GetComponent<UIDocument>();

        loadingOverlay = document.rootVisualElement.Q("LoadingScreenOverlay");
        loadingIcon = document.rootVisualElement.Q("LoadingIcon") as Image;
        loadingIcon.style.transitionDuration = new List<TimeValue>() { new TimeValue(iconAminTime, TimeUnit.Second) };
    }

    public void ShowLoadingScreen()
    {
        loadingOverlay.RemoveFromClassList("disabled");
        loadingOverlay.RemoveFromClassList("overlayInvisible");

        StartCoroutine(loadingCoroutine);
    }

    public void HideLoadingScreen()
    {
        StopCoroutine(loadingCoroutine);

        //Reset icon
        loadingIcon.RemoveFromClassList("iconAminatedEnd");

        StartCoroutine(ScreenOverlayFadeOut());
    }

    private IEnumerator LoadingIconAnimation()
    {
        //Simple UI animation to make icon lerp between two rotations until coroutine is stopped.
        while (true)
        {
            loadingIcon.AddToClassList("iconAnimatedEnd");

            yield return new WaitForSeconds(iconAminTime);

            loadingIcon.RemoveFromClassList("iconAnimatedEnd");

            yield return new WaitForSeconds(iconAminTime);
        }
    }

    private IEnumerator ScreenOverlayFadeOut()
    {
        loadingOverlay.AddToClassList("overlayInvisible");

        yield return new WaitForSeconds(fadeTime);

        loadingOverlay.AddToClassList("disabled");
    }
}
