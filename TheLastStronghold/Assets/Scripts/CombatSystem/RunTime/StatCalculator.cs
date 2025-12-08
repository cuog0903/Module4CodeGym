using UnityEngine;
//Pipeline
//TÍnh final stat ->  áp dụng xuyên giáp -> áp dụng giáp ->áp dụng crit -> damage cuối
public static class StatCalculator
{
   



    //TÍnh fianl stat trước khi đưa vào công thức tính damage
    //Logic:
    //Đối tượng sẽ có stat gốc load từ config
    //+ có modifier từ item + buff(%) + buff cộng thẳng + hệ số tăng % theo level + hệ số tăng % theo class + từ các nguồn khác
    //Tất cả pahir được ogm lại thành một stat cuối cùng
    //Nghĩa là hàm này đê tính stat của đói tượng trước khi combat
    //Hàm này có thể áp dung để tính cho : Attack, HP, Defence , Crit, CritDmg, Armor Penetration, move speed....
    public static float Calculate(
        float baseValue,
        float basePercent,
        float otherValue,
        float allPercent)
    {
        // base  +  basePercent%   +  otherValue
        float result = baseValue * (1f + basePercent) + otherValue;
        // áp hệ số cuối
        result *= allPercent;
        return Mathf.Max(0, result);
    }

    //Giám sát thương theo giáp (Physical / Magical)

    //public void OnAddEffectPercent(StatType type, float percentValue)
    //{
    //    allPercent += value;
    //}

    //public void OnAddEffect(StatType type,float value)
    //{
    //    other += value;
    //}

    public static float ApplyDefense(float damage, float defense)
    {
        if (defense <= 0) return damage;
        return damage * (100f / (100f + defense));
    }
    // Tính xuyên giáp
    public static float ApplyArmorPenetration(float defense, float flatPen, float percentPen)
    {
        // xuyên giáp phần trăm TRƯỚC
        float def = defense * (1f - percentPen);
        // xuyên giáp cố định SAU
        def -= flatPen;
        return Mathf.Max(0, def);
    }
    //Tính crit
    public static bool IsCritical(float critChance)
    {
        float r = Random.value;
        return r <= critChance;
    }
    public static float ApplyCritical(float damage, float critMultiplier)
    {
        return damage * critMultiplier;
    }

    //Tính final damage
    public static float CalculateFinalDamage(
        float baseDamage,
        float defense,
        float flatPen,
        float percentPen,
        float critChance,
        float critMultiplier,
        DamageType type,
        out bool isCrit)
    {
        float dmg = baseDamage;
        isCrit = false;     
        // True Damage bỏ qua giáp     
        if (type == DamageType.True)
            return dmg;
       
        // Crit    
        if (IsCritical(critChance))
        {
            dmg = ApplyCritical(dmg, critMultiplier);
            isCrit = true;
        }
        // Xuyên giáp
        float finalDefense = ApplyArmorPenetration(defense, flatPen, percentPen);
        // Giảm damage theo giáp      
        dmg = ApplyDefense(dmg, finalDefense);
        return Mathf.Max(0, dmg);
    }
    
    // Tính damage cơ bản cho đòn thường
    public static float CalculateBasicAttack(RoleBase attacker)
    {
        float atk = attacker.GetStat(StatType.Atk);
        float critChance = attacker.GetStat(StatType.Crit);
        float critDmg = attacker.GetStat(StatType.CritDmg);

        bool isCrit = false;

        return CalculateFinalDamage(
            atk,
            0,
            0,
            0,
            critChance,
            critDmg,
            DamageType.Physical,
            out isCrit
        );
    }
}
