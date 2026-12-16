using UnityEngine;

public class SceneBGM : MonoBehaviour
{
    [SerializeField] private AudioClip bgm;

    void Start()
    {
        if (SoundManager.Instance != null)
        SoundManager.Instance.PlayBGM(bgm);
    }
}
