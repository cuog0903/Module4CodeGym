using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Update ngày 20/10
//tách riêng logic và data trong attackconfig, thay thế class tạo AttackBase (tạo đúng loại AttackBase tương ứng với cấu hình AttackConfig)

public static class AttackFactory
{
    // Hàm Tạo đối tượng AttackBase tương ứng với AttackConfig.
    public static AttackBase CreateAttackType(AttackConfig config)
    {
        if (config == null)
        {
            Debug.LogError("AttackFactory: config is null!");
            return null;
        }
        //Nếu AttackType là Custom → dùng Reflection để tạo lớp động
        if (config.type == AttackType.Custom)
        {
            if (string.IsNullOrEmpty(config.attackTypeName))
            {
                Debug.LogError($"AttackFactory:  {config.name} không có tên nào là {config.attackTypeName}");
                return null;
            }
            Type attackType = Type.GetType(config.attackTypeName);
            if (attackType == null)
            {
                Debug.LogError($"AttackFactory: Không tìm thấy class '{config.attackTypeName}");
                return null;
            }
            try
            {
                // Tạo instance runtime, truyền AttackConfig vào constructor
                AttackBase attack = (AttackBase)Activator.CreateInstance(attackType, config);
                return attack;
            }
            catch (Exception e)
            {
                Debug.LogError($"AttackFactory: Lỗi khi tạo instance từ '{config.attackTypeName}': {e.Message}");
                return null;
            }
        }
        //Nếu không phải Custom thì dung enum  cho nhanh gọn nhẹ
        switch (config.type)
        {
            case AttackType.Melee:
                return new MeleeAttack(config as MeleeAttackConfig);

            case AttackType.Ranged:
                return new RangedAttack(config as RangedAttackConfig);

            case AttackType.Magic:
                return new MagicAttack(config as MagicAttackConfig);

            default:
                Debug.LogError($"AttackFactory: AttackType '{config.type}' chưa được hỗ trợ!");
                return null;
        }
    }
}
