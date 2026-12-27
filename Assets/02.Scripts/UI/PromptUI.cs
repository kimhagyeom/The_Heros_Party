using TMPro;
using UnityEngine;

public class PromptUI : MonoBehaviour
{
    public TMP_Text promptText;
    private void LateUpdate()
    {
        transform.rotation = Camera.main.transform.rotation;
    }
}
