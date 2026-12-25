using System.Collections;
using UnityEngine;

public class MeteorPattern : BossPattern
{
    [SerializeField] private GameObject meteorPrefab;
    [SerializeField] private BurnGround burnGroundPrefab;
    [SerializeField] private Vector3 spawnHight;
    [SerializeField] private float burnground_Damage;
    [SerializeField] private float landHeight = 3.5f;   // 바닥에 닿았을 때 공 중심 높이 (공 반지름, 땅에 안 묻히게)
    readonly private AoeAttack aoeAttack = new AoeAttack();
    [SerializeField] private AudioClip chargingSound;

    [Header("차징")]
    [SerializeField] private GameObject chargePrefab;

    MeteorData D => (MeteorData)data;
    protected override IEnumerator Execute(BossContext ctx)
    {
        //플레이어 위치 고정
        Vector3 targetPos = ctx.target.position;
        Vector3 spawnPos = targetPos + spawnHight;

        // 1. 차징
        ctx.sendAnim(AnimHash.Meteor);
        GameObject charge = null;
        if (chargePrefab != null)
            charge = Track(Instantiate(chargePrefab, spawnPos, Quaternion.identity));
        yield return new WaitForSeconds(D.castTime);
        if (charge != null) Destroy(charge);
        ctx.sendAnim(AnimHash.MeteorDrop);
        SoundManager.Instance.PlaySFX(chargingSound);

        // 2. 같은 자리 바닥에 경고
        HitboxInfo hitboxInfo = new HitboxInfo
        {
             shape = HitboxShape.Sector,
             atk_Type = AttackType.Aoe,
             atk_Range = 10f,
             radius = D.impactRadius,
             angle = 360f
        };
        ctx.telegraph.Show(hitboxInfo, targetPos);
        // 경고가 다 찰 때 메테오가 바닥에 닿도록 내려옴
        GameObject meteor = Track(Instantiate(meteorPrefab, spawnPos, Quaternion.identity));

        float t = 0f;
        while (t < D.warningTime)
        {
            float k = t / D.warningTime;
            ctx.telegraph.SetProgress(k);
            meteor.transform.position = Vector3.Lerp(spawnPos, targetPos + Vector3.up * landHeight, k*k);
            t += Time.deltaTime;
            yield return null;
        }
        ctx.telegraph.Hide();
        Destroy(meteor);

        // 3. 착탄: 데미지 + 불장판
        DamageInfo dmg = new DamageInfo 
        {   
            damage = D.damage,
            damageType = DamageType.Burned 
        };
        aoeAttack.Execute(targetPos, hitboxInfo, dmg, ctx.targetMask);
        SoundManager.Instance.PlaySFX(data.patternSound);

        BurnGroundSettings bgSettings = new BurnGroundSettings
        {
            radius = D.impactRadius,
            lifeTime = D.Burn_Ground_Duration,
            damage = burnground_Damage,
            targetMask = ctx.targetMask,
            damageType = DamageType.Burned
        };
        BurnGround burnGround = Instantiate(burnGroundPrefab, targetPos, Quaternion.identity);
        burnGround.Init(bgSettings);
    }
}
