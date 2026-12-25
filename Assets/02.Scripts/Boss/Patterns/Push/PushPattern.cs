using System.Collections;
using UnityEngine;

public class PushPattern : BossPattern
{
    PushData D => (PushData)data;
    [SerializeField] private Transform pushCenter;

    protected override IEnumerator Execute(BossContext ctx)
    {
        if (!ctx.target.TryGetComponent(out PlayerController player)) yield break;

        ctx.sendAnim(AnimHash.Push);
        SoundManager.Instance.PlaySFX(data.patternSound);
        yield return new WaitForSeconds(D.warningTime);

        // 보스(기준점) → 플레이어 방향 = 가장 가까운 외곽 쪽
        // 기준점이 있으면 기준점, 없으면 보스 위치
        Vector3 center = transform.position;
        if (pushCenter != null) center = pushCenter.position;

        Vector3 dir = ctx.target.position - center;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;

        player.Knockback(dir, D.Push_Distance, D.Push_Speed);
        player.Stun(D.Stun_Duration);

        // 밀려나는 동안 대기
        yield return new WaitForSeconds(D.Push_Speed > 0f ? D.Push_Distance / D.Push_Speed : 0f);
    }
}