using UnityEngine;
using UnityEngine.UI;

public class GameSettings : MonoBehaviour
{
    public Toggle developer;
    public Toggle[] exercises;
    public Text exerciseHeader;
    public int SelectionCount => System.Array.FindAll(exercises, toggle => toggle.isOn).Length;


    public CampaignRewards rewards = new();
    public int OpenLevel => PlayerPrefs.GetInt("OpenLevel", 1);

    void Awake()
    {
        if (PlayerPrefs.HasKey("CampaignRewards"))
            JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString("CampaignRewards"), rewards);
        developer.SetIsOnWithoutNotify(PlayerPrefs.GetInt("Developer") == 1);
        bool oldDefault = !PlayerPrefs.HasKey("ExerciseChoiceSaved");
        for (int i = 0; i < exercises.Length; i++)
            if (PlayerPrefs.GetInt("Exercise" + i) == 0) oldDefault = false;

        for (int i = 0; i < exercises.Length; i++)
            exercises[i].SetIsOnWithoutNotify(!oldDefault && PlayerPrefs.GetInt("Exercise" + i) == 1);
    }

    public void Save()
    {
        PlayerPrefs.SetInt("ExerciseChoiceSaved", 1);
        for (int i = 0; i < exercises.Length; i++)
            PlayerPrefs.SetInt("Exercise" + i, exercises[i].isOn ? 1 : 0);
        PlayerPrefs.SetInt("Developer", developer.isOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SaveRewards()
    {
        PlayerPrefs.SetString("CampaignRewards", JsonUtility.ToJson(rewards));
        PlayerPrefs.Save();
    }
}
