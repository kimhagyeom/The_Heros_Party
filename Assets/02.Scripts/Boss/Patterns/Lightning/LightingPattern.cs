using System.Collections;
using System.Data.Common;
using UnityEngine;
using UnityEngine.AI; 

public class LightingPattern : BossPattern
{
    [SerializeField] private GameObject lightingPrefab;
    [SerializeField] private BurnGround burnGroundPrefab;
    readonly private AoeAttack aoeAttack = new AoeAttack();
    LightingData D => (LightingData)data;

    [Header("시트에 없는 값 (임시, 기획 확인)")]
    [SerializeField] private float random_Atk_Radius = 10f;
    [SerializeField] private float lighting_duration = 0.2f;
    [SerializeField] private float burnground_Damage;
    [SerializeField] private int maxPickTries = 10;

    [Header("시전 전 텔레포트")]
    [SerializeField] private TeleportPattern teleport;
    [SerializeField] private Transform mapCenter;
    [SerializeField] private float teleportRadius = 8f;  // 맵 중앙에서 1/3 지점 거리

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
    }

    // 1세트: 플레이어 위치 1번 + 주변 랜덤 위치
    IEnumerator StrikeSet(BossContext ctx)
    {
        // 1. 플레이어 위치를 바닥에 붙여서 기준점으로 (점프·낙하 중이어도 바닥 높이)
        Vector3 basePos = ctx.target.position;
        if (NavMesh.SamplePosition(basePos, out NavMeshHit baseHit, 5f, NavMesh.AllAreas))
            basePos = baseHit.position;

        // 첫 번째 낙뢰: 플레이어 위치(바닥)
        yield return LightingAttack(basePos, ctx);

        for (int i = 0; i < D.random_Strike_Count; i++)
        {
            Vector3 strikePos = basePos;   // 끝까지 못 찾으면 기준점에 떨어짐

            for (int t = 0; t < maxPickTries; t++)
            {
                // 2. 기준점 + 랜덤 오프셋
                Vector2 r = Random.insideUnitCircle * random_Atk_Radius;
                Vector3 randomAtkPos = basePos + new Vector3(r.x, 0f, r.y);

                // 3. 맵 안인지 검사 (거리 작게 → 맵 밖이면 false)
                if (NavMesh.SamplePosition(randomAtkPos, out NavMeshHit hit, 1f, NavMesh.AllAreas))
                {
                    strikePos = hit.position;
                    break;
                }
            }

            yield return LightingAttack(strikePos, ctx);
        }
    }

    protected override void OnStopped()
    {
        if (teleport != null) teleport.Stop();
    }
    
    IEnumerator LightingAttack(Vector3 targetPos, BossContext ctx)
    {
        HitboxInfo hitboxInfo = new HitboxInfo
        {
             shape = HitboxShape.Sector, 
             atk_Type = AttackType.Aoe,
             atk_Range = 10f, 
             radius = D.atk_Radius, 
             angle = 360f 
        };

        ctx.telegraph.Show(hitboxInfo, targetPos);
        yield return new WaitForSeconds(D.warningTime);
        ctx.telegraph.Hide();

        Vector3 effectPos = targetPos + new Vector3(0f, 3f, 0f); // 바닥에 붙지 않게 살짝 띄움
        GameObject lighting = Instantiate(lightingPrefab,effectPos,Quaternion.identity);
        Destroy(lighting, lighting_duration);
        DamageInfo dmg = new DamageInfo { damage = D.damage };
        aoeAttack.Execute(targetPos,hitboxInfo, dmg ,ctx.targetMask);
        BurnGroundSettings bgSettings = new BurnGroundSettings
        {
            radius = D.atk_Radius * 2f,
            lifeTime = D.Burn_Ground_Duration,
            damage = burnground_Damage,
            targetMask = ctx.targetMask
        };
        BurnGround burnGround = Instantiate(burnGroundPrefab, targetPos, Quaternion.identity);
        burnGround.Init(bgSettings);
    }
}
