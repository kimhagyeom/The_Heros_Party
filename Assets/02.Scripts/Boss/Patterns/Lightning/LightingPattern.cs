using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class LightingPattern : BossPattern
{
    [SerializeField] private GameObject lightingPrefab;
    [SerializeField] private BurnGround burnGroundPrefab;
    readonly private AoeAttack aoeAttack = new AoeAttack();
    LightingData D => (LightingData)data;

    [Header("공격 수치 조정")]
    [SerializeField] private float random_Atk_Radius = 8f;
    [SerializeField] private float lighting_duration = 0.5f;
    [SerializeField] private float burnground_Damage;
    [SerializeField] private int maxPickTries = 20;

    [Header("시전 전 텔레포트")]
    [SerializeField] private TeleportPattern teleport;
    [SerializeField] private Transform mapCenter;
    [SerializeField] private float teleportRadius = 8f;  // 맵 중앙에서 tr 지점 거리

    [Header("연출")]
    [SerializeField] private float punchTime = 0.08f;    // 번개가 팍 부푸는 시간
    [SerializeField] private float punchScale = 1.4f;    // 번개가 부푸는 크기
    [SerializeField] private float targetShake = 0.4f;   // 플레이어 위치 낙뢰 카메라 흔들림
    [SerializeField] private float randomShake = 0.15f;  // 랜덤 위치 낙뢰 카메라 흔들림
    [SerializeField] private float shakeTime = 0.15f;    // 카메라 흔들림 시간

    protected override IEnumerator Execute(BossContext ctx)
    {
        // 맵 중앙 기준 원 위의 랜덤한 위치로 텔레포트
        if (teleport != null && mapCenter != null)
        {
            float angle = Random.Range(0f, 360f);
            Vector3 pos = mapCenter.position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * teleportRadius;
            if (NavMesh.SamplePosition(pos, out NavMeshHit teleportHit, 2f, NavMesh.AllAreas))
            {
                teleport.OverrideDestiantion = teleportHit.position;
                yield return RunAndWait(teleport, ctx);
            }
        }

        for (int set = 0; set < D.set_Count; set++)
        {
            yield return StrikeSet(ctx);
        }
        // 마지막 낙뢰가 떨어질 때까지 기다림
        yield return new WaitForSeconds(D.warningTime);
    }

    // 1세트: 플레이어 위치 1번 + 주변 랜덤 위치 (서로 안 겹치게)
    IEnumerator StrikeSet(BossContext ctx)
    {
        // 1. 플레이어 위치를 바닥에 붙여서 기준점으로 (점프·낙하 중이어도 바닥 높이)
        Vector3 basePos = ctx.target.position;
        if (NavMesh.SamplePosition(basePos, out NavMeshHit baseHit, 5f, NavMesh.AllAreas))
            basePos = baseHit.position;

        // 2. 이번 세트에 떨어질 위치를 먼저 다 고름
        List<Vector3> points = new List<Vector3>();
        points.Add(basePos);

        for (int i = 0; i < D.random_Strike_Count; i++)
        {
            if (TryPickPoint(basePos, points, out Vector3 point))
                points.Add(point);   // 못 찾으면 그 낙뢰는 생략
        }

        // 3. 같은 간격으로 하나씩 시작 (경고가 겹쳐서 보임)
        for (int i = 0; i < points.Count; i++)
        {
            float shake = i == 0 ? targetShake : randomShake;
            StartCoroutine(LightingAttack(points[i], shake, ctx));
            yield return new WaitForSeconds(D.atk_Interval);
        }
    }

    // 기준점 주변에서 맵 안이고, 이미 고른 위치와 안 겹치는 곳 찾기
    bool TryPickPoint(Vector3 basePos, List<Vector3> picked, out Vector3 point)
    {
        float minGap = D.atk_Radius * 2f;// 이보다 가까우면 원이 겹침

        for (int t = 0; t < maxPickTries; t++)
        {
            Vector2 r = Random.insideUnitCircle * random_Atk_Radius;
            Vector3 candidate = basePos + new Vector3(r.x, 0f, r.y);

            // 맵 밖이면 다시
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1f, NavMesh.AllAreas))
                continue;

            bool tooClose = false;
            foreach (Vector3 p in picked)
            {
                if (Vector3.Distance(hit.position, p) < minGap)
                {
                    tooClose = true;
                    break;
                }
            }
            if (tooClose) continue;

            point = hit.position;
            return true;
        }

        point = basePos;
        return false;
    }

    // 떨어지는 순간 1 → punchScale → 1배로 팍 부풂
    IEnumerator Punch(Transform target)
    {
        Vector3 start = target.localScale;
        float t = 0f;
        while (t < punchTime)
        {
            if (target == null) yield break;

            float s = 1f + Mathf.Sin(t / punchTime * Mathf.PI) * (punchScale - 1f);
            target.localScale = start * s;

            t += Time.deltaTime;
            yield return null;
        }
        if (target != null) target.localScale = start;
    }

    protected override void OnStopped()
    {
        StopAllCoroutines();
        if (teleport != null) teleport.Stop();
    }

    IEnumerator LightingAttack(Vector3 targetPos, float shake, BossContext ctx)
    {
        HitboxInfo hitboxInfo = new HitboxInfo
        {
             shape = HitboxShape.Sector,
             atk_Type = AttackType.Aoe,
             atk_Range = 10f,
             radius = D.atk_Radius,
             angle = 360f
        };
        AttackTelegraph warning = Instantiate(ctx.telegraph);
        Track(warning.gameObject);
        warning.ShowCircleAt(targetPos, D.atk_Radius);

        float t = 0f;
        while (t < D.warningTime)
        {
            warning.SetProgress(t / D.warningTime);// 안쪽이 차오름
            t += Time.deltaTime;
            yield return null;
        }
        Destroy(warning.gameObject);

        Vector3 effectPos = targetPos + new Vector3(0f, 3f, 0f); // 바닥에 붙지 않게 살짝 띄움
        GameObject lighting = Track(Instantiate(lightingPrefab, effectPos, Quaternion.identity));
        Destroy(lighting, lighting_duration);
        StartCoroutine(Punch(lighting.transform));
        Shake(shake, shakeTime);

        DamageInfo dmg = new DamageInfo { damage = D.damage };
        aoeAttack.Execute(targetPos, hitboxInfo, dmg, ctx.targetMask);

        BurnGroundSettings bgSettings = new BurnGroundSettings
        {
            radius = D.atk_Radius,
            lifeTime = D.Burn_Ground_Duration,
            damage = burnground_Damage,
            targetMask = ctx.targetMask
        };
        BurnGround burnGround = Instantiate(burnGroundPrefab, targetPos, Quaternion.identity);
        burnGround.Init(bgSettings);
    }
}
