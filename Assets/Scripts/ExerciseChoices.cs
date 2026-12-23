using UnityEngine;
using UnityEngine.UI;

public class ExerciseChoices : MonoBehaviour
{
    public GameSettings settings;
    public ExercisePanel panel;
    public GameObject easyPanel, picker, cancel;
    public Text easyCount, pickTitle;
    [Header("Варианты в порядке переключателей GameSettings")]
    public Button[] options;
    public Text[] captions;
    [Header("Подписи и счётчики")]
    public string chooseTitle, replaceTitle;
    [Tooltip("{0} - сколько выбрано, {1} - сколько доступно")]
    public string selectedText, minimumText, totalText;

    public void Refresh()
    {
        int count = settings.SelectionCount;
        int total = settings.exercises.Length;
        bool missing = !settings.developer.isOn && count < GameSettings.MinimumExercises;
        settings.exerciseHeader.text = string.Format(missing ? minimumText : selectedText, count, total);
        easyCount.text = string.Format(totalText, count, total);
    }

    public void Select(bool replacing)
    {
        pickTitle.text = replacing ? replaceTitle : chooseTitle;
        cancel.SetActive(replacing);
        for (int i = 0; i < options.Length; i++)
        {
            bool show = settings.exercises[i].isOn && (!replacing || i != panel.Selected);
            options[i].gameObject.SetActive(show);
            if (show) captions[i].text = panel.Description(i);
        }
        picker.SetActive(true);
    }

    public void Close()
    {
        easyPanel.SetActive(false);
        picker.SetActive(false);
    }
}
