using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class VegetableBar : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public Vegetable[] items;
    public Image stamp;
    [Min(0)] public float stampSeconds;
    public CholesterolRound round;
    public bool instantDeveloper = true;
    bool instant;
    Vegetable selected;
    float tooFar;
    string distanceHint, hitsHint;
    int lastHits;
    int? dragFinger;

    public void ResetBar(GameSettings settings)
    {
        selected = null;
        HideStamp();
        instant = round.DeveloperRound && instantDeveloper;
        int open = settings.OpenLevel;
        foreach (var item in items)
        {
            item.locked.SetActive(!round.DeveloperRound && open <= item.unlockAfter);
            item.Configure(settings.rewards, instant);
        }
    }

    public void Choose(Vegetable item)
    {
        if (!round.Playing || !item.Ready) return;
        if (item == selected && item.Active) return;
        tooFar = 0;
        selected = item;
        selected.Select();
        round.menu.sounds.Play(round.menu.sounds.vegetable);
    }

    public void Tick(float seconds)
    {
        foreach (var item in items)
            item.Tick(seconds, item == selected);
        if (selected && !selected.Active) selected = null;
    }

    public string Hint()
    {
        if (!selected)
        {
            foreach (var item in items)
                if (item.Ready) return "Выберите овощ";
            return "Овощи восстанавливаются";
        }
        if (Time.time < tooFar) return distanceHint;
        if (selected.broccoli) return "Брокколи разделяет крупную клетку";
        if (selected.Waiting) return "Дождитесь следующего удара";
        int hits = round.field.HitsLeft;
        if (hits == 0) return "";
        if (hits != lastHits)
        {
            lastHits = hits;
            hitsHint = $"До разделения осталось попаданий - {hits}";
        }
        return hitsHint;
    }

    public void OnPointerDown(PointerEventData tap)
    {
        if (round.CanArrange && !dragFinger.HasValue && !round.field.Moving)
        {
            round.field.Pick(tap.position);
            if (round.field.Moving) dragFinger = tap.pointerId;
            return;
        }
        if (!round.Playing || !selected || selected.Waiting) return;
        Vegetable item = selected;
        bool hitTarget = round.Attack(tap.position, item, out bool outside);
        tooFar = outside ? Time.time + 1.5f : 0;
        if (outside) distanceHint = $"Цель далеко. Дальность - {item.range:0.#} м";
        if (!hitTarget || !isActiveAndEnabled) return;
        if (!instant) item.StartInterval();
        if (item.broccoli)
        {
            item.UseBroccoli();
            selected = null;
        }
        ShowStamp(item, tap.position);
    }

    void ShowStamp(Vegetable item, Vector2 position)
    {
        CancelInvoke(nameof(HideStamp));
        stamp.sprite = item.icon.sprite;
        stamp.transform.position = position;
        stamp.gameObject.SetActive(true);
        Invoke(nameof(HideStamp), stampSeconds);
    }

    public void OnDrag(PointerEventData tap)
    {
        if (dragFinger == tap.pointerId && round.CanArrange) round.field.Drag(tap.position);
    }

    public void OnPointerUp(PointerEventData tap)
    {
        if (dragFinger != tap.pointerId) return;
        round.field.Drop();
        dragFinger = null;
    }

    void HideStamp() => stamp.gameObject.SetActive(false);

    void OnDisable()
    {
        dragFinger = null;
        CancelInvoke(nameof(HideStamp));
        HideStamp();
    }
}

