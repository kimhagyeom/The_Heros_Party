using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class IceSpikePattern : BossPattern
{
    [SerializeField] private GameObject[] iceSpikePrefabs;
    [SerializeField] private Projectile iceShardPrefab;
    readonly AoeAttack aoeAttack = new AoeAttack();
    readonly ProjectileAttack projectileAttack = new ProjectileAttack();

    IceSpikeData D => (IceSpikeData)data;

    [Header("파편 정보")]
    [SerializeField] private float spikeLifeTime = 1.4f;
    [SerializeField] private float shardLifeTime = 10f;
     [SerializeField] float shardRadius = 0.3f; // 파편 감지 범위
    [SerializeField] bool shardPierce = false; //파편 관통 여부
    [SerializeField] LayerMask shardObstacleMask; // 파편이 막히는 레이어(비우면 통과) 사용 여부는 추후 기획 필요

    [Header("거리, 각도, 시간")]
    [SerializeField] private float keepDistance = 6f;  // 플레이어와 유지할 거리 D
    [SerializeField] private float stepAngle = 90f;    // 한 번 이동할 때 원을 따라 도는 각도
    [SerializeField] private float moveTimeout = 2f;   // 이 시간 안에 도착 못 하면 그 자리에서 공격

    private NavMeshAgent agent;

    void Start()
    {
        agent = GetComponentInParent<NavMeshAgent>();
    }

    protected override IEnumerator Execute(BossContext ctx)
    {
        // 이동하고 공격을 Spike_Set_Count번 반복 (이동할 때마다 플레이어 위치 다시 계산)
        for (int set = 0; set < D.Spike_Set_Count; set++)
        {
            ctx.sendAnim(AnimHash.Idle);
            yield return MoveAroundPlayer(ctx);
            ctx.sendAnim(AnimHash.IceSpike);
            yield return CastSpikes(ctx);
        }
    }

    // 플레이어 기준 원 위로 걸어서 이동
    IEnumerator MoveAroundPlayer(BossContext ctx)
    {
        if (agent == null) yield break;
        if (!TryPickPoint(ctx.target.position, out Vector3 dest)) yield break;

        agent.isStopped = false;
        agent.SetDestination(dest);

        float t = 0f;
        while (t < moveTimeout)
        {
            if (!agent.pathPending && agent.remainingDistance <= 0.2f) break;
            t += Time.deltaTime;
            yield return null;
        }
        StopAgent();
    }

    // 지금 보스가 있는 각도에서 +stepAngle 안 되면 -stepAngle 위치를 고름
    bool TryPickPoint(Vector3 playerPos, out Vector3 point)
    {
        Vector3 fromPlayer = agent.transform.position - playerPos;
        fromPlayer.y = 0f;
        if (fromPlayer.sqrMagnitude < 0.01f) fromPlayer = Vector3.forward;
        fromPlayer = fromPlayer.normalized * keepDistance;

        float[] angles = { stepAngle, -stepAngle };
        foreach (float angle in angles)
        {
            Vector3 candidate = playerPos + Quaternion.Euler(0f, angle, 0f) * fromPlayer;

            // 맵 밖이나 장애물 위는 NavMesh가 없어서 false
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 0.5f, NavMesh.AllAreas))
            {
                point = hit.position;
                return true;
            }
        }
        point = Vector3.zero;
        return false;
    }

    void StopAgent()
    {
        if (agent == null || !agent.isOnNavMesh) return;
        agent.isStopped = true;
        agent.ResetPath();
    }

    IEnumerator CastSpikes(BossContext ctx)
    {
        float[] radii = {D.S_Spike_Radius, D.M_Spike_Radius, D.L_Spike_Radius};
        List<GameObject> spikes = new List<GameObject>(); // 소·중·대를 대형이 끝날 때 같이 지움
        Vector3 lastPos = Vector3.zero;
        bool lastInside = true;

        Vector3 targetPos = ctx.target.position;
        Vector3 dir = targetPos - transform.position;
        dir.y = 0f;
        Vector3 atkDir = dir.normalized;

        Vector3 atkPos = transform.position;

        for (int i = 0; i < radii.Length; i++)
        {
            float r = radii[i];

            if (i == 0) atkPos += atkDir * radii[i];
            else atkPos += atkDir * (radii[i] * 2f - radii[i - 1]);


            var hitbox = new HitboxInfo { shape = HitboxShape.Sector, atk_Type = AttackType.Aoe,atk_Range = 10f, radius = r, angle = 360f };//atk_Range 수정 필요
            ctx.telegraph.Show(hitbox, atkPos);

            yield return Charge(ctx.telegraph, D.warningTime);

            // 벽 밖 가시는 안 세움 (경고, 데미지는 그대로)
            bool inside = ArenaEffectMask.IsInside(atkPos, 1.5f);
            if (inside)
                spikes.Add(Track(Instantiate(iceSpikePrefabs[i] , atkPos, Quaternion.identity))); // 패턴이 끊기면 같이 삭제
            DamageInfo dmg = new DamageInfo { damage = D.damage };
            aoeAttack.Execute(atkPos, hitbox , dmg, ctx.targetMask);
            SoundManager.Instance.PlaySFX(data.patternSound);
            if (i == radii.Length - 1)
            {
                lastPos = atkPos;
                lastInside = inside;
                ctx.telegraph.Hide();
            }
            else
            {
                yield return new WaitForSeconds(D.Spike_interval);
            }
        }
        yield return new WaitForSeconds(spikeLifeTime); // 대형 가시가 나온 뒤 세 개가 같이 서 있는 시간

        foreach (GameObject s in spikes)
            if (s != null) Destroy(s);
        if (lastInside) SpawnShard(lastPos, ctx); // 대형 가시가 벽 밖이면 파편도 안 쏨
    }

    private void SpawnShard(Vector3 lastPos , BossContext ctx)
    {
        float step = 360f / D.Shard_Count;

        var settings = new ProjectileSettings
        {
            speed = D.Shard_Speed,
            lifeTime = shardLifeTime,
            radius = shardRadius,
            pierce = shardPierce,
            targetMask = ctx.targetMask,
            obstacleMask = shardObstacleMask
        };
        var dmg = new DamageInfo { damage = D.Shard_Damage };
        //var hitbox = new HitboxInfo { shape = HitboxShape.Box, atk_Type = AttackType.Projectile , atk_Range = 10f, width = 4f, length = 4f };//atk_Range 수정 필요

        for(int i = 0; i < D.Shard_Count; i++)
        {
            // ctx.telegraph.Show(hitbox, lastPos);
            float angle = step * i;
            Quaternion rot = Quaternion.Euler(0, angle, 0);

            Projectile p = projectileAttack.Shoot(iceShardPrefab, lastPos, rot, settings, dmg);
        }
    }

    // 이동 중에 패턴이 끊기면 걷던 것도 멈춤
    protected override void OnStopped()
    {
        StopAgent();
    }
}
