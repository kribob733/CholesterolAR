using UnityEngine;

public class GameSounds : MonoBehaviour
{
    public AudioSource speaker;
    public AudioClip hit, vegetable, levelComplete, menuTap;

    public void Tap() => Play(menuTap);
    public void Play(AudioClip clip) => speaker.PlayOneShot(clip);
}
