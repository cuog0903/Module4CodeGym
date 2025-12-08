using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(menuName = "GameCombat/Config/SkillCfg")]
public class SkillCfg : ScriptableObject
{
    public string codeName;
    public float range = 3f;
    public float cooldown;
    public SkillActiveCondition activeCondition = SkillActiveCondition.ASAP;
    public SkillCastType castType = SkillCastType.Active;
    public List<EffectCfg> effectCfgs;
    public float[] paramsOnLevel;
    public int[] levelUp;
    [HideInInspector]
    public int[] effectIds;
}
