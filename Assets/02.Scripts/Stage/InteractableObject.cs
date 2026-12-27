using UnityEngine;
using UnityEngine.InputSystem;

public abstract class InteractableObject : MonoBehaviour
{
    [SerializeField] private PromptUI promptUI;
    [SerializeField] private string promptText;
    [SerializeField] private bool isOneTime;
    protected Health playerHealth;
    private bool isPlayerInRange = false;
    private bool isUsed = false;
    private bool hasInteracted = false;   // 한 번이라도 눌렀는지

    void Start()
    {
        ShowPrompt();   // 처음엔 공통으로 떠 있음
    }

    private void Update()
    {
        if (PausedPanel.IsPaused) return;
        if (!isPlayerInRange) return;
        if (isOneTime && isUsed) return;

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            Interact();
            hasInteracted = true;
            HidePrompt();               // 누르면 일단 무조건 사라짐

            if (isOneTime) isUsed = true;   // 일회용은 다시는 안 뜨게
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerHealth = other.GetComponentInParent<Health>();
        isPlayerInRange = true;

        // 한 번 누른 뒤에는 가까이 오면 다시 보이기 (일회용으로 이미 쓴 건 제외)
        if (hasInteracted && !(isOneTime && isUsed))
            ShowPrompt();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerHealth = null;
        isPlayerInRange = false;

        // 한 번 누른 뒤에는 멀어지면 사라지기
        if (hasInteracted)
            HidePrompt();
    }

    private void ShowPrompt()
    {
        if (promptUI == null) return;
        promptUI.gameObject.SetActive(true);
    }

    private void HidePrompt()
    {
        if (promptUI == null) return;
        promptUI.gameObject.SetActive(false);
    }

    protected abstract void Interact();
}