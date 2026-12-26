using System;
using UnityEngine;
using WitchGardenDemo;

[Serializable]
public class CameraPoint
{
    public CameraKey key;
    public Transform point;
}

public class DialogueManager : Singleton<DialogueManager>
{
    
    [SerializeField] private DialoguePanel dialoguePanel;
    [SerializeField] private Player player;
    [SerializeField] private CameraPoint[] cameraPoints;

    private Action onEnd;   // 보스방이 맡긴 쪽지 보관

    private void Start()
    {
        dialoguePanel.OnLineShown += HandleLineShown;
    }

    public void HandleLineShown(DialogueLine line)
    {
        if(line.cameraKey == CameraKey.Normal) return;

        foreach(CameraPoint cp in cameraPoints)
        {
            if(cp.key == line.cameraKey)
            {
                CameraFollow.Instance.Follow(cp.point);
                return;
            }
        }

    }
    private void OnDialogueEnd()
    {
        CameraFollow.Instance.ClearFocus();   // 추가: 원래대로 플레이어 따라가기
        if (player != null) player.EnableControl();

        Action callback = onEnd;
        onEnd = null;
        callback?.Invoke();
    }

    public void PlayDialogue(DialogueData data, Action onEnd)
    {
        this.onEnd = onEnd;

        if (player != null) player.DisableControl();   

        dialoguePanel.Play(data, OnDialogueEnd);
    }
}