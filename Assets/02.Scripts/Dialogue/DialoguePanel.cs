using TMPro;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class DialoguePanel : MonoBehaviour
{
    [SerializeField] private GameObject visual;
    [SerializeField] private TMP_Text characterName;
    [SerializeField] private TMP_Text dialogueLines;
    [SerializeField] private Image characterIcon;
    private DialogueData dialogueData;
    private int index;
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
        if (characterIcon != null)
            characterName.text = dialogueData.dialogueLine[index].characterName;
        dialogueLines.text = dialogueData.dialogueLine[index].dialogueLines;
       // if(characterIcon.sprite != null)
       //     characterIcon.sprite = dialogueData.dialogueLine[index].characterSprite;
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
