using UnityEngine;
using UnityEngine.UI;

public class GameMenu : MonoBehaviour
{
    public GameObject background, home, levels, settings, game, task, result;
    public GameSettings options;
    public GameSounds sounds;
    public RectTransform safeArea;
    public ExerciseChoices Choices;
    public RewardsView Rewards;
    [Header("Страницы уровней")]
    public GameObject[] pages;
    public Button previous, next;

    [System.Serializable]
    public struct Level
    {
        public Button button;
        public GameObject locked;
    }

    public Level[] slots;
    public string selectionWarning;
    const int PageSize = 4;
    int page;

    public void ChangePage(int step)
    {
        page = Mathf.Clamp(page + step, 0, pages.Length - 1);
        RefreshPage();
    }

    public void SelectPage(int level) => page = (level - 1) / PageSize;

    void RefreshPage()
    {
        previous.interactable = page > 0;
        next.interactable = page < pages.Length - 1;
        for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == page);
    }

    void RefreshLevels()
    {
        RefreshPage();
        int open = options.developer.isOn ? slots.Length : options.OpenLevel;
        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            slot.button.interactable = i < open;
            slot.locked.SetActive(!slot.button.interactable);
        }
    }

    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Rect safe = Screen.safeArea;
        Vector2 size = new Vector2(Screen.width, Screen.height);
        safeArea.anchorMin = safe.min / size;
        safeArea.anchorMax = safe.max / size;
        SelectPage(Mathf.Clamp(options.OpenLevel, 1, CholesterolRound.LevelCount));
        Show(home);
    }

    public bool RequireSelection(bool developer)
    {
        if (developer || options.SelectionCount >= GameSettings.MinimumExercises) return true;
        Show(settings);
        options.exerciseHeader.text = selectionWarning;
        return false;
    }

    public void Show(GameObject page)
    {
        if (page == levels && !RequireSelection(options.developer.isOn)) return;
        if (settings.activeSelf && page != settings) options.Save();
        Choices.Close();
        if (page == settings) Choices.Refresh();
        Rewards.Close();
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

