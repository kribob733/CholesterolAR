using UnityEngine;

[System.Serializable]
public class CampaignRewards
{
    public const int NoMerge = 1, NoBroccoli = 2, TimeLeft = 4;
    public int badges;
    public int lettuce, leek, broccoli;

    public int Record(bool perfect, bool merged, bool broccoliAvailable, bool usedBroccoli, float seconds)
    {
        int previous = badges;
        if (perfect && !merged) badges |= NoMerge;
        if (broccoliAvailable && !usedBroccoli) badges |= NoBroccoli;
        if (perfect && seconds >= 10) badges |= TimeLeft;
        return badges & ~previous;
    }

    public int Points(int openLevel)
    {
        int earned = (openLevel > 3 ? 1 : 0) + (openLevel > 8 ? 1 : 0)
                   + (openLevel > 11 ? 1 : 0) + (openLevel > 14 ? 1 : 0);
        return Mathf.Max(0, earned - lettuce - leek - broccoli);
    }

    public static float Next(Vegetable item, float time) => Mathf.Max(4, time - (item.broccoli ? 3 : 1));

    public float Cooldown(Vegetable item)
    {
        int steps = item.broccoli ? broccoli : item.unlockAfter == 0 ? lettuce : leek;
        return Mathf.Max(4, item.cooldown - (item.broccoli ? 3 : 1) * steps);
    }

    public bool Upgrade(Vegetable item, int openLevel)
    {
        if (openLevel <= item.unlockAfter || Points(openLevel) == 0 || Cooldown(item) <= 4) return false;
        if (item.broccoli) broccoli++;
        else if (item.unlockAfter == 0) lettuce++;
        else leek++;
        return true;
    }
}
