using System.Collections;
using TMPro;
using UnityEngine;

public class PromptUI : MonoBehaviour
{
    public TMP_Text promptText;
    [SerializeField] private RectTransform marker; //멀리 있을 때 뜨는 마름모
    [SerializeField] private RectTransform key;    //F 키
    [SerializeField] private RectTransform band;   //문구 뒤의 띠

    [Header("움직임")]
    [SerializeField] private float popTime = 0.2f;   //나타나는 시간
    [SerializeField] private float popSize = 1.2f;   //나타날 때 커지는 크기
    [SerializeField] private float bobHeight = 6f;   //마커가 위아래로 움직이는 폭
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private float pressSize = 0.88f; //F 키가 눌렸을 때 크기
    [SerializeField] private float pressSpeed = 4f;

    private float markerHeight;

    private void Awake()
    {
        markerHeight = marker.anchoredPosition.y;
    }

    private void LateUpdate()
    {
        transform.rotation = Camera.main.transform.rotation;
    }

    public void ShowMarker()
    {
        Show(marker, "");
        StartCoroutine(BobRoutine());
    }

    //F 키와 문구 표시
    public void ShowKey(string text)
    {
        Show(key, text);
        key.anchoredPosition = Vector2.left * band.sizeDelta.x / 2f;
        StartCoroutine(PressRoutine());
    }

    //문구만 표시
    public void ShowLabel(string text)
    {
        Show(band, text);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void Show(RectTransform target, string text)
    {
        gameObject.SetActive(true);
        StopAllCoroutines();

        marker.gameObject.SetActive(target == marker);
        key.gameObject.SetActive(target == key);
        band.gameObject.SetActive(text != "");
        promptText.text = text;

        StartCoroutine(PopRoutine(target));
        if (target == key) StartCoroutine(PopRoutine(band));
    }

    //살짝 커졌다가 제자리로
    private IEnumerator PopRoutine(RectTransform target)
    {
        for (float time = 0f; time < popTime; time += Time.deltaTime)
        {
            float t = time / popTime;
            float size = t < 0.6f ? popSize * t / 0.6f : Mathf.Lerp(popSize, 1f, (t - 0.6f) / 0.4f);
            target.localScale = Vector3.one * size;
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    private IEnumerator BobRoutine()
    {
        for (float time = 0f; ; time += Time.deltaTime)
        {
            marker.anchoredPosition = Vector2.up * (markerHeight + Mathf.Sin(time * bobSpeed) * bobHeight);
            yield return null;
        }
    }

    private IEnumerator PressRoutine()
    {
        yield return new WaitForSeconds(popTime);
        for (float time = 0f; ; time += Time.deltaTime)
        {
            float t = (1f - Mathf.Cos(time * pressSpeed)) / 2f;
            key.localScale = Vector3.one * Mathf.Lerp(1f, pressSize, t);
            yield return null;
        }
    }
}
