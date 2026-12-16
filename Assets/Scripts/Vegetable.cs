using UnityEngine;
using UnityEngine.UI;

public class Vegetable : MonoBehaviour
{
    public Image icon;
    public int unlockAfter;
    [Min(0.1f)] public float range;
    [Min(0)] public float hitInterval;
    public bool InRange(Vector3 camera, Vector3 target) => Vector3.Distance(camera, target) <= range;
    public GameObject locked;
    public Text timer;
    public bool broccoli;
    [Min(0.1f)] public float duration = 7;
    [Min(0)] public float cooldown = 4;
    float active, rest, interval;
    public float Recovery { get; private set; }
    public void Configure(CampaignRewards rewards, bool instant)
    {
        Recovery = instant ? 0 : rewards.Cooldown(this);
        Clear();
    }
    public bool Waiting => interval > 0;
    public void StartInterval() => interval = hitInterval;
    public bool Ready => rest <= 0 && !locked.activeSelf;
    public bool Active => active > 0;

    public void Select()
    {
        if (active <= 0 && Ready) active = duration;
    }

    public void UseBroccoli()
    {
        active = 0;
        rest = Recovery;
        Tick(0, false);
    }

    public void Tick(float seconds, bool selected)
    {
        interval = Mathf.Max(0, interval - seconds);
        if (broccoli && !selected) active = 0;
        if (active > 0 && !broccoli)
        {
            active -= seconds;
            if (active <= 0) rest = Recovery;
        }
        else rest = Mathf.Max(0, rest - seconds);

        float left = broccoli ? rest : Mathf.Max(active, rest);
        timer.text = left > 0 ? Mathf.CeilToInt(left) + " с" : "";
        icon.color = Ready ? Color.white : Color.gray;
        float lift = selected && active > 0 ? 40 : 0;
        icon.rectTransform.anchoredPosition = Vector2.MoveTowards(
            icon.rectTransform.anchoredPosition, Vector2.up * lift, 360 * seconds);
    }

    public void Clear()
    {
        active = rest = interval = 0;
        icon.rectTransform.anchoredPosition = Vector2.zero;
        Tick(0, false);
    }
}

