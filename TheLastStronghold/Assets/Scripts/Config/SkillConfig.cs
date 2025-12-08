using UnityEngine;

[CreateAssetMenu(fileName = "SkillConfig_", menuName = "Configs/SkillConfig", order = 4)]
public class SkillConfig : ScriptableObject
{
    [Header("Unique ID (Bắt buộc)")]
    public string uniqueID;

    [Header("Skill Name")]
    public string skillName;

    [Header("Skill Properties")]
    public int damage;
    public float cooldown;
    public float range;
    public float castTime;

    [Header("Prefab / VFX")]
    public GameObject skillPrefab;
}
