using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DamagePacket 
{
    //Ai t?o ra sát th??ng
    public RoleBase source;
    //ai nh?n sát th??ng
    public RoleBase target;
    //S? sát th??ng g?c (ch?a tính ??n các ?nh h??ng khác)
    public float amount;
    //Lo?i sát th??ng
    public DamageType damageType;
    public bool isCritical;
    public float critMultiplier;
    //Skill nào gây ra dát th??ng
    public SkillBase skillSource;

}
