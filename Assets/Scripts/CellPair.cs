using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CellPair
{
    [Min(1)] public float mergeSeconds = 4;
    [Range(1, 2)] public float mergedSize = 1.65f;
    [Range(1, 2)] public float damagedSize = 1.4f;
    readonly List<GameObject> members = new();
    readonly List<Vector3> origins = new();
    GameObject first, second;
    Vector3 startA, startB;
    float elapsed, size, freeze;
    bool finished;
    public int Limit { get; set; } = 2;
    public float ApproachTime => fast ? mergeSeconds * 0.75f : mergeSeconds;
    bool fast;
    public void Configure(int level)
    {
        Limit = Capacity(level);
        fast = level >= 6;
    }
    public int HitsLeft { get; private set; }
    public int Count => HitsLeft > 0 ? members.Count : 0;
    public bool HasMerged => finished || Count > 0;
    public static int Capacity(int level) => level <= 2 ? 1 : level < 11 ? 2 : level < 13 ? 3 : level < 15 ? 4 : 5;
    public bool IsResting(GameObject cell) => freeze > 0 && members.Contains(cell);
    public void TickRest(float seconds) => freeze = Mathf.Max(0, freeze - seconds);
    public bool IsLarge(GameObject cell) => HitsLeft > 0 && cell == first;

    public void Reset()
    {
        first = second = null;
        members.Clear();
        origins.Clear();
        finished = false;
        freeze = 0;
        HitsLeft = 0;
    }

    void FindClosest(List<GameObject> cells)
    {
        float shortest = float.MaxValue;
        for (int i = 0; i < cells.Count; i++)
        for (int j = i + 1; j < cells.Count; j++)
        {
            float distance = Vector3.Distance(cells[i].transform.position, cells[j].transform.position);
            if (distance >= shortest) continue;
            shortest = distance;
            first = cells[i];
            second = cells[j];
        }
        startA = first.transform.localPosition;
        startB = second.transform.localPosition;
        size = first.transform.localScale.x;
        elapsed = 0;
    }

    public void Move(List<GameObject> cells, float seconds, Plane[] view = null)
    {
        if (Limit < 2 || finished || cells.Count < 2) return;
        if (HitsLeft > 0)
        {
            if (Count >= Limit || Count == cells.Count) return;
            if (view != null && !GeometryUtility.TestPlanesAABB(view, first.GetComponent<Renderer>().bounds)) return;
            if (!second)
            {
                float best = float.MaxValue;
                foreach (var cell in cells)
                {
                    if (members.Contains(cell)) continue;
                    float distance = (cell.transform.localPosition - first.transform.localPosition).sqrMagnitude;
                    if (distance >= best) continue;
                    second = cell;
                    best = distance;
                }
                if (!second) return;
                startB = second.transform.localPosition;
                elapsed = 0;
            }
            elapsed += seconds;
            Vector3 destination = first.transform.localPosition;
            destination.y = startB.y;
            float progress = Mathf.Clamp01(elapsed / mergeSeconds);
            second.transform.localPosition = Vector3.Lerp(startB, destination, progress);
            if (progress >= 1) Absorb();
            return;
        }
        if (!first || !second) FindClosest(cells);
        elapsed += seconds;
        Vector3 middle = (startA + startB) / 2;
        first.transform.localPosition = Vector3.Lerp(startA, middle, elapsed / ApproachTime);
        second.transform.localPosition = Vector3.Lerp(startB, middle, elapsed / ApproachTime);
        if (Vector3.Distance(first.transform.localPosition, second.transform.localPosition) > size * 0.8f) return;
        first.transform.localPosition = middle;
        members.Add(first);
        origins.Add(startA);
        HitsLeft = 1;
        Absorb();
    }

    void Absorb()
    {
        members.Add(second);
        origins.Add(startB);
        second.SetActive(false);
        second = null;
        if (members.Count <= 4) HitsLeft++;
        Resize();
    }

    void Resize()
    {
        int damage = Mathf.Min(4, Count) - HitsLeft;
        float scale = Mathf.Max(1.15f, mergedSize + 0.18f * (Count - 2) - damage * (mergedSize - damagedSize));
        float diameter = size * scale;
        first.transform.localScale = Vector3.one * diameter;
        Vector3 position = first.transform.localPosition;
        position.y = startA.y + (diameter - size) / 2;
        first.transform.localPosition = position;
    }

    public void Hit(bool broccoli)
    {
        if (HitsLeft <= 0) return;
        HitsLeft = broccoli ? 0 : HitsLeft - 1;
        if (HitsLeft > 0) { Resize(); return; }
        if (second) second.transform.localPosition = startB;
        second = null;
        first.transform.localScale = Vector3.one * size;
        for (int i = 0; i < members.Count; i++)
        {
            members[i].transform.localPosition = origins[i];
            members[i].SetActive(true);
        }
        finished = true;
        freeze = 1;
    }

    public void BeforeRemoval(GameObject cell)
    {
        if (finished || (cell != first && cell != second)) return;
        if (HitsLeft == 0)
        {
            first.transform.localPosition = startA;
            second.transform.localPosition = startB;
            first = null;
        }
        second = null;
    }

    // Only the remaining targets are recreated after a lost anchor.
    public void Rebind(List<GameObject> cells)
    {
        int count = Count, hits = HitsLeft;
        bool split = finished;
        float left = freeze;
        Reset();
        if (split)
        {
            finished = true;
            freeze = left;
            members.AddRange(cells);
        }
        else if (count >= 2 && count <= cells.Count)
        {
            first = cells[0];
            startA = first.transform.localPosition;
            size = first.transform.localScale.x;
            for (int i = 0; i < count; i++)
            {
                members.Add(cells[i]);
                origins.Add(cells[i].transform.localPosition);
                if (i > 0) cells[i].SetActive(false);
            }
            first.transform.localPosition = (origins[0] + origins[1]) / 2;
            HitsLeft = hits;
            Resize();
        }
    }
}
