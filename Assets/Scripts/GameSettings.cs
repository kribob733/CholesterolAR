using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class GameSettings : MonoBehaviour
{
    public Toggle developer;
    public Toggle[] exercises;
    public Text[] exerciseNames;
    public Text exerciseHeader;
    public const int MinimumExercises = 2;
    public int SelectionCount => exercises.Count(toggle => toggle.isOn);

    public CampaignRewards rewards = new();
    public int OpenLevel => PlayerPrefs.GetInt("OpenLevel", 1);

    void Awake()
    {
        if (PlayerPrefs.HasKey("CampaignRewards"))
            JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString("CampaignRewards"), rewards);
        developer.SetIsOnWithoutNotify(PlayerPrefs.GetInt("Developer") == 1);
        for (int i = 0; i < exercises.Length; i++)
            exercises[i].SetIsOnWithoutNotify(PlayerPrefs.GetInt("Exercise" + i) == 1);
    }

    bool changed;
    public void MarkChanged() => changed = true;

    void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    void OnApplicationQuit() => Save();

    public void Save()
    {
        if (!changed) return;
        for (int i = 0; i < exercises.Length; i++)
            PlayerPrefs.SetInt("Exercise" + i, exercises[i].isOn ? 1 : 0);
        PlayerPrefs.SetInt("Developer", developer.isOn ? 1 : 0);
        PlayerPrefs.Save();
        changed = false;
    }

    public void SaveRewards()
    {
        PlayerPrefs.SetString("CampaignRewards", JsonUtility.ToJson(rewards));
        PlayerPrefs.Save();
    }
}
