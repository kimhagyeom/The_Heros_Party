using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ClearPanel : MonoBehaviour
{
    [SerializeField] GameObject visualPanel;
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
        yield return new WaitForSecondsRealtime(1f);   // 죽는 모습 1초
        visualPanel.SetActive(true);
        Time.timeScale = 0f;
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
