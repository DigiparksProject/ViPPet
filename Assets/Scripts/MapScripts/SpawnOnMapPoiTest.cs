using UnityEngine;
using UnityEngine.Networking;
using Mapbox.Unity.Location;
using Mapbox.Unity.Map;
using Mapbox.Map;
using Mapbox.Utils;
using Mapbox.Unity;
using System.Collections;
using System.Collections.Generic;

public class SpawnOnMapPoiCurrentLocation : MonoBehaviour
{
    [SerializeField] AbstractMap _map;
    [SerializeField] GameObject _markerPrefab;
    [SerializeField] float _spawnScale = 100f;

	[SerializeField]
	string _poiCategories = "park,playground,sports_field";
    [SerializeField] int _maxResults = 5;

    [Header("Persistence")]
    [Tooltip("How far (meters) the player must be from every previous fetch point before new quests are fetched.")]
    [SerializeField] float _refetchDistance = 300f;
    [Tooltip("Max quests kept on the map. The ones furthest from the player are removed first.")]
    [SerializeField] int _maxQuests = 50;
    [Tooltip("Real POIs closer than this (meters) to an existing quest are skipped.")]
    [SerializeField] float _duplicateDistance = 15f;
    [Tooltip("Optional. Used to find the player's location if the location provider has none.")]
    [SerializeField] Transform _playerTransform;

    Dictionary<QuestPoiRecord, GameObject> _markers = new Dictionary<QuestPoiRecord, GameObject>();
    bool _mapReady;
    bool _isFetching;

    [SerializeField] List<Quest> questPool;

    [Header("Debug")]
    [Tooltip("Spawns an extra POI right at the player's location, handy for testing quests.")]
    [SerializeField] bool _debugSpawnAtUserLocation = true;
    [Tooltip("If set, every POI opens this scene instead of MiniGame{miniGameSceneIndex + 1}. Leave empty to use the quest's own scene.")]
    [SerializeField] string _debugQuestSceneOverride = "MiniGame1";

    void OnEnable()
    {
        _mapReady = false;
        _isFetching = false;
        StartCoroutine(WaitForMapAndRestore());
    }

    void OnDisable()
    {
        _map.OnTilesStarting -= OnTilesStarting;

        foreach (var marker in _markers.Values)
            if (marker != null) Destroy(marker);
        _markers.Clear();
    }

    IEnumerator WaitForMapAndRestore()
    {
        float mapTimeout = 15f;
        while (_map.CenterLatitudeLongitude.x == 0 && _map.CenterLatitudeLongitude.y == 0)
        {
            mapTimeout -= Time.deltaTime;
            if (mapTimeout <= 0)
            {
                Debug.LogError("=== MAP NEVER GOT CENTER ===");
                yield break;
            }
            yield return null;
        }

        _mapReady = true;

        // Rebuild markers for quests spawned earlier this session.
        foreach (var record in QuestPoiStore.Records)
            SpawnMarker(record);

        Debug.Log($"=== Restored {QuestPoiStore.Records.Count} quest POIs ===");

        _map.OnTilesStarting += OnTilesStarting;
        TryFetchAtPlayer();
    }

    // Fires when the RangeAroundTransform extent loads new tiles, i.e. the player moved.
    void OnTilesStarting(List<UnwrappedTileId> tiles)
    {
        TryFetchAtPlayer();
    }

    void TryFetchAtPlayer()
    {
        if (!_mapReady || _isFetching) return;

        Vector2d player = GetPlayerLocation();
        foreach (var point in QuestPoiStore.FetchPoints)
        {
            if (QuestPoiStore.DistanceMeters(player, point) < _refetchDistance)
                return;
        }

        StartCoroutine(FetchAndSpawn(player));
    }

    Vector2d GetPlayerLocation()
    {
        var provider = LocationProviderFactory.Instance != null
            ? LocationProviderFactory.Instance.DefaultLocationProvider
            : null;

        if (provider != null)
        {
            Vector2d loc = provider.CurrentLocation.LatitudeLongitude;
            if (loc.x != 0 || loc.y != 0)
                return loc;
        }

        if (_playerTransform != null)
            return _map.WorldToGeoPosition(_playerTransform.position);

        return _map.CenterLatitudeLongitude;
    }

    IEnumerator FetchAndSpawn(Vector2d userLocation)
    {
        _isFetching = true;
        bool firstFetch = QuestPoiStore.FetchPoints.Count == 0;

        string q = "park";
        string lon = userLocation.y.ToString("F6", System.Globalization.CultureInfo.InvariantCulture);
        string lat = userLocation.x.ToString("F6", System.Globalization.CultureInfo.InvariantCulture);
        string url = $"https://api.mapbox.com/search/searchbox/v1/forward"
                   + $"?q={UnityWebRequest.EscapeURL(q)}"
                   + $"&proximity={lon},{lat}"
                   + $"&poi_category={_poiCategories}"
                   + $"&limit={_maxResults}";

        Debug.Log("=== Sending request to: " + url); // logged before the token is added, so it never ends up in logs

        // Same token the map uses, from Resources/Mapbox/MapboxConfiguration.txt (git-ignored).
        string accessToken = MapboxAccess.Instance.Configuration.AccessToken;
        UnityWebRequest www = UnityWebRequest.Get(url + $"&access_token={accessToken}");
        yield return www.SendWebRequest();

        Debug.Log("=== Response code: " + www.responseCode);

        FeatureCollection data = null;
        if (www.result == UnityWebRequest.Result.Success)
            data = JsonUtility.FromJson<FeatureCollection>(www.downloadHandler.text);
        else
            Debug.LogError("=== REQUEST FAILED: " + www.error);

        // Mark this spot as fetched even if the request failed, so we don't hammer the API. Fallback POIs still spawn.
        QuestPoiStore.FetchPoints.Add(userLocation);

        int totalToSpawn = Mathf.Max(_maxResults, 5);
        int spawned = 0;

        if (data != null && data.features != null)
        {
            foreach (var feature in data.features)
            {
                if (spawned >= totalToSpawn) break;

                var location = new Vector2d(feature.geometry.coordinates[1], feature.geometry.coordinates[0]);
                if (IsNearExistingQuest(location))
                    continue;

                AddQuest(location);
                spawned++;
            }
        }

        Debug.Log($"=== Spawned {spawned} real POIs ===");

        for (; spawned < totalToSpawn; spawned++)
            AddQuest(GetRandomLocationNearby(userLocation, 100f), "Fallback_POI");

        if (firstFetch && _debugSpawnAtUserLocation)
            AddQuest(userLocation, "DEBUG_UserLocation");

        EnforceCap(userLocation);

        Debug.Log("=== SPAWNING COMPLETE - total quests: " + QuestPoiStore.Records.Count);
        _isFetching = false;
    }

    bool IsNearExistingQuest(Vector2d location)
    {
        foreach (var record in QuestPoiStore.Records)
        {
            if (QuestPoiStore.DistanceMeters(location, record.location) < _duplicateDistance)
                return true;
        }
        return false;
    }

    void EnforceCap(Vector2d player)
    {
        while (QuestPoiStore.Records.Count > _maxQuests)
        {
            QuestPoiRecord furthest = null;
            float furthestDistance = -1f;

            foreach (var record in QuestPoiStore.Records)
            {
                float d = QuestPoiStore.DistanceMeters(player, record.location);
                if (d > furthestDistance)
                {
                    furthestDistance = d;
                    furthest = record;
                }
            }

            QuestPoiStore.Records.Remove(furthest);
            if (_markers.TryGetValue(furthest, out var marker))
            {
                if (marker != null) Destroy(marker);
                _markers.Remove(furthest);
            }
        }
    }

    void Update()
    {
        foreach (var pair in _markers)
        {
            if (pair.Value != null)
                pair.Value.transform.localPosition = _map.GeoToWorldPosition(pair.Key.location, true);
        }
    }

    Vector2d GetRandomLocationNearby(Vector2d center, float radiusMeters)
    {
        float metersPerLat = 111320f;
        float metersPerLon = 111320f * Mathf.Cos((float)center.x * Mathf.Deg2Rad);

        float angle = Random.Range(0f, Mathf.PI * 2f);

        float distance = Mathf.Sqrt(Random.Range(0f, 1f)) * radiusMeters;

        float offsetX = distance * Mathf.Cos(angle);
        float offsetZ = distance * Mathf.Sin(angle);

        double latOffset = offsetZ / metersPerLat;
        double lonOffset = offsetX / metersPerLon;

        return new Vector2d(center.x + latOffset, center.y + lonOffset);
    }

    void AddQuest(Vector2d location, string name = null)
    {
        if (questPool == null || questPool.Count == 0)
        {
            Debug.LogError("QuestPool is empty!");
            return;
        }

        var record = new QuestPoiRecord
        {
            location = location,
            quest = questPool[Random.Range(0, questPool.Count)],
            name = name
        };

        QuestPoiStore.Records.Add(record);
        SpawnMarker(record);
    }

    GameObject SpawnMarker(QuestPoiRecord record)
    {
        // Model per quest type and the done look are handled by PoiTestScript.
        var instance = Instantiate(_markerPrefab);

        instance.transform.localPosition = _map.GeoToWorldPosition(record.location, true);
        instance.transform.localScale = Vector3.one * _spawnScale;

        if (!string.IsNullOrEmpty(record.name))
            instance.name = record.name;

        // Assign data
        var poi = instance.GetComponent<PoiTestScript>();
        if (poi != null)
        {
            poi.quest = record.quest;
            poi.record = record;
            poi.questSceneOverride = _debugQuestSceneOverride;
        }

        _markers[record] = instance;

        return instance;
    }
}
