using System.Collections;
using UnityEngine;

public class ShieldPattern : BossPattern
{
    [SerializeField] BossPattern failPattern;
    [SerializeField] private GameObject shieldStartPrefab; // 보호막 켜질 때 잠깐 이펙트
    [SerializeField] private float shieldStartLifeTime = 1.5f;
    [SerializeField] private GameObject shieldOnPrefab;      // 보호막 유지 중
    [SerializeField] private GameObject shieldOffPrefab;   // 보호막 꺼질 때
    [SerializeField] private float shieldOffLifeTime = 1.5f;
    [SerializeField] private Vector3 effectPosOffset = new Vector3(0f, 4.8f, -3f);
    ShieldData D => (ShieldData)data;
    Health health;
    GameObject shieldEffect;
    // 보스컨트롤러가 HP 트리거 확인에 사용
    public float[] HpTriggers => data == null ? new float[0] : new[] { D.trigger_HP1, D.trigger_HP2 };
    protected override IEnumerator Execute(BossContext ctx)
    {
        health = ctx.bossHealth;
        ctx.sendAnim(AnimHash.Shield);
        SoundManager.Instance.PlaySFX(data.patternSound);

        // 보호막 켜기
        health.SetShield(D.activation_Count);
        // 켜지는 이펙트 한 번 재생 후 삭제
        if (shieldStartPrefab != null)
        {
            GameObject startEffect = Instantiate(shieldStartPrefab, transform);
            startEffect.transform.localPosition = effectPosOffset;
            Destroy(startEffect, shieldStartLifeTime);
        }
        shieldEffect = Instantiate(shieldOnPrefab, transform);
        shieldEffect.transform.localPosition = effectPosOffset;

        // 제한시간 동안 기다리기 (깨지면 바로 빠져나옴)
        float elapsed = 0f;
        while (elapsed < D.shield_Duration)
        {
            if (!health.IsShielded && D.End_On_Break)
            {
                ClearShieldEffect();
                break;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }
        // 시간 종료로 빠져나온 경우까지 정리
        ClearShieldEffect();
        
        if (!health.IsShielded)
        {
            // 성공 → 패턴이 끝난 뒤 컨트롤러가 기절 + 취약 처리
            ctx.requestStun?.Invoke(D.Break_Stun_Duration, D.Vulnerable_Multiplier);

            // health.SetDamageMultiplier(D.Vulnerable_Multiplier);
            // //기절
            // yield return new WaitForSeconds(D.Break_Stun_Duration);
            // health.SetDamageMultiplier(1f);
        }
        else
        {
            // 실패 → 보호막 끄고, 무적, 다음 패턴으로 메테오 예약
            health.SetShield(0f);
            health.AddInvincible(D.Fail_Invincible_Duration);
            ctx.queuePattern?.Invoke(failPattern);
        }
    }
    protected override void OnStopped()
    {
        // 패턴이 중간에 끊겨도 이펙트는 정리 (health 체크보다 먼저)
        ClearShieldEffect();
        
        if (health == null) return;
        health.SetShield(0f);
    }
    
    void ClearShieldEffect()
    {
        if (shieldEffect != null)
        {
            Destroy(shieldEffect);
            shieldEffect = null;

            // 꺼지는 이펙트 한 번 재생 후 삭제
            if (shieldOffPrefab != null)
            {
                GameObject offEffect = Instantiate(shieldOffPrefab, transform);
                offEffect.transform.localPosition = effectPosOffset;
                Destroy(offEffect, shieldOffLifeTime);
            }
        }
    }
}
