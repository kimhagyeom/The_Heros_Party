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

    void Start()
    {
        if(promptUI != null)
        {
            HidePrompt();
        }
    }
    private void Update()
    {
        if (PausedPanel.IsPaused) return;
        if(!isPlayerInRange) return;
        if(isOneTime && isUsed) return;
        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            if(isOneTime) isUsed = true;
            Interact();
            HidePrompt();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerHealth = other.GetComponentInParent<Health>();
        
        if(isOneTime && isUsed) return; 
        ShowPrompt();
        Debug.Log("ontirggerenter");
    }

    private void OnTriggerExit(Collider other)
    {
        if(!other.CompareTag("Player")) return;

        playerHealth = null;

        HidePrompt();
    }

    private void ShowPrompt()
    {
        // 문구 넣고 켜기
        promptUI.promptText.text = promptText;
        isPlayerInRange = true;
        promptUI.gameObject.SetActive(isPlayerInRange);
        Debug.Log("showshowho");
    }

    private void HidePrompt()
    {
        // 끄기
        isPlayerInRange = false;
        promptUI.gameObject.SetActive(isPlayerInRange);
    }

    protected abstract void Interact();
}
