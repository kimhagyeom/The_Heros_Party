using TMPro;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using System;
using WitchGardenDemo;

public class DialoguePanel : MonoBehaviour
{
    [SerializeField] private GameObject visual;
    [SerializeField] private TMP_Text characterName;
    [SerializeField] private TMP_Text dialogueLines;
    [SerializeField] private Image characterIcon;
    private DialogueData dialogueData;
    private int index;
    public event Action<DialogueLine> OnLineShown;
    private Action onEnd;

    public void Play(DialogueData data,  Action onEnd)
    {
        // 데이터 저장, index 0, visual 켜기, ShowLine
        dialogueData = data;
        this.onEnd = onEnd;
        index = 0;  
        visual.SetActive(true);
        ShowLine();
    }

    private void ShowLine()
    {
        // lines[index]의 이름, 대사, 이미지를 UI에 넣기
       DialogueLine line = dialogueData.dialogueLine[index];
        characterName.text = line.characterName;
        dialogueLines.text = line.dialogueLines;
        OnLineShown?.Invoke(line);
        if (characterIcon != null)
        {
            bool hasSprite = line.characterSprite != null;
            characterIcon.sprite = line.characterSprite;
            characterIcon.enabled = hasSprite; 
        }
           
       
    }

    private void Next()
    {
        // index++, 끝이면 End, 아니면 ShowLine
        index++;
        if(index >= dialogueData.dialogueLine.Length)
        {
            End();
            return;
        }
        else ShowLine();
    }

    private void End()
    {
        visual.SetActive(false);
        onEnd?.Invoke();
        onEnd = null;
    }

    private void Update()
    {
        if (!visual.activeSelf) return;   // 대화 중이 아니면 아무것도 안 함

        bool click = Mouse.current.leftButton.wasPressedThisFrame;
        bool space = Keyboard.current.spaceKey.wasPressedThisFrame;

        if (click || space)
            Next();
    }
}
