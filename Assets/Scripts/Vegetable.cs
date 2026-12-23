using UnityEngine;
using UnityEngine.UI;

public class Vegetable : MonoBehaviour
{
    public Image icon;
    public Color readyColor, inactiveColor;
    [Min(0)] public float iconLift, iconSpeed;
    public int unlockAfter;
    [Min(0.1f)] public float range;
    [Min(0)] public float hitInterval;
    public bool InRange(Vector3 camera, Vector3 target) => Vector3.Distance(camera, target) <= range;
    public GameObject locked;
    public Text timer;
    public bool broccoli;
    [Tooltip("Время действия салата и порея. Брокколи действует до удара или смены овоща.")]
    [Min(0.1f)] public float duration = 7;
    [Min(0)] public float cooldown = 4;
    float active, rest, interval;
    int displayedSeconds = -1;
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
        if (!Active) active = broccoli ? float.PositiveInfinity : duration;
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

        int left = Mathf.CeilToInt(broccoli ? rest : Mathf.Max(active, rest));
        if (left != displayedSeconds)
        {
            displayedSeconds = left;
            timer.text = left > 0 ? left + " с" : "";
        }
        Color color = Ready ? readyColor : inactiveColor;
        if (icon.color != color) icon.color = color;
        Vector2 target = selected && Active ? Vector2.up * iconLift : Vector2.zero;
        var rect = icon.rectTransform;
        if (rect.anchoredPosition != target)
            rect.anchoredPosition = Vector2.MoveTowards(rect.anchoredPosition, target, iconSpeed * seconds);
    }

    public void Clear()
    {
        active = rest = interval = 0;
        icon.rectTransform.anchoredPosition = Vector2.zero;
        Tick(0, false);
    }
}

