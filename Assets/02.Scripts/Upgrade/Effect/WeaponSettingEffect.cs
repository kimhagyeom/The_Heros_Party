using UnityEngine;
[CreateAssetMenu(fileName = "UpgradeEffect", menuName = "Upgrade/ComboStepEffect")]
public class WeaponSettingEffect : UpgradeEffect
{
    public int [] stepPercents;
    public bool removeLastStep;
    public bool hasFevor = false;
    public override void Apply(UpgradeContext ctx)
    {
        int count = Mathf.Min(stepPercents.Length, ctx.weaponData.combo_Step.Length);
        for (int i = 0; i < count; i++)
        {
            if(ctx.weaponData == null) return;
            ctx.weaponData.combo_Step[i].damageRate *= 1f + stepPercents[i] / 100f;
        }
        if(removeLastStep && ctx.weaponData.combo_Step.Length > 1)
            System.Array.Resize(ref ctx.weaponData.combo_Step, ctx.weaponData.combo_Step.Length - 1);

        if(hasFevor)
            ctx.weaponData.hasFevor = true;
    }
}
