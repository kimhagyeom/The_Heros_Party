using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// 베이스캠프 무기고 / 범위 안에서 F 누르면 장비 패널 열고 닫기
public class Armory : MonoBehaviour
{
    [SerializeField] private GameObject equipPanel;
    [SerializeField] private RoomExit roomExit;

    [Header("안내 표시")]
    [SerializeField] private PromptUI prompt;
    [SerializeField] private string promptText = "무기 정비";
    [SerializeField] private PromptUI exitPrompt;
    [SerializeField] private string exitText = "출발";
    [SerializeField] private float exitPromptDelay = 1.5f;//바위가 내려갈 때까지 기다리는 시간

    private bool isPlayerNear = false;
    private bool isPanelOpen = false;
    private bool isExitOpen = false;

    private void Start()
    {
        prompt.ShowMarker();
        exitPrompt.Hide();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        isPlayerNear = true;
        UpdatePrompt();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        isPlayerNear = false;
        UpdatePrompt();
    }

    void Update()
    {
        if (isPlayerNear && Keyboard.current.fKey.wasPressedThisFrame)
            equipPanel.SetActive(!equipPanel.activeSelf);

        if (isPanelOpen == equipPanel.activeSelf) return;
        isPanelOpen = equipPanel.activeSelf;
        UpdatePrompt();

        if (!isPanelOpen && !isExitOpen) StartCoroutine(OpenExitRoutine());
    }

    private void UpdatePrompt()
    {
        if (isPanelOpen) prompt.Hide();
        else if (isPlayerNear) prompt.ShowKey(promptText);
        else if (!isExitOpen) prompt.ShowMarker();
        else prompt.Hide();
    }

    private IEnumerator OpenExitRoutine()
    {
        isExitOpen = true;
        roomExit.DisableFog();
        yield return new WaitForSeconds(exitPromptDelay);
        exitPrompt.ShowLabel(exitText);
    }
}
