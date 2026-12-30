using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;


public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance;
    public string MainSceneName { get => mainSceneName; set => mainSceneName = value; }
    private string mainSceneName;

    public float minTransitionWaitTime = 0.7f;

    private AsyncOperation transitionLoadOperation;
    private string sceneToOpen;
    private bool sceneTransitionAllowed;


    private void Awake()
    {
        if(Instance != null)
        {
            Debug.LogWarning("Warning! Another SceneTransitionManager already exists. Duplicate object has been destroyed");
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        sceneTransitionAllowed = true;
    }

    public void OpenMainScene()
    {
        if (!string.IsNullOrEmpty(MainSceneName))
        {
            StartCoroutine(DoSceneTransition(MainSceneName));
        }
        else
        {
            Debug.LogWarning("Warning! MainSceneName has not been set. Transition to main scene will fail!");
        }
    }

    public void OpenScene(string sceneName)
    {
        //Check if intention is to load main scene and redirect method call in that case.
        if (sceneName == MainSceneName)
        {
            OpenMainScene();
        }
        else
        {
            StartCoroutine(DoSceneTransition(sceneName));
        }
    }

    public void RestartScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private IEnumerator DoSceneTransition(string scene)
    {
        //Check if transition is allowed
        if(!sceneTransitionAllowed)
        {
            Debug.LogWarning("Warning! Scene transition already in progress. Can't start a new transition yet.");
            yield break;
        }
        if(SceneManager.GetActiveScene().name == scene)
        {
            Debug.LogWarning("Warning! Trying to open a scene that is already active. Nothing will happen.");
            yield break;
        }

        //Set up for transition and play animation
        sceneTransitionAllowed = false;
        sceneToOpen = scene;
        LoadingScreenController.Instance.ShowLoadingScreen();

        //Preload scene
        yield return StartCoroutine(LoadTransitionScene());
        Debug.Log(sceneToOpen + " scene loaded and ready for activation!");

        //Wait for animation
        yield return new WaitForSeconds(minTransitionWaitTime);

        //Transition to scene
        yield return StartCoroutine(ActivateTransitionScene());
        Debug.Log("Transition to " + sceneToOpen + " scene is done!");
        
        //Unload old scenes
        yield return StartCoroutine(UnloadPreviousScenes());
        Debug.Log("Finished unloading old scenes");

        //Skip one frame to make sure Awake-calls are done.
        yield return null;

        //Finish transition
        LoadingScreenController.Instance.HideLoadingScreen();
        sceneTransitionAllowed = true;
        Debug.Log("Transition flow done");
    }

    private IEnumerator LoadTransitionScene()
    {
        transitionLoadOperation = SceneManager.LoadSceneAsync(sceneToOpen, LoadSceneMode.Additive);
        transitionLoadOperation.allowSceneActivation = false;

        while(transitionLoadOperation.progress < 0.9f)
        {
            yield return null;
        }
    }

    private IEnumerator ActivateTransitionScene()
    {
        transitionLoadOperation.allowSceneActivation = true;
        while(!transitionLoadOperation.isDone)
        {
            yield return null;
        }

        yield return null;

        Scene loadedScene = SceneManager.GetSceneByName(sceneToOpen);

        if(loadedScene.IsValid())
        {
            SceneManager.SetActiveScene(loadedScene);
        }
        else
        {
            Debug.LogError("Loaded scene is not valid: " + sceneToOpen);
        }

        transitionLoadOperation = null;
    }

    private IEnumerator UnloadPreviousScenes()
    {
        Scene activeScene = SceneManager.GetActiveScene();

        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            Scene scene = SceneManager.GetSceneAt(i);

            if (scene == activeScene)
                continue;

            if (scene.name == "DontDestroyOnLoad")
                continue;

            yield return SceneManager.UnloadSceneAsync(scene);
        }
    }
}
