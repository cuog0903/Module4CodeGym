using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoleEventRouter 
{
    //Khai báo sự kiện
    public event Action<DamagePacket> OnReceiveDamage;
    public event Action<DamagePacket> OnSendDamage;
    public event Action<DamagePacket> OnNormalAttack;
    public event Action<DamagePacket> OnGotNormalAttack;
    public event Action<RoleBase> OnDeath;
    public event Action<SkillBase> OnUseSkill;
    //Gọi sự kiện (do class RoleBase gọi)
    //Khi nhận sát thương
    public void InvokeOnReceiveDamage(DamagePacket dmg)
    => OnReceiveDamage?.Invoke(dmg);
    //Khi tấn công
    public void InvokeOnSendDamage(DamagePacket dmg)
        => OnSendDamage?.Invoke(dmg);
  
    public void InvokeOnNormalAttack(DamagePacket dmg)
        => OnNormalAttack?.Invoke(dmg);

    public void InvokeOnGotNormalAttack(DamagePacket dmg)
        => OnGotNormalAttack?.Invoke(dmg);

    public void InvokeOnDeath(RoleBase role)
        => OnDeath?.Invoke(role);
    //Khi dùng skill
    public void InvokeOnUseSkill(SkillBase skill)
        => OnUseSkill?.Invoke(skill);
}
