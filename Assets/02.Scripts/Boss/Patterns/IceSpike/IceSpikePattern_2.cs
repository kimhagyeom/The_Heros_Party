using System.Collections;
using UnityEngine;

public class IceSpikePattern_2 : BossPattern
{
    [SerializeField] private TeleportPattern teleportPattern;
    [SerializeField] private GameObject iceSpikePrefab;

    IceSpikeData D => (IceSpikeData)data;

    [Header("수치 조정")]
    [SerializeField] private float spikeLifeTime = 0.5f;
    [SerializeField] private int innerSpikeCount = 6;    // 1타 원 둘레 가시 수
    [SerializeField] private int outerSpikeCount = 14;   // 2타 원 둘레 가시 수
    [SerializeField] private float ringSpikeScale = 0.7f; // 둘레 가시 크기
    [SerializeField] private float followTime = 1f;       // 1타 원이 플레이어를 따라가며 차징하는 시간
    [SerializeField] private float followRatio = 0.5f;    // 차징이 이 비율만큼 찰 때까지만 따라감

    [Header("연출")]
    [SerializeField] private float popTime = 0.1f;        // 가시가 튀어나오는 시간
    [SerializeField] private float shake1 = 0.3f;         // 1타 카메라 흔들림 세기
    [SerializeField] private float shake2 = 0.6f;         // 2타 카메라 흔들림 세기
    [SerializeField] private float shakeTime = 0.2f;      // 카메라 흔들림 시간

    protected override IEnumerator Execute(BossContext ctx)
    {
        Vector3 center = ctx.target.position;
        float inner = D.S_Spike_Radius;
        float outer = D.L_Spike_Radius;
        DamageInfo dmg = new DamageInfo { damage = D.damage };

        ctx.sendAnim(AnimHash.IceSpike2);
        // 1타 경고: 플레이어를 따라다니면서 차오름 (반 차오를때까지)
        float t = 0f;
        while (t < followTime)
        {
            if (t < followTime * followRatio)
                center = ctx.target.position;

            ctx.telegraph.ShowCircleAt(center, inner);
            ctx.telegraph.SetProgress(t / followTime);
            t += Time.deltaTime;
            yield return null;
        }
        // 차징이 끝난 자리로 순간이동
        //경고 표시가 보스 자식이라 보스가 이동하면 같이 끌려가서 매 프레임 다시 고정
        if (teleportPattern != null)
        {
            teleportPattern.OverrideDestiantion = center;
            teleportPattern.OverrideAppearDelay = 0f;
            teleportPattern.Run(ctx, null);
            while (teleportPattern.IsRunning)
            {
                ctx.telegraph.ShowCircleAt(center, inner);
                ctx.telegraph.SetProgress(1f);
                yield return null;
            }
        }

        // 1타: 작은 원 (나타나자마자)
        ctx.sendAnim(AnimHash.IceSpike2Hit);
        ctx.telegraph.Hide();
        SpawnRing(center, inner, innerSpikeCount);
        HitArea(center, 0f, inner, dmg, ctx);
        Shake(shake1, shakeTime);
        SoundManager.Instance.PlaySFX(data.patternSound);

        yield return new WaitForSeconds(D.Spike_interval);

        // 2타 경고: 큰원 - 작은원 안쪽 원에서 바깥으로 차오름
        t = 0f;
        while (t < D.warningTime)
        {
            ctx.telegraph.ShowRingAt(center, inner, outer, t / D.warningTime);
            t += Time.deltaTime;
            yield return null;
        }
        ctx.telegraph.Hide();

        // 2타: 공격
        SpawnRing(center, outer, outerSpikeCount);
        HitArea(center, inner, outer, dmg, ctx);
        Shake(shake2, shakeTime);
        SoundManager.Instance.PlaySFX(data.patternSound);

        yield return new WaitForSeconds(spikeLifeTime);
    }

    // 원 둘레에 가시를 같은 간격으로 세움 (크기 기울기는 조금씩 다르게)
    void SpawnRing(Vector3 center, float radius, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, 360f / count * i, 0f) * Vector3.forward;
            Quaternion tilt = Quaternion.Euler(0f, 0f, Random.Range(-12f, 12f));
            Vector3 pos = center + dir * radius;
            if (!ArenaEffectMask.IsInside(pos, 1.5f)) continue; // 벽 밖 가시는 안 세움
            GameObject spike = Instantiate(iceSpikePrefab, pos, tilt);

            float size = ringSpikeScale * Random.Range(0.85f, 1.15f);
            StartCoroutine(Pop(spike.transform, Vector3.one * size, popTime));
            Destroy(spike, spikeLifeTime);
        }
    }

    // inner ~ outer 사이에 있는 대상에게 데미지
    void HitArea(Vector3 center, float inner, float outer, DamageInfo dmg, BossContext ctx)
    {
        foreach (IDamageable target in HitDetector.CheckSectorAoe(center, outer, 360f, ctx.targetMask))
        {
            Vector3 diff = target.transform.position - center;
            diff.y = 0f;
            if (diff.magnitude < inner) continue;//안쪽

            DamageInfo hit = dmg;
            hit.hitDirection = diff.normalized;
            target.TakeDamage(hit);
        }
    }

    protected override void OnStopped()
    {
        if (teleportPattern != null) teleportPattern.Stop();
    }
}
