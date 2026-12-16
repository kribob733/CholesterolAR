using UnityEngine;
using UnityEngine.UI;

public class GameMenu : MonoBehaviour
{
    public GameObject background, home, levels, settings, game, task, result;
    public GameSettings options;
    public GameSounds sounds;
    public Button[] levelButtons;
    public RectTransform safeArea;
    public Text rewardsSlot;
    public ExerciseChoices Choices { get; private set; }
    public RewardsView Rewards { get; private set; }

    const int PageSize = 4;
    int page;
    CholesterolRound campaign;
    Button previous, next;

    public void ConfigureLevels(CholesterolRound round)
    {
        campaign = round;
        Rewards = new RewardsView(this, round);
        Choices = new ExerciseChoices(this, round.exercise);
        SelectPage(Mathf.Clamp(options.OpenLevel, 1, CholesterolRound.LevelCount));
        for (int i = 0; i < PageSize; i++)
        {
            int row = i;
            levelButtons[i].onClick = new Button.ButtonClickedEvent();
            levelButtons[i].onClick.AddListener(() =>
            {
                sounds.Play(sounds.menuTap);
                campaign.Play(page * PageSize + row + 1);
            });
        }
        var template = levelButtons[PageSize];
        template.gameObject.SetActive(false);
        previous = PageButton(template, -1, "Назад");
        next = PageButton(template, 1, "Далее");
        RefreshLevels();
    }

    Button PageButton(Button template, int step, string label)
    {
        var button = Instantiate(template, template.transform.parent);
        button.name = label;
        var rect = (RectTransform)button.transform;
        rect.sizeDelta = new Vector2(292, 100);
        rect.anchoredPosition = new Vector2(step * 159, -307);
        rect.Find("Lock").gameObject.SetActive(false);
        var caption = rect.GetChild(0).GetComponent<Text>();
        caption.text = label;
        caption.rectTransform.anchoredPosition = Vector2.zero;
        rect.GetChild(1).gameObject.SetActive(false);
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() =>
        {
            sounds.Play(sounds.menuTap);
            page = Mathf.Clamp(page + step, 0, (CholesterolRound.LevelCount - 1) / PageSize);
            RefreshLevels();
        });
        button.gameObject.SetActive(true);
        return button;
    }

    public void SelectPage(int level) => page = (level - 1) / PageSize;

    void RefreshLevels()
    {
        if (!campaign) return;
        previous.interactable = page > 0;
        next.interactable = (page + 1) * PageSize < CholesterolRound.LevelCount;
        for (int i = 0; i < PageSize; i++)
        {
            int number = page * PageSize + i + 1;
            var button = levelButtons[i];
            button.transform.GetChild(0).GetComponent<Text>().text = $"Уровень {number}";
            int count = CholesterolRound.Waves(number) * campaign.field.count;
            campaign.levelDetails[i].text = $"{count} клеток / {CholesterolRound.Seconds(number)} с";
            button.interactable = options.developer.isOn || number <= options.OpenLevel;
            button.transform.Find("Lock").gameObject.SetActive(!button.interactable);
        }
    }

    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Rect safe = Screen.safeArea;
        Vector2 size = new Vector2(Screen.width, Screen.height);
        safeArea.anchorMin = safe.min / size;
        safeArea.anchorMax = safe.max / size;
        Show(home);
    }

    public bool RequireSelection(bool developer)
    {
        if (developer || options.SelectionCount >= 2) return true;
        Show(settings);
        options.exerciseHeader.text = "Для игры выберите минимум два упражнения";
        return false;
    }

    public void Show(GameObject page)
    {
        if (page == levels && !RequireSelection(options.developer.isOn)) return;
        Choices?.Close();
        if (page == settings) Choices?.Refresh();
        Rewards?.Close();
        background.SetActive(page != game);
        home.SetActive(page == home);
        levels.SetActive(page == levels);
        settings.SetActive(page == settings);
        game.SetActive(page == game);
        task.SetActive(page == task);
        result.SetActive(page == result);

        if (page == levels) RefreshLevels();
    }

    public void Exit() => Application.Quit();
}

