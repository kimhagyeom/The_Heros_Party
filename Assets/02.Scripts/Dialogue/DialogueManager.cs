using System;
using UnityEngine;

public class DialogueManager : Singleton<DialogueManager>
{
    [SerializeField] private DialoguePanel dialoguePanel;
    [SerializeField] private Player player;

    private Action onEnd;   // 보스방이 맡긴 쪽지 보관

    public void PlayDialogue(DialogueData data, Action onEnd)
    {
        this.onEnd = onEnd;

        if (player != null) player.DisableControl();   

        dialoguePanel.Play(data, OnDialogueEnd);
    }

    private void OnDialogueEnd()
    {
        if (player != null) player.EnableControl();   

        Action callback = onEnd;   
        onEnd = null;             
        callback?.Invoke();       
    }
}