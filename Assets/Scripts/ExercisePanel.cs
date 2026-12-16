using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ExercisePanel : MonoBehaviour
{
    public GameMenu menu;
    public CholesterolRound round;
    public Text title, task, score, wait, nextLabel, result;
    public GameObject done;
    public int delay = 3;
    [Range(1, 100)] public int passPercent = 95;
    [Min(1)] public int perfectReps = 3, normalReps = 10, extraReps = 15;
    int level;
    bool passed;

    public Button replace { get; set; }
    public int Selected { get; private set; }
    int repetitions;

    public string Description(int index)
    {
        string name = menu.options.exercises[index].name;
        if (index == 4) return $"{name} — {repetitions} с";
        if (index == 5) return $"{name} — {repetitions} м";
        return $"{name} × {repetitions}";
    }

    public void Pick(int index)
    {
        if (!menu.options.exercises[index].isOn) return;
        StopAllCoroutines();
        Selected = index;
        task.text = $"Ваше задание —\n{Description(index)}";
        replace.interactable = menu.options.SelectionCount > 1;
        StartCoroutine(Countdown());
    }

    public void Show(int number, int hits, int goal)
    {
        StopAllCoroutines();
        level = number;
        int percent = hits * 100 / goal;
        passed = percent >= passPercent;
        title.text = passed ? "Цель выполнена!" : "Время вышло";
        score.text = $"Уровень {level}   •   {hits} из {goal}   •   {percent}%";
        repetitions = percent == 100 ? perfectReps : percent >= 60 ? normalReps : extraReps;
        var choices = new List<int>();
        for (int i = 0; i < menu.options.exercises.Length; i++)
            if (menu.options.exercises[i].isOn) choices.Add(i);
        if (choices.Count == 0)
        {
            if (round.DeveloperRound) ShowResult();
            else menu.RequireSelection(false);
            return;
        }
        menu.Show(menu.task);
        done.SetActive(false);
        if (percent < 60) menu.Choices.Select(false);
        else Pick(choices[Random.Range(0, choices.Count)]);
    }

    IEnumerator Countdown()
    {
        done.SetActive(false);
        for (int i = delay; i > 0; i--)
        {
            wait.text = $"Подтверждение через {i} с";
            yield return new WaitForSeconds(1);
        }
        wait.text = "";
        done.SetActive(true);
    }

    public void Confirm()
    {
        if (!done.activeInHierarchy) return;
        ShowResult();
    }

    void ShowResult()
    {
        bool award = passed && !round.DeveloperRound;
        result.text = (passed ? $"Уровень {level} пройден!" : "Попробуйте ещё раз") + "\n" + score.text;
        if (BackToLevels()) nextLabel.text = "Уровни";
        else if (passed) nextLabel.text = "Продолжить";
        else nextLabel.text = "Повторить";
        menu.Show(menu.result);
        if (passed) menu.sounds.Play(menu.sounds.levelComplete);
        if (!award) return;
        var settings = menu.options;
        bool firstPass = level == settings.OpenLevel;
        int before = settings.rewards.Points(settings.OpenLevel);
        int earned = round.RecordBadges(settings.rewards);
        if (firstPass) PlayerPrefs.SetInt("OpenLevel", level + 1);
        settings.SaveRewards();
        string message = "";
        if (firstPass && level == 5) message = "Открыт лук-порей";
        if (firstPass && level == 10) message = "Открыта брокколи";
        if (settings.rewards.Points(settings.OpenLevel) > before) message = "Получено очко улучшения";
        if (earned != 0 || message != "") menu.Rewards.Show(earned, message);
    }

    bool BackToLevels()
    {
        if (round.DeveloperRound != menu.options.developer.isOn) return true;
        return passed && level == CholesterolRound.LevelCount;
    }

    public void Continue()
    {
        if (BackToLevels()) menu.Show(menu.levels);
        else if (passed) round.Play(level + 1);
        else round.Play(level);
    }
}
