using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class MagicMissilePattern : BossPattern
{
    [SerializeField] private Projectile missilePrefab;
    readonly ProjectileAttack projectileAttack = new ProjectileAttack();
    MagicMissileData D => (MagicMissileData)data;

    [SerializeField] private float sideOffset = 0.5f;      // 좌우 미사일 간격
    [SerializeField] private float infection = 0f;         // 정신 감염도
    [SerializeField] private float telegraphWidth = 0.3f;  // 경고선 두께
    [SerializeField] private float spawnHeight = 1f;       // 발사 높이

    [Header("이동")]
    [SerializeField] private float moveDistance = 6f;      // 뒤로 비행하는 거리
    [SerializeField] private float moveTime = 0.3f;        // 뒤로 비행하는 시간

    [Header("차징 이펙트")]
    [SerializeField] private GameObject chargeOrbPrefab;    // 미사일 자리에 하나씩 생기는 구체
    [SerializeField] private float orbScale = 1f;           // 다 찼을 때 구체 크기
    [SerializeField] private float fullRatio = 0.8f;        // 차징의 이 비율까지 구체가 다 자람, 나머지는 떨림
    [SerializeField] private float punchTime = 0.12f;       // 다 자란 구체가 팍 부푸는 시간
    [SerializeField] private float orbJitter = 0.05f;       // 발사 직전 구체 떨림 크기

    [Header("발사 연출")]
    [SerializeField] private float fireShake = 0.2f;        // 한 발마다 카메라 흔들림 세기
    [SerializeField] private float shakeTime = 0.1f;        // 카메라 흔들림 시간
    [SerializeField] private float recoilDistance = 0.3f;   // 한 발마다 뒤로 밀리는 거리

    private NavMeshAgent agent;

    void Start()
    {
        agent = GetComponentInParent<NavMeshAgent>();
    }

    protected override IEnumerator Execute(BossContext ctx)
    {
        //이동: 플레이어 반대 방향으로 튕겨 나감 (뒤에 벽이 있으면 제자리)
        Vector3 away = -GetDirToTarget(ctx);
        bool canMove = false;
        if (agent != null)
        {
            Vector3 start = agent.transform.position;
            canMove = !NavMesh.Raycast(start, start + away * moveDistance, out _, NavMesh.AllAreas);
        }
        float moved = 0f;

        //차징: 뒤로 빠지면서 바로 시작, 계속 조준, 미사일 자리에 구체가 하나씩 생김
        Vector3 dir = GetDirToTarget(ctx);
        int count = D.Missile_Count;
        GameObject[] orbs = new GameObject[count];
        float[] fullAt = new float[count];   // 구체가 다 자란 시각 (-1: 아직)
        for (int i = 0; i < count; i++) fullAt[i] = -1f;

        float charge = 0f;
        while (charge < D.warningTime)
        {
            // 앞쪽 moveTime 동안 뒤로 이동 (처음 빠르고 끝에서 감속)
            if (canMove && moved < moveDistance)
            {
                float k = Mathf.Clamp01(charge / moveTime);
                float goal = moveDistance * (1f - Mathf.Pow(1f - k, 3f));
                agent.Move(away * (goal - moved));
                moved = goal;
            }

            float progress = charge / D.warningTime;
            dir = GetDirToTarget(ctx);
            ctx.telegraph.ShowBoxAt(transform.position, Quaternion.LookRotation(dir), telegraphWidth, D.Missile_Range);
            ctx.telegraph.SetProgress(progress);   // 0 에서 1 로 차오름

            for (int i = 0; i < count; i++)
            {
                // 구체는 차징 앞쪽 fullRatio(80%) 안에 하나씩 다 자람
                float grow = Mathf.Clamp01(progress / fullRatio * count - i);
                if (grow <= 0f) continue;

                if (orbs[i] == null && chargeOrbPrefab != null)
                    orbs[i] = Track(Instantiate(chargeOrbPrefab, MissilePos(i, dir), chargeOrbPrefab.transform.rotation)); // 패턴이 끊기면 같이 삭제

                if (orbs[i] != null)
                {
                    float size = grow;
                    if (grow >= 1f)
                    {
                        if (fullAt[i] < 0f) fullAt[i] = charge;
                        float p = Mathf.Clamp01((charge - fullAt[i]) / punchTime);
                        size = 1f + Mathf.Sin(p * Mathf.PI) * 0.3f;
                    }
                    orbs[i].transform.localScale = Vector3.one * orbScale * size;

                    // 마지막 구간에선 떨림
                    Vector3 jitter = progress > fullRatio ? Random.insideUnitSphere * orbJitter : Vector3.zero;
                    orbs[i].transform.position = MissilePos(i, dir) + jitter;
                }
            }

            charge += Time.deltaTime;
            yield return null;
        }
        ctx.telegraph.Hide();

        //발사: 구체가 하나씩 미사일로 바뀌어 날아감 모두 같은 방향으로 직선 이동
        Quaternion rot = Quaternion.LookRotation(dir);

        var settings = new ProjectileSettings
        {
            speed = D.Missile_Speed,
            lifeTime = D.Missile_Speed > 0f ? D.Missile_Range / D.Missile_Speed : 0f,
            radius = D.Missile_Radius,
            pierce = false,
            targetMask = ctx.targetMask,
            obstacleMask = 0
        };
        var dmg = new DamageInfo { damage = D.damage, infection = infection };

        for (int i = 0; i < count; i++)
        {
            if (orbs[i] != null) Destroy(orbs[i]);

            Projectile p = projectileAttack.Shoot(missilePrefab, MissilePos(i, dir), rot, settings, dmg);
            Track(p.gameObject);

            // 반동: 카메라 흔들림 + 쏘는 반대 방향으로 살짝 밀림
            Shake(fireShake, shakeTime);
            if (agent != null) agent.Move(-dir * recoilDistance);

            if (i < count - 1)
                yield return new WaitForSeconds(D.Missile_Interval);
        }
    }

    // i번째 미사일이 나가는 자리 (0: 가운데, 1: 왼쪽, 2: 오른쪽)
    Vector3 MissilePos(int i, Vector3 dir)
    {
        Vector3 right = Vector3.Cross(Vector3.up, dir);
        int side = (i % 2 == 1) ? -(i + 1) / 2 : i / 2;
        return transform.position + Vector3.up * spawnHeight + right * side * sideOffset;
    }

    Vector3 GetDirToTarget(BossContext ctx)
    {
        Vector3 d = ctx.target.position - transform.position;
        d.y = 0f;
        return d.sqrMagnitude > 0.0001f ? d.normalized : transform.forward;
    }
}