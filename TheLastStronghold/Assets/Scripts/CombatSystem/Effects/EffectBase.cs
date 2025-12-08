using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
/// <summary>
/// Giữ thông tin từ EffectCfg
/// Chạy theo thời gian: Đếm thời gian và tự hủy khi hết hạn
/// Lắng nghe sự kiện từ RoleEventRouter
/// Áp modifier vào RoleBase
/// Tạo ParticleInstance theo ParticleCfg
/// Báo về RoleBase khi hoàn tất: Để RoleBase xóa khỏi danh sách activeEffects
/// </summary>
public class EffectBase 
{
    public EffectCfg cfg;
    public int level;
    public RoleBase owner;        // ai đang có hiệu ứng này
    public RoleBase source; // ai tạo ra (có thể dùng trong buff/debuff)

    float duration;
    float timeLeft;
    public Action onFinished;
    ParticleInstance[] particles;
   
    public void Init(EffectCfg cfg, RoleBase owner, int level, RoleBase source = null)
    {
        Debug.Log($"Effect started: {cfg.codeName} on {owner.name}");
        this.cfg = cfg;
        this.owner = owner;
        this.level = level;
        this.source = source ?? owner;
        // lấy thời gian theo cấp
        duration = GetDurationByLevel();
        timeLeft = duration;
        // tạo particle nếu có
        CreateParticles();
        // đăng ký sự kiện kích hoạt nếu cần
        RegisterEventTrigger();
    }
    //Lấy thời gian hiệu lực
    float GetDurationByLevel()
    {
        if (cfg.duration == null || cfg.duration.Length == 0)
            return 0;

        int index = Mathf.Clamp(level - 1, 0, cfg.duration.Length - 1);
        return cfg.duration[index];
    }
    //Tick mỗi frame
    public void Tick(float dt)
    {
        if (cfg.activeEvent != EffectActiveEvent.OnUseSkill && duration > 0)
        {
            timeLeft -= dt;
            if (timeLeft <= 0)
            {
                Finish();
                return;
            }
        }
    }
    void Finish()
    {
        // Cleanup particle
        if (particles != null)
            foreach (var p in particles)
                p.Destroy();

        // Gỡ listener khỏi event
        UnregisterEventTrigger();

        // Báo cho RoleBase xoá effect
        onFinished?.Invoke();
    }
    // TẠO PARTICLE

    void CreateParticles()
    {
        if (cfg.particleIds == null) return;

        particles = new ParticleInstance[cfg.particleIds.Length];

        for (int i = 0; i < cfg.particleIds.Length; i++)
        {
            var pCfg = ConfigManagerCombatSystem.GetParticleById(cfg.particleIds[i]);
            ParticleInstance pi = new ParticleInstance();
            pi.Init(pCfg, owner, level);
            particles[i] = pi;
        }
    }
    // ĐĂNG KÝ EVENT TRIGGER
    void RegisterEventTrigger()
    {
        switch (cfg.activeEvent)
        {
            case EffectActiveEvent.OnReceiveDamage:
               // owner.events.OnReceiveDamage += OnReceiveDamage;
                break;

            case EffectActiveEvent.OnSendDamage:
                owner.events.OnSendDamage += OnSendDamage;
                break;

            case EffectActiveEvent.OnNormalAttack:
                owner.events.OnNormalAttack += OnNormalAttack;
                break;

          //  case EffectActiveEvent.OnGotNormalAttack:
                owner.events.OnGotNormalAttack += OnGotNormalAttack;
                break;

            case EffectActiveEvent.OnUseSkill:
                owner.events.OnUseSkill += OnUseSkill;
                break;

            case EffectActiveEvent.OnKillTarget:
                owner.events.OnDeath += OnKillTarget;     // hoặc OnKillTarget tuỳ design
                break;
              
        }
    }
    //Gỡ Event
    void UnregisterEventTrigger()
    {
        switch (cfg.activeEvent)
        {
            case EffectActiveEvent.OnReceiveDamage:
              //  owner.events.OnReceiveDamage -= OnReceiveDamage;
                break;

            case EffectActiveEvent.OnSendDamage:
                owner.events.OnSendDamage -= OnSendDamage;
                break;

            case EffectActiveEvent.OnNormalAttack:
                owner.events.OnNormalAttack -= OnNormalAttack;
                break;

           // case EffectActiveEvent.OnGotNormalAttack:
                owner.events.OnGotNormalAttack -= OnGotNormalAttack;
                break;

            case EffectActiveEvent.OnUseSkill:
                owner.events.OnUseSkill -= OnUseSkill;
                break;

            case EffectActiveEvent.OnKillTarget:
                owner.events.OnDeath -= OnKillTarget;
                break;
        }
    }
    //Các hàm xử lý event


    void OnSendDamage(DamagePacket dmg)
    {
        Activate(dmg);
    }

    void OnNormalAttack(DamagePacket dmg)
    {
        Activate(dmg);
    }

    void OnGotNormalAttack(DamagePacket dmg)
    {
        Activate(dmg);
    }

    void OnUseSkill(SkillBase skill)
    {
        Activate(null);
    }

    void OnKillTarget(RoleBase victim)
    {
        Activate(null);
    }
    //Kick hoạt EFFECT
    void Activate(object evt)
    {
        float value = GetParamByLevel();
        float duration = GetDurationByLevel();
        //owner.modifierSystem.AddModifier(cfg.statType, value, duration);    
    }
    float GetParamByLevel()
    {
        if (cfg.paramsOnLevel == null || cfg.paramsOnLevel.Length == 0)
            return 0;

        int index = Mathf.Clamp(level - 1, 0, cfg.paramsOnLevel.Length - 1);
        return cfg.paramsOnLevel[index];
    }
}
