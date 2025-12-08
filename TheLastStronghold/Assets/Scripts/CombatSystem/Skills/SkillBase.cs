using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Giữ SkillCfg
///Có cooldown, thời gian niệm (casting), phạm vi…
///Chạy điều kiện kích hoạt (SkillActiveCondition)
///Kích hoạt Effect (EffectCfg)
///Gửi DamagePacket
///Phát event OnUseSkill trong RoleEventRouter
///Tick theo thời gian
/// </summary>
public class SkillBase : MonoBehaviour
{
    public SkillCfg cfg;
    public RoleBase owner;
    public int level;

    private float cooldownRemain = 0f;

   // bool isCasting = false;
    //private bool isPassive =>cfg.castType == SkillCastType.Passive;
    public void Init(SkillCfg cfg, RoleBase owner, int level)
    {
        this.cfg = cfg;
        this.owner = owner;
        this.level = level;

        // đăng ký sự kiện nếu cần
        RegisterEvents();
    }

    bool CheckActiveCondition(RoleBase target)
    {
        Debug.Log($"CheckCondition {cfg.codeName}: {cfg.activeCondition}");
        switch (cfg.activeCondition)
        {
            case SkillActiveCondition.ASAP:
                return true;

            case SkillActiveCondition.HasTargetInRange:
                return target != null && cfg.range >= (Vector3.Distance(owner.transform.position, target.transform.position));
            case SkillActiveCondition.HasAllyOnlyInRange:
                return owner.DetectTargetsInRange(cfg.range).Count == 1;
            case SkillActiveCondition.HasTargetInAttackRange:
                return owner.CurrentTarget != null && Vector3.Distance(owner.transform.position, owner.CurrentTarget.transform.position) <= cfg.range;
            case SkillActiveCondition.OnDead:
                return owner.GetStat(StatType.HP) <= 0;

            case SkillActiveCondition.OnOtherDead:
                return target.GetStat(StatType.HP) <= 0;
            default:
                return false;
        }
    }
    public void Tick(float dt)
    {
        if (cooldownRemain > 0)
        {
            Debug.Log($"Skill {cfg.codeName} cooldown = {cooldownRemain}");
            cooldownRemain -= dt;
            return;
        }

        // Passive & AutoCast
        if (cfg.castType == SkillCastType.Passive ||
            cfg.castType == SkillCastType.AutoCastOnGetHit)
        {
            Debug.Log($"Skill Passive Tick: {cfg.codeName}");
            TryAutoCast();
        }
    }
    private void TryAutoCast()
    {
        if (!IsReady()) return;
        List<RoleBase> targets = owner.DetectTargetsInRange(cfg.range);

        // Nếu không cần target cụ thể (ASAP)
        if (cfg.activeCondition == SkillActiveCondition.ASAP)
        {
            Cast(null);
            return;
        }

        // Nếu cần 1 target bất kỳ
        foreach (var t in targets)
        {
            if (CheckActiveCondition(t))
            {
                Cast(t);
                return;
            }
        }
    }
    public void Cast(RoleBase target)
    {
        if (!IsReady()) return;

        // Áp dụng tất cả effect trong SkillCfg
        foreach (var effCfg in cfg.effectCfgs)
        {
            owner.AddEffect(effCfg, level);
        }

        cooldownRemain = cfg.cooldown;

        // Skill CastType = Active cần animation, damage, etc (nếu muốn)
        if (cfg.castType == SkillCastType.Active && target != null)
        {
            owner.SetCurrentTarget(target);
        }
    }
    private bool IsReady() => cooldownRemain <= 0f;
    void SpawnEffects()
    {
        foreach (int effectId in cfg.effectIds)
        {
            var effCfg = ConfigManagerCombatSystem.GetEffectById(effectId);
            owner.AddEffect(effCfg, level);
        }
    }
    void RegisterEvents()
    {
       
    }
}
