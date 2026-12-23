using UnityEngine;
using UnityEngine.UI;

public class RewardsView : MonoBehaviour
{
    public GameSettings settings;
    public CholesterolRound campaign;
    public Text badges, points, title;
    [Header("Кнопки улучшений в порядке овощей на панели")]
    public Button[] upgrades;
    public Text[] captions;
    [Header("Режим разработчика")]
    public GameObject demoTimers, roundTimer;
    public Text recoveryLabel, timerLabel;
    [Header("Подписи и сообщения")]
    public string defaultTitle, developerTitle;
    [Tooltip("{0} - номер уровня для разблокировки")] public string lockedText;
    [Tooltip("{0} - прежнее время, {1} - новое время")] public string purchaseText;
    public string maximumText, secondsText;
    public string newStatus, earnedStatus, lockedStatus;
    public string timed, untimed, instant, standard;
    [TextArea(4, 9), Tooltip("{0}, {1}, {2} - статусы трёх достижений")] public string badgeDescriptions;
    [TextArea] public string pointsDescription;
    int newBadges;

    public void Open() => Show();

    public void Show(int earned = 0, string message = "")
    {
        newBadges = earned;
        title.text = settings.developer.isOn ? developerTitle : message == "" ? defaultTitle : message;
        gameObject.SetActive(true);
        Refresh();
    }

    public void Close() => gameObject.SetActive(false);

    public void ChangeRecovery()
    {
        if (!settings.developer.isOn) return;
        campaign.bar.instantDeveloper = !campaign.bar.instantDeveloper;
        Refresh();
    }

    public void ChangeTimer()
    {
        if (!settings.developer.isOn) return;
        campaign.developerTimer = !campaign.developerTimer;
        Refresh();
    }

    public void Buy(Vegetable item)
    {
        if (settings.developer.isOn || !settings.rewards.Upgrade(item, settings.OpenLevel)) return;
        settings.SaveRewards();
        Refresh();
    }

    string Status(int badge) => (newBadges & badge) != 0 ? newStatus :
        (settings.rewards.badges & badge) != 0 ? earnedStatus : lockedStatus;

    void Refresh()
    {
        var data = settings.rewards;
        int level = settings.OpenLevel;
        int available = data.Points(level);
        bool developer = settings.developer.isOn;
        badges.text = string.Format(badgeDescriptions, Status(1), Status(2), Status(4));
        points.text = string.Format(pointsDescription, available);
        badges.gameObject.SetActive(!developer);
        points.gameObject.SetActive(!developer);
        roundTimer.SetActive(developer);
        demoTimers.SetActive(developer);
        timerLabel.text = campaign.developerTimer ? timed : untimed;
        var bar = campaign.bar;
        recoveryLabel.text = bar.instantDeveloper ? instant : standard;
        var items = bar.items;
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            float time = data.Cooldown(item);
            bool locked = !developer && level <= item.unlockAfter;
            bool canSpend = !developer && !locked && available > 0 && time > 4;
            upgrades[i].interactable = canSpend;
            string description = string.Format(secondsText, developer && bar.instantDeveloper ? 0 : time);
            if (locked) description = string.Format(lockedText, item.unlockAfter);
            else if (canSpend) description = string.Format(purchaseText, time, CampaignRewards.Next(item, time));
            else if (!developer && time == 4) description = maximumText;
            captions[i].text = $"{item.name} - {description}";
        }
    }
}
