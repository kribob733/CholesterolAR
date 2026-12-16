using UnityEngine;
using UnityEngine.UI;

public class ExerciseChoices
{
    readonly GameMenu menu;
    readonly Button template;
    readonly GameObject easyPanel, picker;
    readonly Text header, easyCount, pickTitle;
    readonly Button[] options;
    readonly Button cancel;
    readonly ExercisePanel panel;
    static readonly string[] Easy = {
        "Ходьба на месте", "Ходьба", "Отжимания от стены", "Упражнение на пресс лёжа"
    };

    public ExerciseChoices(GameMenu menu, ExercisePanel panel)
    {
        this.menu = menu;
        this.panel = panel;
        template = panel.done.GetComponent<Button>();
        var settings = menu.options;
        header = settings.exerciseHeader;
        easyPanel = Window("Облегчённые варианты");
        Label(easyPanel, "Облегчённые упражнения", 415);
        easyCount = Label(easyPanel, "", -248);
        var all = new Toggle[8];
        for (int i = 0; i < 4; i++)
        {
            all[i] = settings.exercises[i];
            ((RectTransform)all[i].transform).anchoredPosition = new Vector2(0, 264 - i * 99);
            var toggle = Object.Instantiate(all[0], easyPanel.transform);
            toggle.name = Easy[i];
            toggle.GetComponentInChildren<Text>(true).text = Easy[i];
            ((RectTransform)toggle.transform).anchoredPosition = new Vector2(0, 241 - i * 121);
            toggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt("Exercise" + (i + 4)) == 1);
            toggle.onValueChanged.AddListener(value => menu.sounds.Play(menu.sounds.menuTap));
            all[4 + i] = toggle;
        }
        settings.exercises = all;
        foreach (var toggle in all) toggle.onValueChanged.AddListener(value => Refresh());
        settings.developer.onValueChanged.AddListener(value => Refresh());
        ButtonAt(menu.settings, "Облегчённые варианты", -149, () =>
        {
            Refresh();
            easyPanel.SetActive(true);
        });
        ButtonAt(easyPanel, "Готово", -400, () => easyPanel.SetActive(false));
        Refresh();

        picker = Window("Выбор задания");
        pickTitle = Label(picker, "", 472);
        options = new Button[all.Length];
        for (int i = 0; i < options.Length; i++)
        {
            int index = i;
            options[i] = ButtonAt(picker, all[i].name, 0, () =>
            {
                picker.SetActive(false);
                panel.Pick(index);
            });
        }
        cancel = ButtonAt(picker, "Назад", -475, () => picker.SetActive(false));
        var replace = ButtonAt(menu.task, "Заменить", -279, () => Select(true));
        panel.replace = replace;
        ((RectTransform)panel.done.transform).anchoredPosition = new Vector2(0,-415);
        panel.wait.rectTransform.anchoredPosition = new Vector2(0,-415);
    }

    public void Refresh()
    {
        int count = menu.options.SelectionCount;
        header.text = $"Выбрано упражнений — {count} из 8";
        if (!menu.options.developer.isOn && count < 2)
            header.text = $"Выберите минимум два упражнения · {count}/2";
        easyCount.text = $"Всего выбрано — {count} из 8";
    }

    public void Select(bool replacing)
    {
        pickTitle.text = replacing ? "Выберите замену" : "Выберите одно задание";
        cancel.gameObject.SetActive(replacing);
        int row = 0;
        for (int i = 0; i < options.Length; i++)
        {
            bool show = menu.options.exercises[i].isOn && (!replacing || i != panel.Selected);
            options[i].gameObject.SetActive(show);
            if (!show) continue;
            options[i].GetComponentInChildren<Text>(true).text = panel.Description(i);
            ((RectTransform)options[i].transform).anchoredPosition = new Vector2(0, 353 - 100 * row++);
        }
        picker.SetActive(true);
    }

    public void Close()
    {
        easyPanel.SetActive(false);
        picker.SetActive(false);
    }

    GameObject Window(string title)
    {
        var window = new GameObject(title, typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)window.transform;
        rect.SetParent(menu.safeArea, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        window.GetComponent<Image>().color = new Color(1f, 0.96f, 0.86f, 1);
        window.SetActive(false);
        return window;
    }

    Text Label(GameObject parent, string title, float y)
    {
        var label = Object.Instantiate(header, parent.transform);
        label.rectTransform.anchoredPosition = new Vector2(0,y);
        label.text = title;
        return label;
    }

    Button ButtonAt(GameObject parent, string title, float y, UnityEngine.Events.UnityAction action)
    {
        var button = Object.Instantiate(template, parent.transform);
        button.name = title;
        var rect = (RectTransform)button.transform;
        rect.sizeDelta = new Vector2(610, 83);
        rect.anchoredPosition = new Vector2(0,y);
        var caption = button.GetComponentInChildren<Text>(true);
        caption.rectTransform.anchorMin = Vector2.zero;
        caption.rectTransform.anchorMax = Vector2.one;
        caption.rectTransform.offsetMin = new Vector2(12,4);
        caption.rectTransform.offsetMax = new Vector2(-12,-4);
        caption.resizeTextForBestFit = true;
        caption.resizeTextMinSize = 14;
        caption.resizeTextMaxSize = 32;
        caption.text = title;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() => { menu.sounds.Play(menu.sounds.menuTap); action(); });
        button.gameObject.SetActive(true);
        return button;
    }
}
