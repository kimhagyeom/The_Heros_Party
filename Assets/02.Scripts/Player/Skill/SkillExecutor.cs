using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillExecutor : MonoBehaviour
{
    [SerializeField] private LayerMask enemyMask;
    [SerializeField] private LayerMask obstacleMask = 1;    // 투사체를 막는 벽 레이어 (기본: Default)
    [SerializeField] private LayerMask teleportBlockMask = 1; // 일섬을 막는 벽 레이어 (흙벽은 빼기)
    [SerializeField] LayerMask playerHitMask;
    [SerializeField] private float behindDistance = 1f;     //일섬?: 대상 중심에서 얼마나 뒤로 이동할지
    [SerializeField] private float projectileSpawnOffset = 0.5f; // 단검 쇄도: 몸 앞 몇 m에서 투사체 생성
    [SerializeField] private AfterimageEffect afterimageEffect;
    [SerializeField] private PlayerSkillController skillController;
    [SerializeField] private Transform skillEffectPos;

    private Transform shadowOrigin;
    private Transform aimOrigin;

    private DPMTracker dpmTracker;
    private CharacterController characterController;
    private PlayerAttack playerAttack;
    public int bonusDamage = 0; // 스킬에 의한 추가 피해량

    [SerializeField] private BuffData fevorData;
    private BuffController buffController;
    private bool fevorPending;
    [Header("Sound Clips")]
    [SerializeField] private AudioClip spin_Attack;
    [SerializeField] private AudioClip flash_Attack;
    [SerializeField] private AudioClip throw_Attack;

    void Awake()
    {
        dpmTracker = GetComponent<DPMTracker>();
        characterController = GetComponent<CharacterController>();
        playerAttack = GetComponent<PlayerAttack>();
        buffController = GetComponent<BuffController>();
        shadowOrigin = new GameObject("ShadowOrigin").transform;
        aimOrigin = new GameObject("AimOrigin").transform;
    }

    //일섬: 커서 반경 안 + 사거리 안에 있는 적 중 커서에 가장 가까운 적, 없으면 null
    public Enemy FindTargetInRange(PlayerController player, SkillData data, float hoverRadius)
    {
        if (!player.TryGetMouseWorldPosition(out Vector3 mousePos)) return null;

        Vector3 ownerPos = player.transform.position;
        float sqrRange = data.range * data.range;
        Enemy best = null;
        float bestSqrToMouse = hoverRadius * hoverRadius;

        foreach (Enemy enemy in EnemyRegistry.Instance.ActiveEnemies)
        {
            if (enemy == null || enemy.IsDead) continue;

            Vector3 toEnemy = enemy.transform.position - ownerPos;
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude > sqrRange) continue;

            Vector3 toMouse = enemy.transform.position - mousePos;
            toMouse.y = 0f;
            if (toMouse.sqrMagnitude <= bestSqrToMouse)
            {
                bestSqrToMouse = toMouse.sqrMagnitude;
                best = enemy;
            }
        }
        return best;
    }
    // 콜라이더 감지 방식
    public Enemy FindBestEnemy(PlayerController player, float hitRadius)
    {
        if(!player.TryGetMouseRay(out Ray ray)) return null;

        RaycastHit[] hits = Physics.SphereCastAll(
            ray,
            hitRadius,
            100f,
            enemyMask,
            QueryTriggerInteraction.Collide
        );

        Enemy best = null;
        float bestDistance = float.MaxValue;

        foreach(RaycastHit hit in hits)
        {
            Enemy enemy = hit.collider.GetComponent<Enemy>();
            if (enemy == null || enemy.IsDead) continue;
            if(hit.distance < bestDistance)
            {
                bestDistance = hit.distance;
                best = enemy;
            }
        }
        return best;
    }

    // 일섬 경로 길이
    public float GetPathLength(Transform owner, Enemy target, SkillData data)
    {
        Vector3 toTarget = target.transform.position - owner.position;
        toTarget.y = 0f;
        return Mathf.Min(toTarget.magnitude, data.length);
    }

    public void Execute(PlayerController player, SkillData data, Enemy target)
    {
        SpawnSkillEffect(player, data);

        bonusDamage = buffController != null ? buffController.GetStack(fevorData) : 0;
        fevorPending = bonusDamage > 0;
        Debug.Log($"[열의] 읽은 스택={bonusDamage}, data={fevorData}");

        if(data.move_Type == MoveType.Move)
        {
            StartCoroutine(MoveRoutine(player, data));
        }
        if (data.atk_Type == AttackType.Melee && data.hitbox_Shape == HitboxShape.Sector)
        {
            StartCoroutine(MeleeSectorRoutine(player, data));
            return;
        }

        if (data.move_Type == MoveType.Target_Back && target != null)
        {

            TargetSlash(player, data, target);        
            return;
        }

        if (data.atk_Type == AttackType.Projectile)
        {
            FireProjectiles(player, data);
            return;
        }

        Debug.Log($"{data.skill_Name}: {data.atk_Type}/{data.hitbox_Shape} 스킬은 아직 구현 안 됨");
    }

    void SpawnSkillEffect(PlayerController player, SkillData data)
    {
        if (data.effectPrefab == null || skillEffectPos == null) return;

        GameObject fx = Instantiate(data.effectPrefab, skillEffectPos.position, data.effectPrefab.transform.rotation);

        if (player.facingSign < 0f && fx.TryGetComponent(out ParticleSystemRenderer r))
            r.flip = new Vector3(1f, 0f, 0f);
    }

    // 일섬?: 대상까지의 경로에 있는 적과 대상을 한 번에 베고 대상의 뒤로 순간이동
    void TargetSlash(PlayerController player, SkillData data, Enemy target, float rate = 1f)
    {
        SoundManager.Instance.PlaySFX(flash_Attack);
        Transform owner = player.transform;
        Vector3 toTarget = target.transform.position - owner.position;
        toTarget.y = 0f;
        Vector3 dir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : player.AimDirection;
        player.FaceDirection(dir);

        float pathLength = Mathf.Max(GetPathLength(owner, target, data), 0.1f);
        float moveDistance = GetDistanceBeforeWall(owner, dir, toTarget.magnitude + behindDistance);
        Vector3 destination = owner.position + dir * moveDistance;

        HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
        aimOrigin.SetPositionAndRotation(owner.position, Quaternion.LookRotation(dir)); 

        foreach (IDamageable hit in HitDetector.CheckBox(aimOrigin, data.width, pathLength, enemyMask)) 
            hitTargets.Add(hit);
        if (target.TryGetComponent(out IDamageable targetDamageable))
            hitTargets.Add(targetDamageable); // 대상은 경로(최대 length) 밖이어도 항상 맞음

        if(data.skillExtra.hit_Count >= 1)
        {
            for (int i = 1; i <= data.skillExtra.hit_Count; i++)
            {
                foreach (IDamageable hit in hitTargets)
                    DealDamage(player, hit, data, rate);
            }
        }
        if (data.skillExtra.shadowAtkdelay > 0f)
        {
            afterimageEffect.CreateGhost(data);   // A 자리에 그림자
            StartCoroutine(ShadowSlashRoutine(player, data, owner.position, Quaternion.LookRotation(dir), pathLength));
        }

        ShowSlashLine(data, dir * moveDistance);
        player.Teleport(destination);
    }

    // 일섬 선 표시
    void ShowSlashLine(SkillData data, Vector3 move)
    {
        if (data.slashLinePrefab == null) return;

        Vector3 start = characterController.bounds.center;
        SlashLine slashLine = Instantiate(data.slashLinePrefab);
        slashLine.Show(start, start + move);
    }

    IEnumerator ShadowSlashRoutine(PlayerController player, SkillData data,
                               Vector3 startPos, Quaternion startRot, float pathLength)
    {
        SoundManager.Instance.PlaySFX(flash_Attack);
        yield return new WaitForSeconds(data.skillExtra.shadowAtkdelay);

        // A 자리, 그때 방향으로 기준점 옮기기
        shadowOrigin.SetPositionAndRotation(startPos, startRot);

        bool hitAny = false;
        foreach (IDamageable hit in HitDetector.CheckBox(shadowOrigin, data.width, pathLength, enemyMask))
        {
            DealDamage(player, hit, data, 0.5f);   // 그림자 50%
            Debug.Log($"[그림자] {hit} 맞음");
            hitAny = true;
        }

        // 하나라도 맞았으면 일섬 쿨 1초 감소
        if (hitAny)
            skillController.ReduceSkillCooldown(skillController.FindSlot(data.skill_ID), 1f);
    }
    // 이동 스킬: 이동만 하고 공격은 없음
    IEnumerator MoveRoutine(PlayerController player, SkillData data)
    {
        Vector3 dir = player.AimDirection;
        float moveDistance = GetDistanceBeforeWall(player.transform, dir, data.move_Distance);
        float elapsed = 0f;
        if (data.move_Time <= 0f)
        {
            characterController.Move(dir * moveDistance);
            yield break;
        }
        while (elapsed < data.move_Time)
        {
            float step = moveDistance * Time.deltaTime / data.move_Time;
            characterController.Move(dir * step);
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    // 단검 쇄도: 바라보는 방향 기준으로 확산각 안에 투사체를 고르게 퍼뜨려 발사
    void FireProjectiles(PlayerController player, SkillData data)
    {
        SoundManager.Instance.PlaySFX(throw_Attack);
        Debug.Log($"AimDirection: {player.AimDirection}");
        if (data.projectilePrefab == null)
        {
            Debug.LogWarning($"{data.skill_Name}: projectilePrefab이 비어 있음");
            return;
        }

        Transform owner = player.transform;
        int count = Mathf.Max(1, data.projectile_Count);
        float startAngle = count > 1 ? -data.spread_Angle / 2f : 0f;
        float stepAngle = count > 1 ? data.spread_Angle / (count - 1) : 0f;
        float height = characterController != null ? characterController.center.y : 1f;

        Quaternion aimRotation = Quaternion.LookRotation(player.AimDirection);
        Vector3 spawnPos = owner.position + Vector3.up * height + player.AimDirection * projectileSpawnOffset;
        ProjectileSettings settings = new ProjectileSettings
        {
            speed = data.projectile_Speed,
            lifeTime = data.active_Time,
            width = data.width,
            length = data.length,
            pierce = data.projectile_Pierce,
            targetMask = enemyMask,
            obstacleMask = obstacleMask
        };

        HashSet<IDamageable> volleyHits = new();

        for (int i = 0; i < count; i++)
        {
            Quaternion rotation = aimRotation * Quaternion.Euler(0f, startAngle + stepAngle * i, 0f);
            GameObject obj = Instantiate(data.projectilePrefab, spawnPos, rotation);

            if (!obj.TryGetComponent(out Projectile projectile))
            {
                Debug.LogWarning($"{data.skill_Name}: projectilePrefab에 Projectile이 없음");
                Destroy(obj);
                return;
            }
            projectile.Init(settings, hit =>
            {
                if (volleyHits.Add(hit))                       // 처음 맞는 적
                {
                    DealDamage(player, hit, data);
                    return;
                }
                if (data.skillExtra.repeatHitRate <= 0f) return;   // 집중 공격 없으면 끝
                DealDamage(player, hit, data, data.skillExtra.repeatHitRate);   // 30%
            });
        }
    }

    // 캐릭터 몸통 크기의 구를 이동 방향으로 쏴서 벽에 닿으면 그 앞까지만
    float GetDistanceBeforeWall(Transform owner, Vector3 dir, float distance)
    {
        if (characterController == null) return distance;

        Vector3 center = owner.position + characterController.center;
        if (Physics.SphereCast(center, characterController.radius, dir, out RaycastHit hit,
                distance, teleportBlockMask, QueryTriggerInteraction.Ignore))
            return hit.distance;

        return distance;
    }

    IEnumerator MeleeSectorRoutine(PlayerController player, SkillData data)
    {
        HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
        SoundManager.Instance.PlaySFX(spin_Attack);
        float elapsed = 0f;
        if (data.skillExtra.clearProjectiles)
        {
            Vector3 ownerPos = player.transform.position;
            float sqrRange = data.range * data.range;
            int playerLayerBit = 1 << player.gameObject.layer;

            Projectile[] all = FindObjectsByType<Projectile>(FindObjectsSortMode.None);
            Debug.Log($"[환기] 찾은 투사체 {all.Length}개, 플레이어칸={playerLayerBit} (layer {player.gameObject.layer})");
            foreach(Projectile p in all)
            {
                Vector3 toP = p.transform.position - ownerPos;
                toP.y = 0f;
                if(toP.sqrMagnitude > sqrRange) continue;
                if((p.TargetMask & playerHitMask) == 0) continue;
                Destroy(p.gameObject);
            }
        }
        Debug.Log($"[환기] clearProjectiles={data.skillExtra.clearProjectiles}");

        do
        {
            aimOrigin.SetPositionAndRotation(player.transform.position, Quaternion.LookRotation(player.AimDirection));   // ← 추가
            foreach (IDamageable target in HitDetector.CheckSector(aimOrigin, data.range, data.angle, enemyMask))       // ← player.transform → aimOrigin
            {
                if (!hitTargets.Add(target)) continue;
                DealDamage(player, target, data);
            }

            elapsed += Time.deltaTime;
            yield return null;
        } while (elapsed < data.active_Time);
    }

    void DealDamage(PlayerController player, IDamageable target, SkillData d, float rate = 1f)
    {
        float pull = d.skillExtra.isPull ? -1f : 1f;
        float damage = Mathf.Floor(player.stats.base_Atk * d.dmg_Rate * rate + 0.5f);
        damage *= bonusDamage > 0 ? 1f + bonusDamage/100f : 1f;

        Vector3 hitDirection = target.transform.position - player.transform.position;
        hitDirection.y = 0f;


        DamageInfo damageInfo = new DamageInfo
        {
            damage = damage,
            infection = 0f,
            hitDirection = hitDirection.normalized * pull,
            knockbackDistance = 0f,
        };
        target.TakeDamage(damageInfo);
        if (fevorPending)
        {
            buffController.ConsumeAll(fevorData);
            fevorPending = false;
        }

        if (dpmTracker != null)
            dpmTracker.RecordDamage(damage);
    }
    void OnDestroy()
    {
        if (shadowOrigin != null) Destroy(shadowOrigin.gameObject);
        if (aimOrigin != null) Destroy(aimOrigin.gameObject);
    }
}
