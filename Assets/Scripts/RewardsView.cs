using UnityEngine;
using UnityEngine.UI;

public class RewardsView
{
    readonly GameMenu menu;
    readonly Vegetable[] items;
    readonly GameObject panel;
    readonly Text badges, points, title;
    readonly Button[] upgrades;
    readonly Button template;
    readonly Button demoTimers, roundTimer;
    readonly CholesterolRound campaign;
    readonly VegetableBar bar;
    readonly GameSettings settings;
    int newBadges;

    public RewardsView(GameMenu owner, CholesterolRound round)
    {
        menu = owner;
        settings = owner.options;
        campaign = round;
        bar = round.bar;
        items = bar.items;
        template = round.exercise.done.GetComponent<Button>();
        var label = menu.rewardsSlot;
        label.gameObject.SetActive(false);
        var open = AddButton(label.transform.parent, "Достижения и улучшения", label.rectTransform.anchoredPosition.y, 62, () => Show());
        open.transform.SetAsLastSibling();

        panel = new GameObject("Награды", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)panel.transform;
        rect.SetParent(menu.safeArea, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(1f, 0.96f, 0.86f, 1);
        title = Label(465, 90, 43);
        badges = Label(240, 330, 29);
        points = Label(18, 88, 30);
        demoTimers = AddButton(rect, "Таймеры", 18, 82, () =>
        {
            if (!settings.developer.isOn) return;
            bar.instantDeveloper = !bar.instantDeveloper;
            Refresh();
        });
        roundTimer = AddButton(rect, "Время уровня", 240, 92, () =>
        {
            if (!settings.developer.isOn) return;
            campaign.developerTimer = !campaign.developerTimer;
            Refresh();
        });
        upgrades = new Button[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            upgrades[i] = AddButton(rect, item.name, -89 - i * 107, 92, () =>
            {
                if (settings.developer.isOn || !settings.rewards.Upgrade(item, settings.OpenLevel)) return;
                settings.SaveRewards();
                Refresh();
            });
        }
        AddButton(rect, "Готово", -457, 96, Close);
        Close();
    }

    Button AddButton(Transform parent, string name, float y, float height, UnityEngine.Events.UnityAction click)
    {
        var button = Object.Instantiate(template, parent);
        button.name = name;
        var rect = (RectTransform)button.transform;
        rect.anchoredPosition = new Vector2(0, y);
        rect.sizeDelta = new Vector2(610, height);
        var text = button.GetComponentInChildren<Text>(true);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(14, 4);
        text.rectTransform.offsetMax = new Vector2(-14, -4);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = 31;
        text.text = name;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() => { menu.sounds.Play(menu.sounds.menuTap); click(); });
        button.gameObject.SetActive(true);
        return button;
    }

    Text Label(float y, float height, int font)
    {
        var label = Object.Instantiate(menu.rewardsSlot, panel.transform);
        label.rectTransform.anchoredPosition = new Vector2(0, y);
        label.rectTransform.sizeDelta = new Vector2(650, height);
        label.fontSize = label.resizeTextMaxSize = font;
        label.gameObject.SetActive(true);
        return label;
    }

    public void Show(int earned = 0, string message = "")
    {
        newBadges = earned;
        title.text = message == "" ? "Достижения и улучшения" : message;
        panel.transform.SetAsLastSibling();
        panel.SetActive(true);
        Refresh();
    }

    public void Close() => panel.SetActive(false);

    string Status(int badge) => (newBadges & badge) != 0 ? "Новое" :
        (settings.rewards.badges & badge) != 0 ? "Получено" : "Закрыто";

    void Refresh()
    {
        var data = settings.rewards;
        int level = settings.OpenLevel;
        int available = data.Points(level);
        badges.text = $"Без объединений · {Status(1)}\nВсе цели до первого слияния\n\n" +
            $"Без брокколи · {Status(2)}\nПройти без применения открытой брокколи\n\n" +
            $"С запасом времени · {Status(4)}\nВсе цели и минимум 10 с в запасе";
        roundTimer.gameObject.SetActive(settings.developer.isOn);
        badges.gameObject.SetActive(!settings.developer.isOn);
        title.text = settings.developer.isOn ? "Режим разработчика" : title.text;
        roundTimer.GetComponentInChildren<Text>(true).text = campaign.developerTimer ?
            "Следующий раунд · с таймером" : "Следующий раунд · без таймера";
        points.gameObject.SetActive(!settings.developer.isOn);
        demoTimers.gameObject.SetActive(settings.developer.isOn);
        demoTimers.GetComponentInChildren<Text>(true).text = bar.instantDeveloper ?
            "Следующий раунд · без перезарядки" : "Следующий раунд · с перезарядкой";
        points.text = $"Очки улучшения — {available}\nЗа уровни 3, 8, 11 и 14";
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            float time = data.Cooldown(item);
            bool locked = !settings.developer.isOn && level <= item.unlockAfter;
            bool canSpend = !settings.developer.isOn && !locked && available > 0 && time > 4;
            upgrades[i].interactable = canSpend;
            string description = settings.developer.isOn ? (bar.instantDeveloper ? "0 с" : $"{time} с") :
                locked ? $"после уровня {item.unlockAfter}" :
                canSpend ? $"{time} с → {CampaignRewards.Next(item, time)} с за 1 очко" :
                time == 4 ? "4 с · максимум" : $"{time} с";
            upgrades[i].GetComponentInChildren<Text>().text = $"{item.name} · {description}";
        }
    }
}
