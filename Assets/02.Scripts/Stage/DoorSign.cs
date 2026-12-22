using System.Collections;
using UnityEngine;

public enum DoorSignType
{
    Battle,
    Heal,
    Upgrade,
    Boss
}

public class DoorSign : MonoBehaviour
{
    [SerializeField] private SpriteRenderer rune;
    [SerializeField] private SpriteRenderer icon;

    [Header("Battle, Heal, Upgrade, Boss 순서")]
    [SerializeField] private Sprite[] icons;
    [SerializeField] private Color[] colors;

    [Header("크기와 움직임")]
    [SerializeField] private float runeSize = 1.2f;
    [SerializeField] private float bossRuneSize = 1.5f;
    [SerializeField] private float appearTime = 0.3f;
    [SerializeField] private float iconHeight = 3.5f;
    [SerializeField] private float bobHeight = 0.25f; //위아래로 움직이는 폭
    [SerializeField] private float bobSpeed = 2f;

    // delay 바위가 다 내려갈 때까지 기다리는 시간
    public void Show(DoorSignType type, float delay)
    {
        icon.sprite = icons[(int)type];
        icon.color = colors[(int)type];
        rune.color = colors[(int)type];

        gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(ShowRoutine(type == DoorSignType.Boss ? bossRuneSize : runeSize, delay));
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private IEnumerator ShowRoutine(float size, float delay)
    {
        rune.transform.localScale = Vector3.zero;
        icon.enabled = false;
        yield return new WaitForSeconds(delay);

        for (float time = 0f; time < appearTime; time += Time.deltaTime)
        {
            rune.transform.localScale = Vector3.one * (size * time / appearTime);
            yield return null;
        }
        rune.transform.localScale = Vector3.one * size;
        icon.enabled = true;
        for (float time = 0f; time < appearTime; time += Time.deltaTime)
        {
            SetIconHeight(iconHeight * time / appearTime);
            yield return null;
        }
        for (float time = 0f; ; time += Time.deltaTime)
        {
            SetIconHeight(iconHeight + Mathf.Sin(time * bobSpeed) * bobHeight);
            yield return null;
        }
    }

    private void SetIconHeight(float height)
    {
        icon.transform.localPosition = Vector3.up * height;
    }
}
