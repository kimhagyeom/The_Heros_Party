using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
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

    [Header("대화 카메라")]
    [SerializeField, Range(0f, 1f)] private float speakerLean = 0.4f; // 0: 둘의 가운데, 1: 말하는 캐릭터
    [SerializeField] private Vector3 focusOffset = new Vector3(0f, 0f, -2f);
    private Transform focusPoint;

    [Header("보스 등장")]
    [SerializeField] private float introDelay = 0.5f;// 보스를 비추기 전 플레이어를 보여주는 시간
    [SerializeField] private float revealSmooth = 0.6f;// 보스에게 가는 카메라 부드러움
    [SerializeField] private float revealTime = 2.5f;// 보스에게 가서 머무는 시간

    private Action onEnd;   // 보스방이 맡긴 쪽지 보관

    private void Start()
    {
        dialoguePanel.OnLineShown += HandleLineShown;
        focusPoint = new GameObject("DialogueFocus").transform;
    }

    public void HandleLineShown(DialogueLine line)
    {
        if(line.cameraKey == CameraKey.Normal) return;

        Transform speaker = FindPoint(line.cameraKey);
        if (speaker == null) return;

        focusPoint.position = Vector3.Lerp(GetCenter(), speaker.position, speakerLean) + focusOffset;
        CameraFollow.Instance.Follow(focusPoint);
    }
    private Transform FindPoint(CameraKey key)
    {
        foreach(CameraPoint cp in cameraPoints)
        {
            if(cp.key == key) return cp.point;
        }
        return null;
    }
    // 대화하는 캐릭터들의 가운데
    private Vector3 GetCenter()
    {
        Vector3 sum = Vector3.zero;
        foreach (CameraPoint cp in cameraPoints)
            sum += cp.point.position;
        return sum / cameraPoints.Length;
    }
    private void OnDialogueEnd()
    {
        StartCoroutine(EndRoutine());
    }

    private IEnumerator EndRoutine()
    {
        CameraFollow.Instance.ClearFocus();   // 추가: 원래대로 플레이어 따라가기
        while (CameraFollow.Instance.IsReturning)
            yield return null;
        if (player != null) player.EnableControl();

        Action callback = onEnd;
        onEnd = null;
        callback?.Invoke();
    }

    public void PlayBossIntro(DialogueData data, Action onEnd)
    {
        StartCoroutine(BossIntroRoutine(data, onEnd));
    }

    private IEnumerator BossIntroRoutine(DialogueData data, Action onEnd)
    {
        if (player != null) player.DisableControl();
        yield return WaitOrSkip(introDelay);
        Transform boss = FindPoint(CameraKey.Boss);

        if (boss != null)
        {
            CameraFollow.Instance.Follow(boss, revealSmooth);
            yield return WaitOrSkip(revealTime);
        }
        PlayDialogue(data, onEnd);
    }
    private IEnumerator WaitOrSkip(float time)
    {
        while (time > 0f)
        {
            yield return null;
            time -= Time.deltaTime;

            if (PausedPanel.IsPaused) continue;

            if (Mouse.current.leftButton.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
                yield break;
        }
    }

    public void PlayDialogue(DialogueData data, Action onEnd)
    {
        this.onEnd = onEnd;

        if (player != null) player.DisableControl();   

        dialoguePanel.Play(data, OnDialogueEnd);
    }
}