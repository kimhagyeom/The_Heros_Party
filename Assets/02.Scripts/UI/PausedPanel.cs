using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PausedPanel : MonoBehaviour
{
    [SerializeField] Button cointinueButton;
    [SerializeField] Button settingButton;
    [SerializeField] Button mainMenuButton;
    [SerializeField] Button quitButton;

    [SerializeField] GameObject settingPanel;

    public void OpenSettingPanel()
    {
        settingPanel.SetActive(true);
    }
    public void QuitGame()
    {
        Debug.Log("[Lobby] 종료");   
        Application.Quit();
    }
    public void ContinueGame()
    {
        SceneManager.LoadScene("LobbyScene");
    }
}
