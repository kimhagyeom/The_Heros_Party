using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System;

public class LobbyUI : MonoBehaviour
{
    [SerializeField] private Button continueButton;
    [SerializeField] private CanvasGroup continueCanvasGroup;
    [SerializeField] private TMP_Text continueProgressText;
    [SerializeField] private GameObject settingPanel;

    [SerializeField] private string stageScene = "GameScene_Dev";
    [SerializeField] private string baseCampScene = "BaseCamp";
    [SerializeField] private Button newStartButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button QuitButton;

    [SerializeField] private AudioClip buttonSFX;
    void Start()
    {
        RunSaveData data = RunSaveManager.Load();
        bool hasSave = data != null;
        
        continueButton.interactable = hasSave;
        continueCanvasGroup.alpha = hasSave ? 1f : 0.4f;

        if (hasSave)
            continueProgressText.text = $"방 {Mathf.Max(1, data.dungeon.roomIndex)} · HP {data.player.hp:0}";
        else
            continueProgressText.text = "저장된 진행 없음";
    }
    void Awake()
    {
        newStartButton.onClick.AddListener(OnClickStart);
    }
    public void OnClickStart()
    {
        SoundManager.Instance.PlaySFX(buttonSFX);
    }

    
    public void ContinueGame()
    {
        SceneManager.LoadScene(stageScene);
    }

    public void NewStartGame()
    {
        RunSaveManager.Delete();
        SceneManager.LoadScene(baseCampScene);
    }

    public void SettingsGame()
    {
        settingPanel.SetActive(true);
    }

    public void QuitGame()
    {
        Debug.Log("[Lobby] 종료");   
        Application.Quit();
    }
}
