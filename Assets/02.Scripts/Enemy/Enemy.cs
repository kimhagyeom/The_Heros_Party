using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health))]
public class Enemy : MonoBehaviour
{
    public Health health;
    private EnemyAI_S ai;
    protected EnemyMovement movement;
    [SerializeField] private EnemyData enemyData;
    //[SerializeField] private HitFlash hitFlash;
    [SerializeField] private DamageText damageTextPrefab;
    [SerializeField] private Vector3 damageTextOffset = new Vector3(0, 2f, 0);
    [SerializeField] private float stackSpacing = 0.8f; // 한 칸 높이
    [SerializeField] private float stackDelay = 0.15f;
    [SerializeField] private Vector3 markerOffset; // 타겟 마커 위치 조절 (적마다 다르게)
    private int lastTextFrame = -1; // 마지막으로 숫자를 띄운 프레임 번호
    private int stackCount = 0;     // 그 프레임에서 몇 번째 숫자인지

    public EnemyData Data => enemyData;
    public bool IsDead => health.IsDead;
    public Vector3 MarkerOffset => markerOffset;

    void Awake()
    {
        health = GetComponent<Health>();
        movement = GetComponent<EnemyMovement>();
        ai = GetComponent<EnemyAI_S>();
        health.OnDamaged += ShowDamageText;
        health.OnDamaged += OnHit;
        health.OnDied += Die;
    }

    public virtual void Start()
    {
        health.Init(enemyData.max_HP);

        EnemyRegistry.Instance.Register(this);
    }

    void ShowDamageText(DamageInfo damageInfo)
    {
        if (damageTextPrefab == null) return;

        if (Time.frameCount == lastTextFrame)
        {
            stackCount++;
        }
        else
        {
            stackCount = 0;
            lastTextFrame = Time.frameCount;
        }

        Vector3 pos = transform.position + damageTextOffset + Vector3.up * (stackCount * stackSpacing);;
        DamageText dt = Instantiate(damageTextPrefab, pos, Quaternion.identity);
        dt.Setup(damageInfo.damage, damageInfo.damageType, stackCount * stackDelay);
    }
    public virtual void OnHit(DamageInfo info) //보스가 이 함수를 덮어쓰기
    {
        //if(hitFlash != null) hitFlash.PlayTint();
        if (ai != null && ai.IsSuperArmor) return;

        // 경직과 넉백이 동시에 발생한다면 
        // if(!enemyData.can_Knockback && !enemyData.can_Stagger) return;
        //ai.Stagger(enemyData.stagger_Duration);
        //movement.KnockBack(info);
        if(enemyData.can_Stagger)
            ai.Stagger(enemyData.stagger_Duration);
        if(enemyData.can_Knockback)
            movement.KnockBack(info);
    }
    protected virtual void Die()
    {
        EnemyRegistry.Instance.Unregister(this);
        Destroy(gameObject);
    }
}
