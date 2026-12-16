using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class VegetableBar : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public Vegetable[] items;
    public Image stamp;
    public CholesterolRound round;
    [Tooltip("Интервалы между успешными попаданиями из настроек овощей.")]
    public bool useProjectIntervals;
    public bool instantDeveloper = true;
    bool instant;
    Vegetable selected;
    float tooFar;
    int? dragFinger;

    public void ResetBar(GameSettings settings)
    {
        selected = null;
        instant = round.DeveloperRound && instantDeveloper;
        foreach (var item in items)
        {
            item.locked.SetActive(!round.DeveloperRound && settings.OpenLevel <= item.unlockAfter);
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
        if (selected && Time.time < tooFar) return $"Цель далеко. Дальность — {selected.range:0.#} м";
        if (selected && selected.broccoli) return "Брокколи разделяет крупную клетку";
        if (selected && selected.Waiting) return "Дождитесь следующего удара";
        if (round.field.HitsLeft > 0 && selected)
            return $"До разделения осталось попаданий — {round.field.HitsLeft}";
        if (selected) return "";
        foreach (var item in items)
            if (item.Ready) return "Выберите овощ";
        return "Овощи восстанавливаются";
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
        if (!hitTarget) return;
        if (!instant && useProjectIntervals && !item.broccoli) item.StartInterval();
        if (item.broccoli)
        {
            item.UseBroccoli();
            selected = null;
        }
        Image hit = Instantiate(stamp, stamp.transform.parent);
        hit.sprite = item.icon.sprite;
        hit.transform.position = tap.position;
        hit.gameObject.SetActive(true);
        Destroy(hit.gameObject, 1f);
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

    void OnDisable() => dragFinger = null;
}

