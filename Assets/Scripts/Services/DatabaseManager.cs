using Firebase;
using Firebase.Firestore;
using Firebase.Extensions;
using UnityEngine;

// Put in Main scene, or any scene that loads at start. This will initialize Firebase and Firestore for the entire app.
// Too avoid issues with multiple instances, this uses a singleton pattern and DontDestroyOnLoad.

public class DatabaseManager : MonoBehaviour
{
    public static DatabaseManager Instance;

    public FirebaseFirestore DB { get; private set; }
    public bool IsReady { get; private set; } = false;

    private void Awake()
    {
        // Singleton pattern
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitFirebase();
    }

    void InitFirebase()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.Result == DependencyStatus.Available)
            {
                DB = FirebaseFirestore.DefaultInstance;
                IsReady = true;

                Debug.Log("Firestore ready!");
            }
            else
            {
                Debug.LogError("Firebase init failed: " + task.Result);
            }
        });
    }
}