using System.Collections.Generic;
using Mapbox.Utils;
using UnityEngine;

// A quest placed on the map. Stored by geo location so it can be rebuilt every time the map scene loads.
public class QuestPoiRecord
{
    public Vector2d location;
    public Quest quest;
    public string name;
    public bool done;
}

// Keeps spawned quest POIs alive across scene loads for the lifetime of the app.
public static class QuestPoiStore
{
    public static readonly List<QuestPoiRecord> Records = new List<QuestPoiRecord>();
    public static readonly List<Vector2d> FetchPoints = new List<Vector2d>(); // Locations we've already fetched POIs around.
    public static QuestPoiRecord Pending; // POI whose start popup is currently open.

    public static void MarkPendingDone()
    {
        if (Pending != null)
            Pending.done = true;
        Pending = null;
    }

    public static float DistanceMeters(Vector2d a, Vector2d b)
    {
        float metersPerLat = 111320f;
        float metersPerLon = 111320f * Mathf.Cos((float)a.x * Mathf.Deg2Rad);

        float dz = (float)(b.x - a.x) * metersPerLat;
        float dx = (float)(b.y - a.y) * metersPerLon;

        return Mathf.Sqrt(dx * dx + dz * dz);
    }
}
