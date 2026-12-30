using System.Collections;
using UnityEngine;

public enum BootScene
{
    None,
    MiniGame1,
    MiniGame2,
    MiniGame3
}

public class OnStartManager : MonoBehaviour
{
    [SerializeField] private string firstSceneName = "Main";
    [SerializeField] private GameObject LoadAndSaveManagerPrefab;
    [SerializeField] private GameObject SceneTransitionManagerPrefab;
    [SerializeField] private GameObject loadingScreenUIPrefab;
    [SerializeField] private GameObject AudioManagerPrefab;

    [Header("Developer Testing")]
    [SerializeField] private BootScene overrideBootScene;
    [SerializeField] private bool clearSavedDataOnStarup = false;
    
    private SceneTransitionManager sceneTransitionManager;
    private LoadAndSaveManager loadAndSaveManager;
    private static bool initialized = false;

    //public static AsyncOperation mapBoxLoadOp;

    private void Awake()
    {
        if (initialized)
        {
            Destroy(gameObject);
            return;
        }

        initialized = true;
        DontDestroyOnLoad(gameObject);

        StartCoroutine(InitializeSystems());
    }

    private void InitializeManagers()
    {
        //Scene Transition Manager
        sceneTransitionManager.MainSceneName = firstSceneName;

        //Load And Save Manager
        loadAndSaveManager.Initialize();
    }

    private IEnumerator InitializeSystems()
    {
        Debug.Log("Initializing systems...");

        //Skip to next frame - to make sure Awake-calls are finished.
        yield return null;

        InstantiateManagers(); //Awake calls

        yield return null;

        InitializeManagers(); //Script communcation and other data initialization.

        yield return null;

#if UNITY_EDITOR //Boot to other scene directly - for easier testing.
        if (clearSavedDataOnStarup == true)
        {
            loadAndSaveManager.ResetAll();
        }
#endif

        yield return null;

        OpenFirstGameScene();

        yield return null;
    }

    private void InstantiateManagers()
    {
        //Scene Transition Manager
        GameObject stmGO = Instantiate(SceneTransitionManagerPrefab);
        stmGO.name = "SceneTransitionManager";
        sceneTransitionManager = stmGO.GetComponent<SceneTransitionManager>();

        //Load And Save Manager
        GameObject lasGO = Instantiate(LoadAndSaveManagerPrefab);
        lasGO.name = "LoadAndSaveManager";
        loadAndSaveManager = lasGO.GetComponent<LoadAndSaveManager>();

        //Loading Screen UI
        GameObject lsUI = Instantiate(loadingScreenUIPrefab);
        lsUI.name = "LoadingScreen";

        //Audio Manager
        if (AudioManagerPrefab != null)
        {
            GameObject amGO = Instantiate(AudioManagerPrefab);
            amGO.name = "AudioManager";
        }
    }

    private void OpenFirstGameScene()
    {

#if UNITY_EDITOR //Boot to other scene directly - for easier testing.
        if(overrideBootScene != BootScene.None)
        {
            SceneTransitionManager.Instance.OpenScene(overrideBootScene.ToString());
            return;
        }
#endif
        if (loadAndSaveManager.LoadVippetVariantID() != null)
        {
            SceneTransitionManager.Instance.OpenMainScene();
        }
        else
        {
            SceneTransitionManager.Instance.OpenScene("CharacterCreation");
        }
    }
}
