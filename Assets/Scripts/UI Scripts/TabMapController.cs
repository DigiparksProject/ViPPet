using Firebase.Firestore;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class TabMapController
{
    private VisualElement root;
    private StepsController steps;
    private GPSController gps;

    // UI elements (labels)
    private Label latLabel;
    private Label lonLabel;
    private Label stepsLabel;
    private Label countLabel;
    private Button clickBtn;

    // Firebase
    private FirebaseFirestore db;
    private DocumentReference counterDoc;

    public TabMapController(
        VisualElement rootElement,
        GPSController gpsController,
        StepsController stepsController
    )
    {
        root = rootElement;
        gps = gpsController;
        steps = stepsController;

        Initialize();
        SetupFirebase();
    }

    private void Initialize()
    {
        if (root == null)
        {
            Debug.LogError("TabMapController: Root element is NULL");
            return;
        }

        latLabel = root.Q<Label>("gpsLatitude");
        lonLabel = root.Q<Label>("gpsLongitude");
        stepsLabel = root.Q<Label>("stepsCounter");

        countLabel = root.Q<Label>("firestoreCount");
        clickBtn = root.Q<Button>("clickBtn");

        clickBtn.clicked += OnButtonClicked;

        // Start scheduler to update UI every 2.5 sec
        root.schedule.Execute(UpdateUI).Every(2500);

        Debug.Log("TabMapController initialized (GPS + Steps ready).");
    }

    private void SetupFirebase()
    {
        db = FirebaseFirestore.DefaultInstance;
        // We will store the clicks in a collection called "gameData" 
        // in a document called "globalCounter"
        counterDoc = db.Collection("gameData").Document("globalCounter");

        // START LISTENING (Real-time update)
        counterDoc.Listen(snapshot => {
            if (snapshot.Exists)
            {
                // Get the count field, default to 0 if it doesn't exist
                long currentCount = snapshot.GetValue<long>("clickCount");
                countLabel.text = $"Firebase Clicks: {currentCount}";
            }
        });
    }

    private void OnButtonClicked()
    {
        counterDoc.SetAsync(new Dictionary<string, object> {
            { "clickCount", FieldValue.Increment(1) }
        }, SetOptions.MergeAll);
    }

    private void UpdateUI()
    {
        UpdateGPS();
        UpdateSteps();
    }

    private void UpdateGPS()
    {
        if (gps == null || latLabel == null || lonLabel == null) return;

        if (!gps.IsReady)
        {
            latLabel.text = "Searching for satellites...";
            lonLabel.text = "";
            return;
        }

        latLabel.text = $"Lat: {gps.Latitude:F6}";
        lonLabel.text = $"Lon: {gps.Longitude:F6}";
    }

    private void UpdateSteps()
    {
        if (steps == null || stepsLabel == null) return;

        if (!steps.isReady)
        {
            stepsLabel.text = "Waiting for pedometer...";
            return;
        }

        stepsLabel.text = $"Steps: {steps.currentSteps}";
    }

}
