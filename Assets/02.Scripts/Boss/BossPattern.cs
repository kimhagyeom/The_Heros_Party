
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public abstract class BossPattern : MonoBehaviour
{
    [SerializeField] protected BossPatternData data;

    public bool IsRunning { get; private set; }
    public bool CountThis => data == null || data.countThis;

    float lastEndTime = -999f;           // 마지막으로 끝난 시각 (쿨타임용)
    Coroutine routine;                    // 멈출 때 필요
    Action onEnd;                         // 끝나면 컨트롤러에 알릴 함수
    readonly List<GameObject> tracked = new();     // 정리할 오브젝트 목록

    public virtual bool CanUse()
    {
        if (IsRunning || data == null) return false;
        return Time.time >= lastEndTime + data.cooldown;
    }
    
    public float GetAtkRange()
    {
        if (data == null) return 0f;
        return data.atk_Range;
    }
    public virtual bool InRange(Vector3 bossPos, Vector3 targetPos)
    {
        if (data == null || data.atk_Range <= 0f) return true;   // 0이면 어디서든
        Vector3 diff = targetPos - bossPos;
        diff.y = 0f;
        return diff.magnitude <= data.atk_Range;
    }
    public void Run(BossContext ctx ,Action onEnd) // 시작
    {
        if(IsRunning) return;
        this.onEnd = onEnd;
        IsRunning = true;
        routine = StartCoroutine(Wrapper(ctx));
    }    
    public void Stop()
    {
        if (!IsRunning) return;

        if (routine != null) StopCoroutine(routine);
        routine = null;

        foreach (var obj in tracked)
            if (obj != null) Destroy(obj);   // 이펙트가 이미 사라졌을 수 있으니 null 체크
        tracked.Clear();

        OnStopped();
        IsRunning = false;
        onEnd = null;                         // 중지 시에는 알리지 않음
    }            

    protected abstract IEnumerator Execute(BossContext ctx);   // 패턴마다 구현 자식에서 실행
    
    protected virtual void OnStopped() { }      // 패턴별 추가 정리 (선택)
    protected GameObject Track(GameObject obj)  // 생성한 것 등록
    {
        tracked.Add(obj);
        return obj;
    }

    // 다른 패턴을 실행하고 끝날 때까지 기다림
    protected IEnumerator RunAndWait(BossPattern pattern, BossContext ctx)
    {
        if (pattern == null) yield break;
        pattern.Run(ctx, null);
        while (pattern.IsRunning) yield return null;
    }

    protected IEnumerator Charge(AttackTelegraph telegraph, float time)
    {
        float t = 0f;
        while (t < time)
        {
            telegraph.SetProgress(t / time);
            t += Time.deltaTime;
            yield return null;
        }
        telegraph.SetProgress(1f);
    }

    //연출
    protected IEnumerator Pop(Transform target, Vector3 endScale, float time)
    {
        float t = 0f;
        while (t < time)
        {
            if (target == null) yield break;

            float k = t / time;
            float s = k < 0.5f
                ? Mathf.Lerp(0f, 1.3f, k * 2f)
                : Mathf.Lerp(1.3f, 1f, (k - 0.5f) * 2f);
            target.localScale = endScale * s;

            t += Time.deltaTime;
            yield return null;
        }
        if (target != null) target.localScale = endScale;
    }

    // 카메라 흔들기
    protected void Shake(float power, float time)
    {
        if (WitchGardenDemo.CameraFollow.Instance != null)
            WitchGardenDemo.CameraFollow.Instance.ShakeCamera(power, time);
    }

    IEnumerator Wrapper(BossContext ctx)
    {
        yield return Execute(ctx);
    
        routine = null;
        tracked.Clear();          // 정상 종료: 지우지 않고 목록만 비움
        IsRunning = false;
        lastEndTime = Time.time;  // 쿨타임은 끝난 시각 기준

        var callback = onEnd;
        onEnd = null;
        callback?.Invoke();
    }    
}