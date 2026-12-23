using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public sealed class MoleculeField : MonoBehaviour
{
    [Header("Камера и отслеживание")]
    public Camera arCamera;
    public AROcclusionManager depth;
    public ARPlaneManager planes;
    public ARRaycastManager raycasts;
    public ARAnchorManager anchors;

    [Header("Клетки")]
    public Renderer enemyPrefab;
    [Range(1, 8)] public int count = 5;
    [Range(0.1f, 0.5f)] public float diameter = 0.30f;
    [Range(0, 20)] public float swayDegrees = 7;
    [Min(0)] public float liftHeight = 0.18f;
    public CellPair pair = new CellPair();

    [Header("Игровая зона")]
    public LineRenderer framePrefab;
    public Color floorColor = Color.cyan, wallColor = new Color(1, 0.55f, 0.1f);
    [Range(0.05f, 0.3f)] public float clearance = 0.12f;
    [Min(0.1f)] public float wallSize = 0.35f;
    [Min(0.5f)] public float maxDistance = 3;
    [Range(1, 2)] public float widthRatio = 1.35f;

    float waveTime;
    public int HitsLeft => pair.HitsLeft;
    int dragged = -1;
    Rigidbody falling;
    float dropTime;
    public bool Moving => dragged >= 0 || falling;
    static readonly Vector2[] SpawnPoints =
    {
        new(0, 0), new(1, 1), new(0, 1), new(1, 0), new(0.5f, 0.5f),
        new(0.5f, 0), new(0.5f, 1), new(0, 0.5f)
    };
    readonly List<ARRaycastHit> screenHits = new();
    readonly List<Vector3> occupied = new();
    readonly List<Renderer> molecules = new();
    readonly Plane[] cameraPlanes = new Plane[6];
    readonly SpawnZone zone = new();
    ARAnchor anchor;
    GameObject group;
    float nextScan, showAfter, confirmBefore;
    bool shown;
    int anchorRequest;
    Pose referencePose;
    Vector3 previousCameraPosition, candidatePoint;

    public bool AnchorShifted { get; private set; }
    public ARPlane PreviewPlane { get; private set; }
    public Vector3? PlacementMarker { get; private set; }

    public bool Placed => anchor != null;
    public bool Visible => group != null && group.activeInHierarchy;
    public string ScanStatus { get; private set; } = "Наведите камеру на пол, стол или другую горизонтальную поверхность";

    void UpdateVisibility()
    {
        if (!Placed) return;

        float now = Time.unscaledTime;
        var current = new Pose(anchor.transform.position, anchor.transform.rotation);
        bool tracking = ARSession.state == ARSessionState.SessionTracking && anchor.trackingState == TrackingState.Tracking;
        Vector3 cameraPosition = arCamera.transform.position;
        bool cameraJump = Vector3.Distance(cameraPosition, previousCameraPosition) >
            Mathf.Max(0.16f, 4f * Time.unscaledDeltaTime);
        previousCameraPosition = cameraPosition;
        bool anchorJump = Vector3.Distance(current.position, referencePose.position) > (shown ? 0.18f : 0.04f) ||
            Quaternion.Angle(current.rotation, referencePose.rotation) > (shown ? 9f : 3f);

        if (anchorJump)
        {
            AnchorShifted = shown;
            referencePose = current;
        }
        if (!tracking || anchorJump || cameraJump)
            showAfter = now + (AnchorShifted ? 1.3f : 0.9f);

        bool visible = tracking && now >= showAfter;
        if (visible && (!shown || AnchorShifted))
        {
            referencePose = current;
            shown = true;
            PlacementMarker = null;
            AnchorShifted = false;
        }
        if (group.activeSelf != visible) group.SetActive(visible);
        if (tracking && !shown && now >= confirmBefore)
        {
            Clear();
            ScanStatus = "Поверхность найдена. Повторяем закрепление";
        }
    }

    public void TrySpawn(int alreadyHit)
    {
        if (occupied.Count > 0) Clear();
        if (PlacementMarker.HasValue || Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 0.5f;
        ARPlane previous = PreviewPlane;
        PreviewPlane = null;
        if (ARSession.state == ARSessionState.SessionTracking &&
            raycasts.Raycast(arCamera.pixelRect.center, screenHits, TrackableType.PlaneWithinPolygon))
            PreviewPlane = planes.GetPlane(screenHits[0].trackableId);

        if (!PreviewPlane || PreviewPlane.trackingState != TrackingState.Tracking ||
            PreviewPlane.alignment == PlaneAlignment.HorizontalDown)
        {
            zone.Clear();
            PreviewPlane = null;
            ScanStatus = "Наведите центр камеры на свободный пол или стол";
            return;
        }

        Vector3 point = screenHits[0].pose.position;
        if (previous != PreviewPlane || Vector3.Distance(point, candidatePoint) > 0.24f)
        {
            if (previous != PreviewPlane) zone.Clear();
            candidatePoint = point;
            ScanStatus = "Удерживайте телефон ровно";
            return;
        }

        if (PreviewPlane.alignment == PlaneAlignment.Vertical)
        {
            if (!zone.Floor && zone.TryFit(PreviewPlane, point, Vector2.one * wallSize, out Rect face))
                zone.Show(framePrefab, PreviewPlane.transform, face, wallColor, true);
            ScanStatus = "Стена. Для игры наведите камеру на пол или стол";
            return;
        }

        if (PreviewPlane.alignment != PlaneAlignment.HorizontalUp ||
            point.y >= arCamera.transform.position.y || screenHits[0].distance > maxDistance)
        {
            ScanStatus = "Наведите камеру на свободный участок поближе";
            return;
        }

        zone.Scan(PreviewPlane, planes, raycasts, depth, clearance);
        float side = count > 5 ? diameter * 3.6f : diameter * 3.1f;
        Vector2 size = new Vector2(side * widthRatio, side);
        if (!zone.TryFit(PreviewPlane, point, size, out Rect area) &&
            !zone.TryFit(PreviewPlane, point, new Vector2(size.y, size.x), out area) &&
            !zone.TryFit(PreviewPlane, point, Vector2.one * side, out area))
        {
            ScanStatus = "Покажите свободное место около метра шириной";
            return;
        }
        Vector3 center = PreviewPlane.transform.TransformPoint(area.center.x, 0, area.center.y);
        PlaceAnchor(new Pose(center, PreviewPlane.transform.rotation), area.size, point, alreadyHit);
    }

    async void PlaceAnchor(Pose pose, Vector2 size, Vector3 pointOnPlane, int alreadyHit)
    {
        if (!anchors.isActiveAndEnabled || anchors.subsystem == null) return;
        PlacementMarker = pointOnPlane;
        int request = ++anchorRequest;
        ScanStatus = "Закрепляем прямоугольную зону";
        var result = await anchors.TryAddAnchorAsync(pose);
        if (this == null || request != anchorRequest)
        {
            if (result.value != null && anchors != null && anchors.isActiveAndEnabled && anchors.subsystem != null)
                anchors.TryRemoveAnchor(result.value);
            return;
        }
        anchor = result.status.IsSuccess() ? result.value : null;
        if (anchor == null)
        {
            PlacementMarker = null;
            PreviewPlane = null;
            ScanStatus = "Повторяем закрепление молекул";
            return;
        }

        referencePose = new Pose(anchor.transform.position, anchor.transform.rotation);
        previousCameraPosition = arCamera.transform.position;
        showAfter = Time.unscaledTime + 0.9f;
        confirmBefore = Time.unscaledTime + 6f;
        shown = false;
        anchor.gameObject.name = "Якорь зоны";
        group = new GameObject("Содержимое зоны");
        group.transform.SetParent(anchor.transform, false);
        group.SetActive(false);
        Rect area = new Rect(-size / 2f, size);
        zone.Show(framePrefab, group.transform, area, floorColor);
        Vector2 span = size - Vector2.one * diameter;
        for (int i = 0; i < count; i++)
        {
            Vector2 point = SpawnPoints[i] - new Vector2(0.5f, 0.5f);
            occupied.Add(new Vector3(point.x * span.x, 0, point.y * span.y));
        }
        NextWave(alreadyHit, true);
    }

    public bool CheckSpace()
    {
        while (PreviewPlane && PreviewPlane.subsumedBy)
            PreviewPlane = PreviewPlane.subsumedBy;
        if (!PreviewPlane) return true;
        zone.Scan(PreviewPlane, planes, raycasts, depth, clearance);
        if (zone.StillFree(PreviewPlane.transform)) return true;
        Clear();
        ScanStatus = "В зоне препятствие. Наведите камеру на свободное место";
        return false;
    }

    void LateUpdate()
    {
        UpdateVisibility();
        if (Moving && !Visible) StopMoving();
        if (!falling) return;
        dropTime -= Time.deltaTime;
        if (dropTime <= 0 || falling.IsSleeping()) StopMoving();
    }

    public void Pick(Vector2 screen)
    {
        dragged = molecules.IndexOf(FindCell(screen));
    }

    public void Drag(Vector2 screen)
    {
        if (dragged < 0 || !Visible || !zone.Floor) return;
        Ray ray = arCamera.ScreenPointToRay(screen);
        if (!zone.Floor.Raycast(ray, out RaycastHit hit, 10)) return;
        Vector3 point = group.transform.InverseTransformPoint(hit.point);
        point.y = 0;
        Rect area = zone.Area;
        float r = diameter / 2;
        if (point.x < area.xMin + r || point.x > area.xMax - r ||
            point.z < area.yMin + r || point.z > area.yMax - r) return;
        for (int i = 0; i < occupied.Count; i++)
            if (i != dragged && Vector3.Distance(point, occupied[i]) < diameter + 0.05f) return;
        occupied[dragged] = point;
        molecules[dragged].transform.localPosition = point + Vector3.up * (r + liftHeight);
    }

    public void Drop()
    {
        if (dragged < 0 || !Visible) return;
        falling = molecules[dragged].GetComponent<Rigidbody>();
        falling.isKinematic = false;
        dropTime = 0.65f;
    }

    public void StopMoving()
    {
        if (falling) falling.isKinematic = true;
        if (dragged >= 0 && molecules[dragged])
            molecules[dragged].transform.localPosition = occupied[dragged] + Vector3.up * (diameter / 2 + 0.003f);
        dragged = -1;
        falling = null;
    }

    void MoveCells(float seconds)
    {
        waveTime += seconds;
        for (int i = 0; i < molecules.Count; i++)
        {
            if (!molecules[i].gameObject.activeSelf || pair.IsResting(molecules[i])) continue;
            float angle = Mathf.Sin(waveTime * 2 + i) * swayDegrees;
            molecules[i].transform.localRotation = Quaternion.Euler(0, angle, angle * 0.5f);
        }
        pair.Move(molecules, seconds, cameraPlanes);
        pair.TickRest(seconds);
    }

    public void NextWave(int alreadyHit = 0, bool rebind = false)
    {
        if (!rebind) pair.Reset();
        waveTime = 0;
        for (int i = alreadyHit; i < occupied.Count; i++)
        {
            var cell = Instantiate(enemyPrefab, group.transform);
            cell.transform.localPosition = occupied[i] + Vector3.up * (diameter / 2 + 0.003f);
            cell.transform.localScale = Vector3.one * diameter;
            molecules.Add(cell);
        }
        if (rebind) pair.Rebind(molecules);
    }

    public Vector2 UpdateCells(float seconds, bool playing)
    {
        GeometryUtility.CalculateFrustumPlanes(arCamera, cameraPlanes);
        if (playing) MoveCells(seconds);
        foreach (var cell in molecules)
        {
            if (!cell.gameObject.activeSelf) continue;
            if (GeometryUtility.TestPlanesAABB(cameraPlanes, cell.bounds)) continue;
            Vector2 direction = arCamera.transform.InverseTransformPoint(cell.transform.position);
            return direction == Vector2.zero ? Vector2.right : direction;
        }
        return Vector2.zero;
    }

    Renderer FindCell(Vector2 screenPoint)
    {
        Rect view = arCamera.pixelRect;
        if (!Visible || !view.Contains(screenPoint)) return null;

        Renderer nearest = null;
        float nearestDistance = float.PositiveInfinity;
        float minimumRadius = Mathf.Max(18f, Mathf.Min(view.width, view.height) * 0.03f);
        foreach (var molecule in molecules)
        {
            if (!molecule.gameObject.activeSelf) continue;
            Vector3 center = molecule.transform.position;
            Vector3 screen = arCamera.WorldToScreenPoint(center);
            if (screen.z <= arCamera.nearClipPlane || screen.z >= arCamera.farClipPlane)
                continue;
            Vector3 edge = arCamera.WorldToScreenPoint(center + arCamera.transform.right * (molecule.transform.localScale.x / 2f));
            float radius = Mathf.Max(minimumRadius, Mathf.Abs(edge.x - screen.x));
            float distance = Vector2.Distance(screenPoint, screen);
            if (distance > radius || distance >= nearestDistance) continue;
            nearestDistance = distance;
            nearest = molecule;
        }
        if (nearest && raycasts.subsystem != null && raycasts.Raycast(screenPoint, screenHits, TrackableType.Depth))
        {
            float front = Vector3.Distance(arCamera.transform.position, nearest.transform.position)
                - nearest.transform.localScale.x / 2;
            if (screenHits[0].distance + 0.05f < front) return null;
        }
        return nearest;
    }

    public bool Hit(Vector2 screenPoint, Vegetable item, out bool destroyed, out bool outside)
    {
        destroyed = outside = false;
        Renderer cell = FindCell(screenPoint);
        if (!cell) return false;
        outside = !item.InRange(arCamera.transform.position, cell.transform.position);
        if (outside) return false;
        bool broccoli = item.broccoli;
        if (pair.IsLarge(cell))
        {
            pair.Hit(broccoli);
            return true;
        }
        if (broccoli) return false;
        pair.BeforeRemoval(cell);
        molecules.Remove(cell);
        Destroy(cell.gameObject);
        destroyed = true;
        return true;
    }

    public void Clear()
    {
        StopMoving();
        anchorRequest++;
        AnchorShifted = false;
        if (group != null)
        {
            group.SetActive(false);
            Destroy(group);
        }
        if (anchor != null && anchors != null && anchors.isActiveAndEnabled && anchors.subsystem != null)
            anchors.TryRemoveAnchor(anchor);
        group = null;
        anchor = null;
        zone.Clear();
        PreviewPlane = null;
        PlacementMarker = null;
        occupied.Clear();
        molecules.Clear();
    }

    void OnDestroy() => Clear();
}
