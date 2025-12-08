using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(menuName = "GameCombat/Config/RoleCfg")]
public class RoleCfg : ScriptableObject
{
    public string codeName;
    public int level = 1;
    public RoleStats stats;
    public List<SkillInfo> skills = new List<SkillInfo>();
    [HideInInspector]
    public int[] skillIds;
}
