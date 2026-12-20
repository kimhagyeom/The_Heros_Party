using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PausedPanel : MonoBehaviour
{
    public static bool IsPaused { get; private set; }
    [SerializeField] Button pauseButton;
    [SerializeField] GameObject visualPanel;
    [SerializeField] Button cointinueButton;
    [SerializeField] Button settingButton;
    [SerializeField] Button mainMenuButton;
    [SerializeField] Button quitButton;

    [SerializeField] GameObject settingPanel;
    void Awake()
    {
        IsPaused = false;         
    }
    public void PauseGame()
    {
        Time.timeScale = 0f;
        IsPaused = true;
        visualPanel.SetActive(true);
    }
    public void ContinuePlayGame()
    {
        StartCoroutine(ResumeRoutine());
    }

    IEnumerator ResumeRoutine()
    {
        visualPanel.SetActive(false);
        Time.timeScale = 1f;
        yield return new WaitForSecondsRealtime(0.1f);   // 클릭이 끝날 때까지 잠깐 기다리기
        IsPaused = false;
    }

    public void OpenSettingPanel()
    {
        settingPanel.SetActive(true);
    }
    public void QuitGame()
    {
        Debug.Log("[Lobby] 종료");   
        Application.Quit();
    }
    public void MainMenu()
    {
        Time.timeScale = 1f;      // 시간은 되돌리기 (로비가 멈추면 안 되니까)
        // IsPaused는 true로 둔다 → 씬이 바뀌기 직전에도 플레이어 입력이 막혀 있음
        SceneManager.LoadScene("LobbyScene");
    }
}
