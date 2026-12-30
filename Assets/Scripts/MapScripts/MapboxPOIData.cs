using System;

[Serializable]
public class Geometry
{
    public double[] coordinates; // [lon, lat]
}

[Serializable]
public class Properties
{
    public string name;
}

[Serializable]
public class Feature
{
    public string id;
    public string type;
    public Geometry geometry;
    public Properties properties;
}

[Serializable]
public class FeatureCollection
{
    public string type;
    public Feature[] features;
}