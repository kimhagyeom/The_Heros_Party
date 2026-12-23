using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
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
    public static void Lock() => IsPaused = true;
    void Awake()
    {
        IsPaused = false;         
    }
    void Update()
    {
        if (!Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (settingPanel.activeSelf)          // 1순위: 설정이 열려 있으면 설정만 닫기
            settingPanel.SetActive(false);
        else if (visualPanel.activeSelf)      // 2순위: 일시정지 중이면 풀기
            ContinuePlayGame();
        else if (!IsPaused)                   // 3순위: 아무것도 안 열려 있을 때만 일시정지
            PauseGame();
    }

    public void PauseGame()
    {
        if (IsPaused) return;                 // 사망·클리어 화면, 재개 지연 중에는 무시
        Time.timeScale = 0f;
        visualPanel.SetActive(true);
        IsPaused = true;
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
