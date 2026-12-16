using UnityEngine;
using UnityEngine.UI;

public class GameSounds : MonoBehaviour
{
    public AudioSource speaker;
    public AudioClip hit, vegetable, levelComplete, menuTap;

    void Awake()
    {
        foreach (Button button in GetComponentsInChildren<Button>(true))
            if (!button.GetComponent<Vegetable>())
                button.onClick.AddListener(Tap);

        foreach (Toggle toggle in GetComponentsInChildren<Toggle>(true))
            toggle.onValueChanged.AddListener(value => Tap());
    }

    void Tap()
    {
        Play(menuTap);
    }

    public void Play(AudioClip clip)
    {
        if (clip) speaker.PlayOneShot(clip);
    }
}
