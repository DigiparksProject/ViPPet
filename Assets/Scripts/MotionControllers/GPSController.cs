using UnityEngine;
using System.Collections;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class GPSController : MonoBehaviour
{
    private bool gpsStarted = false;

    //Kanske Hide in Inspector
    public float Latitude;
    public float Longitude;
    public bool IsReady;


    // 10 sec log timer
    private float updateInterval = 10f;
    private float timer = 0f; 

    void Start()
    {
        StartCoroutine(InitializeGPS());
    }

    IEnumerator InitializeGPS()
    {
        // --- 1) PERMISSIONS (skip if Editor) ---
        #if UNITY_ANDROID
        if (!Application.isEditor) 
        {
            if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            {
                Permission.RequestUserPermission(Permission.FineLocation);
            }

            while (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            {
                Debug.Log("Waiting for location permission on device...");
                yield return new WaitForSeconds(1);
            }
        }
        #endif

        // --- 2) Wait for Unity Remote App ---
        if (Application.isEditor)
        {
            Debug.Log("Unity Remote: Väntar 3 sekunder för att stabilisera anslutningen...");
            yield return new WaitForSeconds(3);
        }

        // --- 3) CHECK ENABLED  ---
        if (!Application.isEditor && !Input.location.isEnabledByUser)
        {
            Debug.Log("Location service is disabled by the user.");
            yield break;
        }

        // --- 4) START GPS ---
        Input.location.Start(5f, 5f);
        Debug.Log("Attempting to start GPS...");

        int maxWait = 20;
        while (Input.location.status == LocationServiceStatus.Initializing && maxWait > 0)
        {
            yield return new WaitForSeconds(1);
            maxWait--;
        }

        if (maxWait <= 0)
        {
            Debug.Log("GPS init timeout (Remote kan vara segt).");
            yield break;
        }

        if (Input.location.status == LocationServiceStatus.Failed)
        {
            Debug.Log("Unable to determine device location.");
            yield break;
        }

        gpsStarted = true;
        IsReady = true;
        Debug.Log("GPS started successfully!");
    }

    void Update()
    {
        if (!gpsStarted || Input.location.status != LocationServiceStatus.Running) return;

        
        timer += Time.deltaTime; 

        if (timer >= updateInterval)
        {
            LogGPS();
            timer = 0f; 
        }
    }

    void LogGPS()
    {
        var data = Input.location.lastData;
        Latitude = data.latitude;
        Longitude = data.longitude;
        Debug.Log($"[GPS Update] Lat: {data.latitude}, Lon: {data.longitude} (Timer reset)");
    }

    void OnDisable()
    {
        if (gpsStarted)
            Input.location.Stop();
    }
}
