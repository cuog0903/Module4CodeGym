using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Chịu trách nhiệm:
/// + Load stats từ RoleCfg
/// + Chứa danh sách skill runtime
/// + Update state
/// + NHận và gửi damage
/// + phát event
/// + chứa danh sách effect đang chạy
/// </summary>
public class RoleBase : MonoBehaviour
{
    //Cấu hình đối tượng
    public RoleCfg roleCfg; //Config ban đầu
    public int level;//cấp độ hiện tại
    //THong số runtime
    Dictionary<StatType, float> finalStats = new Dictionary<StatType, float>();
    Dictionary<StatType, StatConfigBase> baseStats = new Dictionary<StatType, StatConfigBase>();
    //Skill runtime
    List<SkillBase> skills = new List<SkillBase>();
    //Effect runtime
    List<EffectBase> activeEffects = new List<EffectBase>();
    //Event runtime
    public RoleEventRouter events = new RoleEventRouter();
    // MODIFIER (runtime)
    ModifierSystem modifierSystem = new ModifierSystem();
    public static readonly List<RoleBase> AllRoles = new List<RoleBase>();
    public RoleBase CurrentTarget { get; private set; }
    //Khởi tạo
    private void OnEnable()=>AllRoles.Add(this);
    private void OnDisable()=>AllRoles.Remove(this);

    private void Start()
    {
        var cfg = ConfigManagerCombatSystem.GetRoleByCode(roleCfg.codeName);
        Init(cfg, level);
    }
    public void Init(RoleCfg roleCfg, int level)
    {
        Debug.Log($"[{name}] Init with RoleCfg: {roleCfg.codeName}, level={level}");
        this.roleCfg = roleCfg;
        this.level = level;
        LoadBaseStats();
        LoadSkills();
        RecalculateAllStats();
        Debug.Log($"[{name}] Stats loaded: {finalStats.Count}");
        Debug.Log($"[{name}] Skills loaded: {skills.Count}");
    }
    //Load stat gốc
    void LoadBaseStats()
    {
        baseStats.Clear();

        foreach (var ele in roleCfg.stats.stats)
            baseStats[ele.type] = ele.value;
    }
    //Tạo skill runtime
    void LoadSkills()
    {
        skills.Clear();

        for (int i = 0; i < roleCfg.skillIds.Length; i++)
        {
            int skillId = roleCfg.skillIds[i];
            var skillCfg = ConfigManagerCombatSystem.GetSkillById(skillId);
            var skillInstance = new SkillBase();
            skillInstance.Init(skillCfg, this, roleCfg.skills[i].level);

            skills.Add(skillInstance);
        }
    }
    //TÍnh toán stat cuối
    public void RecalculateAllStats()
    {
        finalStats.Clear();
        Debug.Log($"[{name}] RecalculateAllStats:");

        foreach (var kv in baseStats)
        {
            float value = StatCalculator.Calculate(
                kv.Value.baseValue,
                kv.Value.basePercentValue,
                kv.Value.otherValue,
                kv.Value.allPercentValue
            );

            value = modifierSystem.Apply(kv.Key, value);
            Debug.Log($" - {kv.Key}: {kv.Value}");

            finalStats[kv.Key] = value;
        }
    }
    //Lấy stat cuối
    public float GetStat(StatType type)
    {
        if (finalStats.TryGetValue(type, out float v))
            return v;
        return 0;
    }
    //Nhận damage
    public void ReceiveDamage(DamagePacket dmg)
    {
        Debug.Log($"[{name}] Received damage = {dmg.amount} from {dmg.source.name}");
        events.InvokeOnReceiveDamage(dmg);

        // tính giảm sát thương dựa theo thủ
        float def = GetStat(StatType.Def);
        float finalDamage = StatCalculator.ApplyDefense(dmg.amount, def);
        // TODO: trừ máu, check chết…
        events.InvokeOnGotNormalAttack(dmg);

        Debug.Log($"[{name}] finalDamage={finalDamage}, def={def}");
    }
    //Gửi damage
    public void DealDamage(RoleBase target, float amount)
    {
        SetCurrentTarget(target);
        DamagePacket dmg = new DamagePacket();
        dmg.source = this;
        dmg.target = target;
        dmg.amount = amount;

        events.InvokeOnSendDamage(dmg);
        target.ReceiveDamage(dmg);
    }
    void Update()
    {
        foreach (var s in skills)
            s.Tick(Time.deltaTime);

        modifierSystem.Tick(Time.deltaTime);

        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            activeEffects[i].Tick(Time.deltaTime);
        }
    }
    public void AddEffect(EffectCfg cfg, int level)
    {
        EffectBase eff = new EffectBase();
        eff.Init(cfg, this, level);

        activeEffects.Add(eff);
        eff.onFinished += () => activeEffects.Remove(eff);
        Debug.Log($"AddEffect: {cfg.codeName} level={level} to {name}");
    }
    //Tìm target trong phạm vi
    public List<RoleBase> DetectTargetsInRange(float range)
    {
        List<RoleBase> result = new List<RoleBase>();
            
        foreach (RoleBase target in AllRoles)
        {
            if (target == null) continue;
            float distance = Vector3.Distance(transform.position, target.transform.position);
            if(distance <= range)
            {
                result.Add(target);
            }
        }
        return result;

    }
    public void SetCurrentTarget(RoleBase target)
    {
        CurrentTarget = target;
    }
    public void OnDead()
    {
        foreach (var role in RoleBase.AllRoles)
        {
            if (role.CurrentTarget == this)
                role.SetCurrentTarget(null);
        }
    }
}
