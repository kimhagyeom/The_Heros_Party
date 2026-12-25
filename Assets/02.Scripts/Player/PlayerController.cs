using System.Collections;
using Unity.Multiplayer.PlayMode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System;
using Unity.VisualScripting;

// 입력, 이동, 바라보는 방향, 대시, 넉백 실행 담당
// 피격 반응(데미지 텍스트, 무적, 감염도, 사망)은 Player가 담당
[RequireComponent(typeof(Health))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private Transform spriteVisual;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float knockbackDuration = 0.2f;
    [SerializeField] private float attackMoveSpeedRate = 0.1f; //기본 공격 중 이동 속도
    [SerializeField] private Transform dashEffectPos;
    [SerializeField] private GameObject dashEffectPrefab;
    [SerializeField] private Image dashSlot;
    public Collider hitbox;
    public int HurtboxLayer => hitbox.gameObject.layer;

    private PlayerInputActions inputActions; // 실제 값을 저장하는 필드 (소문자, private)

    public PlayerInputActions InputActions => inputActions;
    private Vector2 moveInput;
    public PlayerStats stats = new PlayerStats();
    private CharacterController controller;
    private Animator animator;
    private Health health;   // 대시 무적에 사용
    private PlayerAttack playerAttack; // 공격 중 여부 확인용
    private PlayerSkillController skillController; // 스킬 사용 중 여부 확인용
    public bool isDash = false;
    private bool isBack = false;
    public float facingSign;
    private Vector3 lastMoveDir;
     public Vector3 AimDirection { get; private set; } = Vector3.forward;

    private Coroutine regenRoutine;
    private Coroutine knockbackRoutine;

    float stunUntil;
    [Header("Sound Clip")]
    [SerializeField] private AudioClip Player_Dash;

    // 플레이어 행동 상태 / 공격이나 스킬을 시작할 수 있는지 판단할 때 IsBusy 하나만 보면 되도록 모아둠/
    // 새 행동(스킬 등)이 생기면 IsBusy에 추가!!
    public bool IsKnockback { get; private set; }
    public bool IsDashing => isDash;
    public bool IsAttacking => playerAttack != null && playerAttack.IsAttacking;
    public bool IsCasting => skillController != null && skillController.IsCasting;
    public bool IsStunned => Time.time < stunUntil;
    public bool IsBusy => IsKnockback || isDash || IsAttacking || IsCasting || IsStunned;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        if (mainCamera == null) mainCamera = Camera.main;
        stats.Init();

        health = GetComponent<Health>();
        playerAttack = GetComponent<PlayerAttack>();
        skillController = GetComponent<PlayerSkillController>();

        inputActions = new PlayerInputActions();
        lastMoveDir = Vector3.forward;
    }

    void OnEnable()
    {
        inputActions.Player.Move.performed += OnMove;
        inputActions.Player.Move.canceled += OnMove;
        inputActions.Player.Dodge.performed += OnDodgePerformed;
        inputActions.Player.Enable();
    }
    void OnDisable()
    {
        inputActions.Player.Move.performed -= OnMove;
        inputActions.Player.Move.canceled -= OnMove;
        inputActions.Player.Dodge.performed -= OnDodgePerformed;
        inputActions.Player.Disable();
    }

    private void OnMove(InputAction.CallbackContext ctx)
    {
        moveInput = ctx.ReadValue<Vector2>();
    }
    private void OnDodgePerformed(InputAction.CallbackContext ctx)
    {
        HandleDodge();
    }
    
    void Update()
    {
        if (PausedPanel.IsPaused) return;
        if (health.Current <= 0) return;

        dashSlot.fillAmount = stats.currentStamina / stats.maxStamina;
        Vector3 moveDirection = new Vector3(moveInput.x, 0f, moveInput.y);
        if (moveDirection.sqrMagnitude > 0.0001f)
            lastMoveDir = moveDirection.normalized;

        // 앞, 뒤 구분
        if(lastMoveDir.x < 0f && facingSign > 0f) 
        {
            isBack = true;
            animator.SetBool(AnimHash.IsBack, isBack);
        }
        else if(lastMoveDir.x > 0f && facingSign < 0f) 
        {
            isBack = true;
            animator.SetBool(AnimHash.IsBack, isBack);
        }
        else
        {
            isBack = false;
            animator.SetBool(AnimHash.IsBack, isBack);
        }

        // 넉백 중, 스킬 사용 중에는 입력 이동 무시
        bool canMove = !IsKnockback && !IsCasting && !IsStunned;
        if (canMove)
        {
            //기본 공격 중(attack)에는 거의 제자리 속도
            float speed = IsAttacking ? stats.Move_Speed * attackMoveSpeedRate : stats.Move_Speed;
            controller.SimpleMove(moveDirection * speed);
        }
        bool isMoving = canMove && moveDirection.sqrMagnitude > 0.0001f;
        if (animator != null)
        {
            animator.SetBool(AnimHash.IsMoving, isMoving);
        }

        // 스킬 사용 중에는 시작할 때 방향 유지 (마우스를 돌려도 안 바뀜)
        if (!IsCasting && !IsStunned)
            HandleFacing();
    }

    //마우스 커서가 가리키는 위치 (바라보는 방향, 스킬 대상 찾기에 사용)
    public bool TryGetMouseWorldPosition(out Vector3 mouseWorldPos)
    {
        mouseWorldPos = Vector3.zero;

        Mouse mouse = Mouse.current;
        if(mouse == null) return false;

        Vector2 mousePos = mouse.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePos);

        Plane groundPlane = new Plane(Vector3.up, transform.position);
        if (!groundPlane.Raycast(ray, out float distance)) return false;

        mouseWorldPos = ray.GetPoint(distance);
        return true;
    }
    // 감지 방식 수정
    public bool TryGetMouseRay(out Ray ray)
    {
        ray = default;
        
        Mouse mouse = Mouse.current;
        if(mouse == null) return false;

        ray = mainCamera.ScreenPointToRay(mouse.position.ReadValue());

        return true;
    }

    public void FaceDirection(Vector3 direction)
    {
        //direction.y = 0f;
        if(direction.sqrMagnitude <= 0.0001f) return;

        AimDirection = direction.normalized;
        
        if(spriteVisual != null)
        {
            spriteVisual.rotation = Quaternion.identity;

            facingSign = direction.x >= 0 ? 1f : -1f;

            Vector3 localScale = spriteVisual.localScale;
            spriteVisual.localScale = new Vector3(Mathf.Abs(localScale.x) * facingSign, localScale.y, localScale.z);
        }
    }

    // 순간이동: CharacterController가 켜져 있으면 위치를 직접 바꿔도 되돌려지므로 잠깐 끄고 이동
    public void Teleport(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
    }

    private void HandleFacing()
    {
        if (TryGetMouseWorldPosition(out Vector3 mouseWorldPos))
            FaceDirection(mouseWorldPos - transform.position);
    }
    private void HandleDodge()
    {
        if(isDash ||  (IsCasting && !skillController.IsCancelable) || IsStunned || stats.currentStamina < stats.dash_Stamina_Cost) return;

        stats.currentStamina -= stats.dash_Stamina_Cost;
        stats.currentStamina = Mathf.Clamp(stats.currentStamina, 0, stats.maxStamina);

        animator.SetTrigger(AnimHash.Dash);
        SoundManager.Instance.PlaySFX(Player_Dash);
        // 대시 이펙트
        Instantiate(dashEffectPrefab, dashEffectPos.position, Quaternion.identity);
        StartCoroutine(DashRoutine());

        if(regenRoutine != null) StopCoroutine(regenRoutine);
        regenRoutine = StartCoroutine(RegenStamina());
    }
    IEnumerator RegenStamina()
    {
        yield return new WaitForSeconds(stats.stamina_Regen_Delay);

        while(stats.currentStamina < stats.maxStamina)
        {
            stats.currentStamina += stats.stamina_Regen * Time.deltaTime; // 초당 회복량
            stats.currentStamina = Mathf.Clamp(stats.currentStamina, 0, stats.maxStamina);
            yield return null;
        }
        regenRoutine = null;
    }
    IEnumerator DashRoutine()
    {
        isDash = true;
        hitbox.enabled = false;

        Vector3 direction = lastMoveDir;

        // dashDuration 동안 dash_Distance만큼 가도록 속도 계산 (넉백과 같은 방식)
        float speed = stats.dashDuration > 0f ? stats.dash_Distance / stats.dashDuration : 0f;
        bool invincibleApplied = false;
        float elapsed = 0f;

        while(elapsed < stats.dashDuration)
        {
            // 무적은 시작 시간이 지난 시점에 한 번만 적용
            if (!invincibleApplied && elapsed >= stats.dash_Invincible_Start)
            {
                health.AddInvincible(stats.dash_Invincible_Duration);
                invincibleApplied = true;
            }

            // 마지막 프레임은 남은 시간만큼만 이동해서 거리 초과 방지
            float step = Mathf.Min(Time.deltaTime, stats.dashDuration - elapsed);
            controller.Move(direction * speed * step);
            elapsed += step;
            yield return null;
        }

        isDash = false;
        hitbox.enabled = true;
    }

    // Player가 호출: 방향으로 거리만큼 짧은 시간 동안 밀림
    public void Knockback(Vector3 dir, float distance) => Knockback(dir, distance, distance / knockbackDuration);

    // 속도 지정 넉백 (보스 밀쳐내기)
    public void Knockback(Vector3 dir, float distance, float speed)
    {
        if (speed <= 0f) return;
        if (knockbackRoutine != null)
            StopCoroutine(knockbackRoutine);

        knockbackRoutine = StartCoroutine(KnockbackCoroutine(dir, distance / speed, speed));
    }

    IEnumerator KnockbackCoroutine(Vector3 dir, float duration, float speed)
    {
        IsKnockback = true;

        dir.y = 0f;
        dir.Normalize();

        float elapsed = 0f;
        while (elapsed < duration)
        {
            controller.Move(dir * speed * Time.deltaTime);
            elapsed += Time.deltaTime;
            yield return null;
        }
        IsKnockback = false;
        knockbackRoutine = null;
    }
    // 기절
    public void Stun(float duration)
    {
        stunUntil = Mathf.Max(stunUntil, Time.time + duration);
    }
    // 흙벽처럼 외부에서 밀 때 사용
    public void Push(Vector3 delta)
    {
        controller.Move(delta);
    }
    public void ResetState() //리셋 시 상태 처음으로
    {
        StopAllCoroutines();
        regenRoutine = null;
        knockbackRoutine = null;

        isDash = false;
        IsKnockback = false;
        stunUntil = 0f;
        moveInput = Vector2.zero;

        stats.Init();

        if (animator != null)
        {
            animator.SetBool(AnimHash.IsMoving, false);
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.ResetTrigger(AnimHash.Death);
            animator.SetTrigger(AnimHash.Idle);
        }
    }
    public void PlayDeath()
    {
        if (animator == null) return;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.ResetTrigger(AnimHash.Dash);
        animator.ResetTrigger(AnimHash.Idle);
        animator.SetTrigger(AnimHash.Death);
    }
    IEnumerator Increase_Infection(float amount) // 정신감염도 상승
    {
        while (true)
        {
            stats.currentInfection += Time.deltaTime * amount;
            stats.currentInfection = Mathf.Clamp(stats.currentInfection, stats.start_Infection, stats.max_Infection);
            if(stats.currentInfection >= stats.max_Infection)
            {
                // TODO: 사망 처리는 Player 담당. 이 코루틴을 쓸 때 Player로 옮기기
                yield break;
            }

            yield return null;
        }
    }
}