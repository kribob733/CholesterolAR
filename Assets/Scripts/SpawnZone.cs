using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public sealed class SpawnZone
{
    readonly List<Rect> obstacles = new();
    readonly List<ARRaycastHit> hits = new();
    LineRenderer frame;
    public Rect Area { get; private set; }
    public BoxCollider Floor { get; private set; }

    public void Scan(ARPlane floor, ARPlaneManager planes, ARRaycastManager rays, float margin)
    {
        obstacles.Clear();
        foreach (var plane in planes.trackables)
        {
            if (plane == floor || plane.subsumedBy || plane.trackingState == TrackingState.None ||
                plane.boundary.Length < 3) continue;

            Bounds bounds = new Bounds(floor.transform.InverseTransformPoint(plane.center), Vector3.zero);
            foreach (var p in plane.boundary)
            {
                Vector3 world = plane.transform.TransformPoint(p.x, 0, p.y);
                bounds.Encapsulate(floor.transform.InverseTransformPoint(world));
            }
            AddObstacle(bounds, margin);
        }

        if (!Camera.main.TryGetComponent(out AROcclusionManager depth) || !depth.TryGetEnvironmentDepthTexture(out _)) return;
        for (int x = 1; x < 10; x++)
        for (int y = 1; y < 12; y++)
        {
            Vector2 pixel = new Vector2(Screen.width * x / 10f, Screen.height * y / 12f);
            if (!rays.Raycast(pixel, hits, TrackableType.Depth)) continue;
            Vector3 local = floor.transform.InverseTransformPoint(hits[0].pose.position);
            AddObstacle(new Bounds(local, Vector3.zero), margin);
        }
    }

    void AddObstacle(Bounds bounds, float margin)
    {
        if (bounds.max.y < 0.1f || bounds.min.y > 1.5f) return;
        obstacles.Add(Rect.MinMaxRect(bounds.min.x - margin, bounds.min.z - margin,
            bounds.max.x + margin, bounds.max.z + margin));
    }

    public bool StillFree(Transform plane)
    {
        Bounds bounds = new Bounds(plane.InverseTransformPoint(frame.transform.position), Vector3.zero);
        for (int i = 0; i < frame.positionCount; i++)
        {
            Vector3 corner = frame.transform.TransformPoint(frame.GetPosition(i));
            bounds.Encapsulate(plane.InverseTransformPoint(corner));
        }
        return Free(Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
    }

    bool Free(Rect area)
    {
        foreach (var obstacle in obstacles)
            if (obstacle.Overlaps(area)) return false;
        return true;
    }

    public bool TryFit(ARPlane plane, Vector3 aim, Vector2 size, out Rect area)
    {
        Vector3 local = plane.transform.InverseTransformPoint(aim);
        Vector2 center = new Vector2(local.x, local.z);
        for (int ring = 0; ring <= 3; ring++)
        for (int x = -ring; x <= ring; x++)
        for (int y = -ring; y <= ring; y++)
        {
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != ring) continue;
            Vector2 point = center + new Vector2(x, y) * 0.16f;
            area = new Rect(point - size / 2, size);
            if (!area.Contains(center) || !Free(area)) continue;
            if (Inside(plane, area.min) && Inside(plane, area.max) &&
                Inside(plane, new Vector2(area.xMin, area.yMax)) &&
                Inside(plane, new Vector2(area.xMax, area.yMin))) return true;
        }
        area = default;
        return false;
    }

    static bool Inside(ARPlane plane, Vector2 point)
    {
        var boundary = plane.boundary;
        bool inside = false;
        for (int i = 0, j = boundary.Length - 1; i < boundary.Length; j = i++)
        {
            Vector2 a = boundary[i], b = boundary[j];
            if ((a.y > point.y) != (b.y > point.y) &&
                point.x < a.x + (b.x - a.x) * (point.y - a.y) / (b.y - a.y))
                inside = !inside;
        }
        return inside;
    }

    public void Show(LineRenderer prefab, Transform parent, Rect area, Color color, bool wall = false)
    {
        Clear();
        Area = area;
        frame = Object.Instantiate(prefab, parent, false);
        frame.transform.localPosition = new Vector3(area.center.x, 0, area.center.y);
        frame.transform.localScale = new Vector3(area.width, 1, area.height);
        frame.startColor = frame.endColor = color;
        Floor = frame.GetComponent<BoxCollider>();
        Floor.enabled = !wall;
    }

    public void Clear()
    {
        if (frame)
        {
            frame.gameObject.SetActive(false);
            Object.Destroy(frame.gameObject);
        }
        frame = null;
        Floor = null;
        obstacles.Clear();
    }
}
