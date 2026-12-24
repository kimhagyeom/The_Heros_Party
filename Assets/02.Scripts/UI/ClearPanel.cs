using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ClearPanel : MonoBehaviour
{
    [SerializeField] GameObject visualPanel;
    [SerializeField] CanvasGroup visualGroup;
    [SerializeField] CanvasGroup buttonGroup;
    [SerializeField] float showDelay = 2.5f; // 보스 죽는 모습 보여주는 시간
    [SerializeField] float fadeTime = 1.5f;
    [SerializeField] float buttonFadeTime = 0.5f;

    void Start()
    {
        GameManager.Instance.OnStageClear += ShowPanel;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStageClear -= ShowPanel;
        }
    }
    public void ShowPanel()
    {
        PausedPanel.Lock();     // 죽는 순간 바로 입력 막기
        Time.timeScale = 0f;
        StartCoroutine(ShowRoutine());
    }
    IEnumerator ShowRoutine()
    {
        yield return new WaitForSecondsRealtime(showDelay);
        visualGroup.alpha = 0f;
        buttonGroup.alpha = 0f;
        buttonGroup.blocksRaycasts = false; 
        visualPanel.SetActive(true);

        yield return Fade(visualGroup, fadeTime);
        yield return Fade(buttonGroup, buttonFadeTime);
        buttonGroup.blocksRaycasts = true;
    }
    IEnumerator Fade(CanvasGroup group, float time)
    {
        float elapsed = 0f;
        while (elapsed < time)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = elapsed / time;
            yield return null;
        }
        group.alpha = 1f;
    }
    public void MainMenu()
    {
        Time.timeScale = 1f;      
        SceneManager.LoadScene("LobbyScene");
    }
    public void QuitGame()
    {
        Debug.Log("[Clear] 종료");   
        Application.Quit();
    }
}
