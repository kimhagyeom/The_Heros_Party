using UnityEngine;
using WitchGardenDemo;

// 플레이어 본체: Health 알림을 받아서 반응을 결정하고 지시
// (Enemy와 같은 역할. 입력·이동·대시·넉백 실행은 PlayerController가 담당)
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(PlayerController))]
public class Player : MonoBehaviour
{
    [SerializeField] private DamageText damageTextPrefab;
    [SerializeField] private Vector3 damageTextOffset = new Vector3(0, 2f, 0);
    [SerializeField] private HitFlash hitFlash;
    private Health health;
    private PlayerController controller;

    private PlayerStats Stats => controller.stats;
    public bool IsDead => health.IsDead;
    [SerializeField]private  CameraFollow cameraFollow;

    void Awake()
    {
        health = GetComponent<Health>();
        controller = GetComponent<PlayerController>();

        health.Init(Stats.maxHealth, Stats.startHealth);
    }

    void OnEnable()
    {
        health.OnDamaged += OnHit;
        health.OnDied += Die;
    }

    void OnDisable()
    {
        health.OnDamaged -= OnHit;
        health.OnDied -= Die;
    }

    // 실제 HP 감소는 Health가 처리하고, 여기선 피격 후 반응만
    void OnHit(DamageInfo info)
    {
        ShowDamageText(info);
        //cameraFollow.ShakeCamera();
        health.AddInvincible(Stats.hit_Invincible_Time);
        if (hitFlash != null) hitFlash.PlayBlink(Stats.hit_Invincible_Time);

        // 넉백: 플레이어는 기본적으로 안 밀리고, 공격 쪽이 넉백 거리를 보냈을 때만 밀림
        if (info.knockbackDistance > 0f)
            controller.Knockback(info.hitDirection, info.knockbackDistance);

        // 감염도: 공격에 감염도가 있으면 증가, 최대치 도달 시 사망
        if (info.infection > 0f)
        {
            Stats.currentInfection = Mathf.Clamp(Stats.currentInfection + info.infection, 0f, Stats.max_Infection);
            if (Stats.currentInfection >= Stats.max_Infection)
                Die();
        }
    }

    void ShowDamageText(DamageInfo info)
    {
        if (damageTextPrefab == null) return;

        DamageText dt = Instantiate(damageTextPrefab, transform.position + damageTextOffset, Quaternion.identity);
        dt.Setup(info.damage,info.damageType);
    }

    void Die()
    {
        if (IsDead && !controller.enabled) return;   // 감염도 + HP로 두 번 불려도 한 번만
        Debug.Log("Player has died!");
        DisableControl();
        if (hitFlash != null) hitFlash.Stop();
        controller.PlayDeath();
        GameManager.Instance.GameOver();
    }
    // 조작 끄기: 사망, 보스 클리어 포탈에서 사용
        public void DisableControl()
    {
        controller.enabled = false;
        controller.StopAllCoroutines();

        if (TryGetComponent(out PlayerAttack attack))
        {
            attack.enabled = false;
            attack.StopAllCoroutines();
        }
        if (TryGetComponent(out PlayerSkillController skill))
        {
            skill.enabled = false;
            skill.StopAllCoroutines();
        }
        if (TryGetComponent(out SkillExecutor executor))
            executor.StopAllCoroutines();   // 회전베기 판정, 이동 스킬, 잔영 공격
    }
    // 조작 다시 켜기: 리셋할 때
    public void EnableControl()
    {
        controller.enabled = true;
        if (TryGetComponent(out PlayerAttack attack)) attack.enabled = true;
        if (TryGetComponent(out PlayerSkillController skill)) skill.enabled = true;
    }

    public void ResetPlayer() //리셋 시 stageManaver 가 호출 
    {
        EnableControl();
        controller.ResetState();

        if (TryGetComponent(out PlayerSkillController skill)) skill.ResetSkills();
        if (TryGetComponent(out PlayerAttack attack)) attack.ResetAttack();

        health.Init(Stats.maxHealth, Stats.startHealth);
    }
    // 베이스캠프: 스탯 변경 후 호출
    // 바뀐 최대 체력/스태미나를 적용하고 가득 채움
    public void RefreshStats()
    {
        health.Init(Stats.maxHealth, Stats.maxHealth);
        Stats.currentStamina = Stats.maxStamina;
    }
}