using System.Collections.Generic;
using UnityEngine;

public static class TransformUtils
{
    /// <summary>Breadth-first search for a descendant (or root itself) with this exact name.</summary>
    public static Transform FindDeepChild(Transform root, string name)
    {
        if (root == null || string.IsNullOrEmpty(name)) return null;

        var queue = new Queue<Transform>();
        queue.Enqueue(root);
        while (queue.Count > 0)
        {
            Transform t = queue.Dequeue();
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) queue.Enqueue(t.GetChild(i));
        }
        return null;
    }
}
