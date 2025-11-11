using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Đóng vai trò làm khung cho các kiểu tấn công khác nhau: MeleeAttack, RangedAttack, MagicAttack...là những lớp con sẽ định nghĩa cách tấn công cụ thể
public abstract class AttackBase : IAttackBehavior
{
    protected AttackConfig attackConfig;   
    //attack base has a attack config 
    //Contructor
    public AttackBase (AttackConfig attackConfig)
    {
        this.attackConfig = attackConfig;
    }
    public abstract void ExecuteAttack(UnitBase attacker, UnitBase target);
    public float GetRange() => attackConfig.range;
    public float GetDamage() =>attackConfig.damage;
    public float GetCooldown() =>attackConfig.cooldown;
    //phục vụ thay vũ khí khi game đang chạy (Setter để thay đổi config khi cần)
    void SetAttackConfig(AttackConfig attackConfig)
    {
        this.attackConfig = attackConfig;
    }
    //Phục vụ animation Event haowcj state machine trong Animator
    public virtual void StartAttack(UnitBase attacker) { } //Gọi khi animation bắt đầu (chuẩn bị tấn công)
    public virtual void EndAttack(UnitBase attacker) { }//Gọi khi animation kết thúc (Đưa nhân vật về idle)

}
