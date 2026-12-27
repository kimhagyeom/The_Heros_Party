using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.LowLevelPhysics;
using Random = UnityEngine.Random;

[Serializable]
public class PhaseInfo
{
    public float hpRatio;              // 이 페이즈가 시작되는 체력 비율
    public List<BossPattern> patterns; // 이 페이즈에서 쓰는 패턴
    public BossPattern entryPhasePattern;
}
public enum BossState { Idle, Chase , Pattern, Stunned, Dead }
public class BossController : Enemy
{    
    [SerializeField] List<PhaseInfo> phases;
    [SerializeField] float idleTime;
    [SerializeField] float retryDelay = 0.2f;
    [SerializeField] float restTime = 3f;        // 대기 상태 (평소보다 김)
    [SerializeField] private AttackTelegraph telegraph;
    [SerializeField] private PhaseGimmickPattern gimmickPattern;
    [SerializeField] List<BossPattern> openingPatterns;
    [SerializeField] BossPattern iceSpike2;
    [SerializeField] private float farDistance = 12f; // 플레이어랑 떨어진 거리
    private int openingIndex;
    List<BossPattern> bag = new List<BossPattern>();
    // 시아 범위
    [SerializeField] float visualRange;
    int shieldTriggerIndex; //발동한 보호막 트리거 수
    float pendingStunDuration; //패턴 종료 휴 기절
    float pendingStunMultiplier = 1f;
    int attackCount;

    // 기절 이펙트
    [SerializeField] GameObject stunEffectPrefab;
    GameObject stunEffect;
    Transform stunPoint; // 머리를 따라다니는 점 (Boss_Stun, Boss_Recover 클립에서 움직임)

    [Header("애니메이션")]
    [SerializeField] float recoverTime = 0.7f; // 기절 끝나기 전 일어나는 시간
    [SerializeField] float deathTime = 3f;     // 죽은 뒤 사라질 때까지 시간
    int lastTrigger = AnimHash.Idle;           // 마지막으로 보낸 트리거

    Transform spriteVisual;
    [SerializeField] private DialogueData bossDialogue;

    public void RequestStun(float duration, float multiplier)
    {
        pendingStunDuration = duration;
        pendingStunMultiplier = multiplier;
    }

    public BossContext ctx;
    BossPattern current; 
    BossPattern pendingPattern;
    
    private Animator animator;
    //EnemyMovement movement;
    NavMeshAgent agent;
    public void QueuePattern(BossPattern pattern) => pendingPattern = pattern;
    int phaseIndex;

    BossState state = BossState.Idle;
    Coroutine waitRoutine;
    Coroutine stunRoutine;

    public BossState State => state;

    bool started; //보스 방 입장
    public bool IsInBattle => started && !IsDead;

    // void Update()
    // {
    //     switch (state)
    //     {
    //         case BossState.Chase:
    //             UpdateChase();
    //             break;
    //     }
    // }

    void Update()
    {
        if (!IsInBattle || state == BossState.Stunned) return;
        FaceTarget();
    }

    public override void Start()
    {
        base.Start();
       // movement = GetComponent<EnemyMovement>();
        agent = GetComponent<NavMeshAgent>();
        health.OnDamaged += HandleDamaged;
        health.OnDied += HandleDied;
        animator = GetComponentInChildren<Animator>();

        if (spriteVisual == null)
        {
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null) spriteVisual = sr.transform;
        }
        if (spriteVisual != null) stunPoint = spriteVisual.Find("StunPoint");
    }

    public void StartBattle() // 보스 방 입장 시 Room이 호출
    {
        if (started) return;
        var player = FindFirstObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogWarning("BossController : PlayerController를 찾지 못함");
            return;
        }
        started = true;
        Init(player.transform);
    }

    void Init(Transform target)
    {
        PlayerController pc = target.GetComponentInParent<PlayerController>();
        int layer = pc != null ? pc.HurtboxLayer : target.gameObject.layer;

        openingIndex = 0;

        ctx = new BossContext
        {
            target = target,
            targetMask = 1 << layer,
            telegraph = telegraph,
            bossHealth = health,
            queuePattern = QueuePattern,
            requestStun = RequestStun,
            sendAnim = SendAnim,
            //boss = transform,
        };
        phaseIndex = 0;
        attackCount = 0;
        shieldTriggerIndex = 0;
        PickNext();
    }

    BossPattern DrawFromBag()
    {
        if (bag.Count == 0)
        bag.AddRange(phases[phaseIndex].patterns.FindAll(p => p != null)); // 현재 페이즈에 있는 패턴 다 넣기
        if (bag.Count == 0) return null; // 패턴이 없음
        
        int i = Random.Range(0, bag.Count);
        BossPattern picked = bag[i]; // 랜덤으로 선택
        bag.RemoveAt(i); // 고른 패턴 제거 
        return picked; // 리턴
    }
    private void PickNext()
    {
        if (state == BossState.Dead || state == BossState.Stunned) return;

        if (pendingPattern != null)
        {
            BossPattern next = pendingPattern;
            pendingPattern = null;
            Debug.Log($"[Boss] 예약 패턴 실행: {next.name} ({phaseIndex + 1}페이즈)");
            StartPattern(next);                          // [변경]
            return;
        }

        if (openingPatterns != null && openingIndex < openingPatterns.Count)
        {
            BossPattern opening = openingPatterns[openingIndex];
            openingIndex++;
            Debug.Log($"[Boss] 첫 공격 {openingIndex}: {opening.name}");
            StartPattern(opening);
            return;
        }
        // List<BossPattern> candidates = phases[phaseIndex].patterns.FindAll(p=> p != null && p.CanUse() && p.InRange(transform.position, ctx.target.position));

        // if(candidates.Count == 0) 
        // {
        //     state = BossState.Chase; // 쿨타임 중에는 추적
        //     ResumeMoving();
        //     waitRoutine = StartCoroutine(WaitThenPick(retryDelay));
        //     return;
        // }
        // BossPattern picked = candidates[Random.Range(0, candidates.Count)];

        Vector3 diff = ctx.target.position - transform.position;
        diff.y = 0f;
        if (iceSpike2 != null && diff.magnitude > farDistance)
        {
            Debug.Log($"[Boss] 플레이어가 멀어서 얼음가시2 확정 ({diff.magnitude:F1}m)");
            StartPattern(iceSpike2);
            bag.Remove(iceSpike2);   // 확정으로 썼으니 이번 바퀴에서 뺌
            return;
        }

        BossPattern picked = DrawFromBag();
        if (picked == null)                     // 페이즈에 패턴이 하나도 없을 때 대비
        {
            waitRoutine = StartCoroutine(WaitThenPick(retryDelay));
            return;
        }
        Debug.Log($"[Boss] 패턴 실행: {picked.name} ({phaseIndex + 1}페이즈)");

        StartPattern(picked);   
    }

    void StartPattern(BossPattern pattern)
    {
        StopMoving();
        current = pattern;
        state = BossState.Pattern;
        current.Run(ctx, OnPatternEnd);
    }
    private IEnumerator WaitThenPick(float delay)
    {
        yield return new WaitForSeconds(delay);
        waitRoutine = null;
        PickNext();
    }
    private void OnPatternEnd() // current 비우고 PickNext
    {
        BossPattern ended = current; 
        current = null;
        if(pendingStunDuration > 0f)
        {
            float d = pendingStunDuration, m = pendingStunMultiplier;
            pendingStunDuration = 0f;
            pendingStunMultiplier = 1f;
            Stun(d,m);
            return;
        }
        //state = BossState.Chase;   // 쉬는 동안 추적
        //ResumeMoving();
        state = BossState.Idle;
        SendAnim(AnimHash.Idle);
        if (ended != null && ended.CountThis) attackCount++;        
        float delay = idleTime;
        if (attackCount >= 3)          // 3번 공격 → 대기 상태
        {
            attackCount = 0;
            delay = restTime;
        }
        Debug.Log($"[Boss] {ended?.name} 끝, 공격 {attackCount}회, 대기 {delay}초");
        waitRoutine = StartCoroutine(WaitThenPick(delay));
    }

    // 진행 중인 패턴과 대기 코루틴을 모두 끊음
    void InterruptCurrent()
    {
        if (waitRoutine != null) { StopCoroutine(waitRoutine); waitRoutine = null; }
        if (current != null) { current.Stop(); current = null; }
        if (telegraph != null) telegraph.Hide(); // 끊긴 패턴의 경고 표시 정리
    }

    public void OnHpChanged(float ratio) // 추후 Hp 처리에서 사용 예정
    {
        if (!started || state == BossState.Dead) return;
        bool interrupt = false;

        int next = phaseIndex + 1;
        if (next < phases.Count && ratio <= phases[next].hpRatio)
        {
            phaseIndex = next;
            bag.Clear();
            if (phases[phaseIndex].entryPhasePattern != null)
                pendingPattern = phases[phaseIndex].entryPhasePattern;
            Debug.Log($"[Boss] {phaseIndex + 1}페이즈 진입 (HP {ratio:P0})");
            interrupt = true;
        }
        // 기믹이 진행 중일 때는 검사하지 않음 → 다음 피격 때 다시 확인
        if (gimmickPattern != null && !gimmickPattern.IsRunning)
        {
            float[] triggers = gimmickPattern.HpTriggers;
            bool fired = false;
            while (shieldTriggerIndex < triggers.Length && ratio <= triggers[shieldTriggerIndex])
            {
                shieldTriggerIndex++; // 한 번에 여러 개 넘어도 보호막은 1번만
                fired = true;
            }
            if (fired)
            {
                gimmickPattern.TriggerCount = shieldTriggerIndex;
                pendingPattern = gimmickPattern;
                Debug.Log($"[Boss] 보호막 기믹 트리거 {shieldTriggerIndex} (HP {ratio:P0})");
                interrupt = true;
            }
        }
        if (!interrupt) return;
        if (state == BossState.Stunned) return; // 기절 끝나면 pendingPattern부터 실행됨
        InterruptCurrent();
        state = BossState.Idle;
        SendAnim(AnimHash.Idle);
        PickNext();
    }
    void HandleDamaged(DamageInfo info)
    {
        OnHpChanged(health.Current / health.Max); 
        //Debug.Log(health.Current / health.Max);
    }
    Vector3 FlatDirTo(Vector3 pos)
    {
        Vector3 dir = pos - transform.position;
        dir.y = 0f;
        return dir;
    }
    // void UpdateChase()
    // {
    //     if (ctx.target == null) return;
    //     Vector3 dir = FlatDirTo(ctx.target.position);
    //     movement.LookAt(dir);
    //     movement.MoveTo(ctx.target.position);
    // }
    void StopMoving()
    {
        if (agent == null || !agent.isOnNavMesh) return;
        agent.isStopped = true;
        agent.ResetPath();
        agent.velocity = Vector3.zero;
    }
    void ResumeMoving()
    {
        if (agent == null || !agent.isOnNavMesh) return;
        agent.isStopped = false;
    }
    public void Stun(float duration, float damageMultiplier = 1f) // 보호막 파괴 성공 시 사용
    {
        if (state == BossState.Dead) return;
        InterruptCurrent();
        if (stunRoutine != null) StopCoroutine(stunRoutine);
        health.SetDamageMultiplier(damageMultiplier);
        stunRoutine = StartCoroutine(StunRoutine(duration));
    }
    IEnumerator StunRoutine(float duration)
    {
        state = BossState.Stunned;
        ShowStunEffect();
        SetStunAnim(true);
        yield return new WaitForSeconds(Mathf.Max(0f, duration - recoverTime));

        // 기절 시간 안에서 일어남 (전체 기절 시간은 그대로)
        SetStunAnim(false);
        yield return new WaitForSeconds(Mathf.Min(duration, recoverTime));
        ClearStunEffect();
        stunRoutine = null;
        health.SetDamageMultiplier(1f);
        state = BossState.Idle;
        PickNext();
    }

    void HandleDied()
    {
        InterruptCurrent();
        if (stunRoutine != null) StopCoroutine(stunRoutine);
        ClearStunEffect();
        health.SetDamageMultiplier(1f);
        state = BossState.Dead;
        if (gimmickPattern != null) gimmickPattern.EndFog(); // 쓰러지는 동안 안개 피해가 없게
        SetStunAnim(false);
        if (animator != null) animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        SendAnim(AnimHash.Death);
    }

    protected override void Die()
    {
        EnemyRegistry.Instance.Unregister(this);
        //Destroy(gameObject, deathTime);

    }

    void SendAnim(int trigger)
    {
        if (animator == null) return;
        animator.ResetTrigger(lastTrigger);
        animator.SetTrigger(trigger);
        lastTrigger = trigger;
    }

    void SetStunAnim(bool isStunned)
    {
        if (animator == null) return;
        animator.ResetTrigger(lastTrigger);
        animator.SetBool(AnimHash.IsStunned, isStunned);
    }

    void ShowStunEffect()
    {
        ClearStunEffect(); // 기절 중 다시 기절하면 이전 것 정리
        if (stunEffectPrefab == null || stunPoint == null) return;
        stunEffect = Instantiate(stunEffectPrefab, stunPoint);
        stunEffect.transform.localPosition = Vector3.zero;
    }

    void ClearStunEffect()
    {
        if (stunEffect != null)
        {
            Destroy(stunEffect);
            stunEffect = null;
        }
    }

    void FaceTarget()
    {
        if (spriteVisual == null || ctx.target == null) return;

        float x = ctx.target.position.x - transform.position.x;
        if (Mathf.Abs(x) < 0.01f) return;

        Vector3 scale = spriteVisual.localScale;
        scale.x = Mathf.Abs(scale.x) * (x > 0f ? 1f : -1f);
        spriteVisual.localScale = scale;
    }

    public override void OnHit(DamageInfo info) { } // 보스는 경직,넉백 없음

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, farDistance);
    }
}
