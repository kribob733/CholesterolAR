using System;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class CourseworkChecks
{
    static void Check(bool ok, string description)
    {
        if (!ok) throw new Exception(description);
        Debug.Log("Coursework OK " + description);
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Cholesterol.unity");
        var round = UnityEngine.Object.FindFirstObjectByType<CholesterolRound>(FindObjectsInactive.Include);
        var menu = round.menu;
        var settings = menu.options;
        settings.developer.SetIsOnWithoutNotify(true);
        menu.ConfigureLevels(round);
        menu.Show(menu.levels);
        var next = menu.levels.transform.Find("Далее").GetComponent<Button>();
        var prev = menu.levels.transform.Find("Назад").GetComponent<Button>();
        Check(!prev.interactable && next.interactable, "first page");
        int[] seconds = {50,50,50,50,50,48,46,44,42,40,40,40,40,40,40,40};
        int[] targets = {10,15,20,25,30,30,30,30,30,30,35,40,45,50,55,60};
        for (int i = 0; i < 16; i++)
        {
            if (i > 0 && i % 4 == 0) next.onClick.Invoke();
            int row = i % 4;
            Check(round.levelDetails[row].text == $"{targets[i]} клеток / {seconds[i]} с" &&
                menu.levelButtons[row].transform.GetChild(0).GetComponent<Text>().text == $"Уровень {i+1}", $"level {i+1}");
        }
        Check(!next.interactable && prev.interactable, "last page");
        prev.onClick.Invoke();
        Check(round.levelDetails[0].text == "30 клеток / 42 с", "back");
        menu.levelButtons[0].onClick.Invoke();
        Check(round.goal.text.Contains("Уровень 9\n") && round.goal.text.Contains("42 с") && round.counter.text == "0/30", "level selection");
        var panel = round.exercise;
        foreach (var item in settings.exercises) item.SetIsOnWithoutNotify(false);
        settings.developer.SetIsOnWithoutNotify(false);
        menu.Show(menu.levels);
        Check(menu.settings.activeSelf && settings.exerciseHeader.text.Contains("два"), "empty selection blocked");
        menu.settings.transform.Find("Облегчённые варианты").GetComponent<Button>().onClick.Invoke();
        var easy = menu.safeArea.Find("Облегчённые варианты");
        Check(easy.gameObject.activeSelf && easy.GetComponentsInChildren<Toggle>(true).Length == 4, "easy panel");
        easy.Find("Готово").GetComponent<Button>().onClick.Invoke();
        settings.exercises[4].SetIsOnWithoutNotify(true);
        round.Play(1);
        Check(menu.settings.activeSelf && !menu.game.activeSelf, "one exercise blocked");
        settings.exercises[5].SetIsOnWithoutNotify(true);
        round.Play(1);
        Check(menu.game.activeSelf && round.Timed && !round.DeveloperRound, "two easy exercises");
        round.Pause();
        settings.exercises[4].SetIsOnWithoutNotify(false);
        round.Resume();
        Check(menu.settings.activeSelf, "resume requires two");
        settings.exercises[0].SetIsOnWithoutNotify(true);
        round.Resume();
        Check(menu.game.activeSelf, "mixed exercises");
        panel.Show(16, 57, 60);
        Check(panel.task.text.Contains("10") && panel.score.text.Contains("95%"), "threshold");
        var picker = menu.safeArea.Find("Выбор задания");
        int selected = panel.Selected;
        panel.replace.onClick.Invoke();
        int other = selected == 0 ? 5 : 0;
        Check(picker.gameObject.activeSelf && !picker.GetChild(1 + selected).gameObject.activeSelf &&
            !picker.GetChild(2).gameObject.activeSelf, "only alternatives selected in settings");
        picker.GetChild(1 + other).GetComponent<Button>().onClick.Invoke();
        Check(panel.Selected == other && !picker.gameObject.activeSelf, "replace");
        panel.Show(1, 5, 10);
        Check(picker.gameObject.activeSelf && !panel.done.activeSelf, "below 60 manual");
        picker.GetChild(1).GetComponent<Button>().onClick.Invoke();
        Check(panel.task.text.EndsWith("× 15") && !picker.gameObject.activeSelf, "one exercise 15 reps");
        Check(panel.Description(4).EndsWith("15 с") && panel.Description(5).EndsWith("15 м"), "walking units");
        panel.Show(1, 6, 10);
        Check(panel.task.text.Contains("10") && !picker.gameObject.activeSelf, "60 boundary");
        panel.Show(1, 10, 10);
        Check(panel.task.text.Contains("3"), "perfect");
        foreach (var item in settings.exercises) item.SetIsOnWithoutNotify(false);
        settings.developer.SetIsOnWithoutNotify(true);
        menu.Rewards.Show();
        var timerButton = menu.safeArea.Find("Награды/Время уровня").GetComponent<Button>();
        timerButton.onClick.Invoke();
        round.Play(16);
        Check(!round.Timed && round.clock.text=="—" && menu.game.activeSelf, "untimed developer");
        timerButton.onClick.Invoke();
        round.Play(16);
        Check(round.Timed && round.clock.text=="00:40", "timed developer");
        panel.Show(16, 56, 60);
        Check(menu.result.activeSelf && panel.result.text.Contains("ещё"), "below threshold");
        panel.Show(16, 57, 60);
        Check(panel.nextLabel.text == "Уровни", "final level");
        var lettuce = round.bar.items.First(x => x.unlockAfter == 0);
        var leek = round.bar.items.First(x => x.unlockAfter == 5);
        var broccoli = round.bar.items.First(x => x.broccoli);
        foreach (var item in new[] {lettuce, leek, broccoli})
        {
            float range = item == lettuce ? 2 : 3;
            Check(item.InRange(Vector3.zero, Vector3.forward * range) &&
                !item.InRange(Vector3.zero, Vector3.forward * (range + 0.01f)), $"range {item.name}");
        }
        lettuce.StartInterval();
        leek.StartInterval();
        lettuce.Tick(0.2f, true);
        leek.Tick(0.2f, true);
        Check(!lettuce.Waiting && leek.Waiting, "intervals at 0.2 s");
        leek.Tick(0.2f, true);
        Check(!leek.Waiting, "interval at 0.4 s");
        var pair = new CellPair();
        var a = new GameObject();
        var b = new GameObject();
        pair.Configure(2);
        pair.Move(new System.Collections.Generic.List<GameObject> {a,b}, 4);
        Check(!pair.HasMerged && CellPair.Capacity(1)==1,"training");
        pair.Configure(6);
        Check(pair.ApproachTime==3,"fast pairing");
        pair.Configure(3);
        Check(pair.ApproachTime==4,"regular pairing");
        pair.Move(new System.Collections.Generic.List<GameObject> {a,b}, 4);
        pair.Hit(true);
        pair.TickRest(0.9f);
        Check(pair.IsResting(a) && pair.IsResting(b), "rest");
        pair.TickRest(0.11f);
        Check(!pair.IsResting(a), "rest complete");
        Check(lettuce.Recovery == 0 && broccoli.Recovery == 0 && leek.Recovery == 0, "developer recovery");
        broccoli.UseBroccoli();
        Check(broccoli.Ready, "developer reuse broccoli");
        Check(!round.bar.items.Any(item => item.locked.activeSelf), "developer all unlocked");
        var data = new CampaignRewards();
        Check(data.Record(false, false, false, false, 15) == 0, "incomplete and locked");
        Check(data.Record(true, true, true, true, 9.99f) == 0, "no award on merge, use, late");
        Check(data.Record(true, false, false, false, 10) == 5, "perfect with 10 seconds");
        Check(data.Record(false, true, true, false, 0) == 2, "passed without broccoli");
        Check(data.Record(true, false, true, false, 15) == 0, "no duplicates");
        Check(data.Points(3) == 0 && data.Points(4) == 1 && data.Points(9) == 2 &&
            data.Points(12) == 3 && data.Points(15) == 4, "four milestones");
        Check(!data.Upgrade(leek,4) && data.Upgrade(lettuce,4) && data.Cooldown(lettuce)==6, "first upgrade");
        Check(!data.Upgrade(lettuce,4) && data.Upgrade(lettuce,9) && data.Cooldown(lettuce)==5, "limited points");
        Check(data.Upgrade(leek,12) && data.Upgrade(broccoli,15), "minimum and choice");
        var minimum = new CampaignRewards { lettuce=3 };
        Check(minimum.Cooldown(lettuce)==4 && !minimum.Upgrade(lettuce,15),"minimum");
        Check(round.bar.useProjectIntervals && lettuce.hitInterval==0.2f && leek.hitInterval==0.3f,"short intervals enabled");
        var loaded = JsonUtility.FromJson<CampaignRewards>(JsonUtility.ToJson(data));
        Check(loaded.badges == 7 && loaded.Points(17)==0 && loaded.Cooldown(leek)==9 &&
            loaded.Cooldown(broccoli)==12, "rewards serialization");
        broccoli.Configure(loaded, false);
        broccoli.UseBroccoli();
        broccoli.Tick(11,false);
        Check(!broccoli.Ready, "normal recovery");
        broccoli.Tick(1,false);
        Check(broccoli.Ready, "upgraded recovery");
        menu.Rewards.Show(7);
        Check(menu.safeArea.Find("Награды").gameObject.activeSelf, "rewards panel");
        var timers = menu.safeArea.Find("Награды/Таймеры").GetComponent<Button>();
        timers.onClick.Invoke();
        Check(!round.bar.instantDeveloper && lettuce.Recovery==0, "developer change deferred");
        round.bar.ResetBar(settings);
        Check(lettuce.Recovery>0 && broccoli.Recovery>0, "developer standard recovery");
        timers.onClick.Invoke();
        round.bar.ResetBar(settings);
        Check(lettuce.Recovery==0 && broccoli.Recovery==0, "developer instant again");
        settings.developer.SetIsOnWithoutNotify(false);
        menu.Rewards.Show();
        Check(!timers.gameObject.activeSelf, "developer option hidden for player");
        settings.developer.SetIsOnWithoutNotify(true);
        menu.Rewards.Close();
        Check(CellPair.Capacity(10)==2 && CellPair.Capacity(11)==3 && CellPair.Capacity(13)==4 &&
            CellPair.Capacity(15)==5, "capacity progression");
        var cells = new System.Collections.Generic.List<GameObject>();
        for (int i=0; i<5; i++)
        {
            var cell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cell.transform.position = Vector3.right * i * 2;
            cells.Add(cell);
        }
        pair.Reset();
        pair.Limit = 5;
        pair.Move(cells,4);
        pair.Move(cells,4,new[] {new Plane(Vector3.up,-100)});
        Check(pair.Count==2 && pair.HitsLeft==2, "offscreen pause");
        pair.Move(cells,1);
        var candidate = cells[2];
        pair.BeforeRemoval(candidate);
        cells.Remove(candidate);
        Check(pair.Count==2 && pair.HitsLeft==2, "removal during absorption");
        cells.Add(candidate);
        pair.Hit(false);
        pair.Move(cells,4);
        Check(pair.Count==3 && pair.HitsLeft==2, "damage retained");
        pair.Move(cells,4);
        pair.Move(cells,4);
        Check(pair.Count==5 && pair.HitsLeft==3 && cells.Count(c=>c.activeSelf)==1, "five absorbed");
        var rebound = cells.Select(c=>new GameObject()).ToList();
        pair.Rebind(rebound);
        Check(pair.Count==5 && pair.HitsLeft==3 && rebound.Count(c=>c.activeSelf)==1, "rebind retains damage");
        for (int i=0; i<3; i++) pair.Hit(false);
        Check(rebound.All(c=>c.activeSelf && pair.IsResting(c)), "all restored");
        pair.Rebind(rebound);
        pair.Move(rebound,4);
        Check(pair.Count==0 && pair.HasMerged, "no repeated merge");
        for (int limit=2; limit<=5; limit++)
        {
            pair.Reset();
            pair.Limit=limit;
            for (int i=0;i<6;i++) pair.Move(rebound,4);
            Check(pair.Count==limit && pair.HitsLeft==Math.Min(4,limit), $"hit threshold {limit}");
            pair.Hit(true);
            Check(rebound.All(c=>c.activeSelf), $"broccoli restores {limit}");
        }
        Debug.Log("Coursework checks complete");
    }
}
