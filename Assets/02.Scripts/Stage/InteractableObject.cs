using UnityEngine;
using UnityEngine.InputSystem;

public abstract class InteractableObject : MonoBehaviour
{
    [SerializeField] private PromptUI promptUI;
    [SerializeField] private string promptText; //F 옆에 뜨는 문구
    [SerializeField] private bool useMarker;    //멀리 있을 때 마커 표시
    [SerializeField] private bool isOneTime;
    protected Health playerHealth;
    private bool isPlayerInRange = false;
    private bool isUsed = false;

    void Start()
    {
        UpdatePrompt();
    }

    private void Update()
    {
        if (PausedPanel.IsPaused) return;
        if (!isPlayerInRange) return;
        if (isOneTime && isUsed) return;

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            Interact();
            isUsed = true;
            if (promptUI != null) promptUI.Hide(); // 누르면 일단 무조건 사라짐
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerHealth = other.GetComponentInParent<Health>();
        isPlayerInRange = true;
        UpdatePrompt();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerHealth = null;
        isPlayerInRange = false;
        UpdatePrompt();
    }

    // 가까우면 F와 문구, 멀면 마커 (일회용으로 이미 쓴 건 숨김)
    private void UpdatePrompt()
    {
        if (promptUI == null) return;

        if (isOneTime && isUsed) promptUI.Hide();
        else if (isPlayerInRange) promptUI.ShowKey(promptText);
        else if (useMarker) promptUI.ShowMarker();
        else promptUI.Hide();
    }

    protected abstract void Interact();
}
