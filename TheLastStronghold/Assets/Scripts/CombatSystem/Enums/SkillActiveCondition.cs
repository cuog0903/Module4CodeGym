using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum SkillActiveCondition
{
    ASAP,
    HasTargetInRange,
    HasAllyOnlyInRange,
    HasTargetInAttackRange,
    OnDead,
    OnOtherDead,
    //Một số điều kiện bổ sung có thể thường được sử dụng
    OnHit,                 // khi unit này đánh trúng target
    OnBeHit,               // khi unit này nhận damage
    OnKill,                // khi unit này hạ gục target
    OnCriticalHit,         // khi unit này gây critical
    OnLowHealth,           // máu thấp hơn ngưỡng
    OnHighHealth,          // máu cao hơn ngưỡng
    OnResourceBelow,       // resource (mana/energy) thấp hơn ngưỡng
    OnResourceAbove,       // resource cao hơn ngưỡng
    OnBuffApplied,         // khi một buff cụ thể được áp dụng cho unit
    OnDebuffApplied,       // khi một debuff cụ thể được áp dụng
    OnBuffExpired,         // khi buff kết thúc
    OnDebuffRemoved,       // khi debuff bị remove
    OnStatusChange,        // khi trạng thái (stun/silence/cc) thay đổi
    OnCooldownReady,       // khi skill/ability X hết cooldown
    OnComboCountReached,   // khi combo counter đạt N (chuỗi hit)
    OnChannelComplete,     // khi việc channel/kênh hoá hoàn thành
    OnInterrupt,           // khi hành động hiện tại bị ngắt
    OnEnterArea,           // khi unit/target đi vào vùng (AOE) xác định
    OnExitArea,            // khi rời vùng
    OnEnemyCasting,        // khi kẻ địch bắt đầu cast spell
    OnAllyCasting,         // khi đồng minh bắt đầu cast
    OnParryOrBlock,        // khi parry hoặc block thành công
    OnStagger,             // khi gây trạng thái stagger hoặc target bị stagger
    OnPhaseChange,         // boss/phasenpc thay đổi phase
    OnTimeElapsed,         // sau T giây (timed trigger)
    OnStackReached,        // khi một hiệu ứng tích lũy đạt N stack
    OnResourceFull,        // khi resource đầy
    OnItemUsed,            // khi người chơi dùng item X
    OnWeaponSwitch,        // khi chuyển đổi vũ khí
    OnGrounded,            // khi tiếp đất (dành cho action/trick trên không)
    OnAirborne,            // khi đang ở trạng thái trên không
    OnSpecificEnemyTypeInRange, // target thuộc loại (flying, boss, undead...) trong range
    OnAllyHealthBelow,     // khi đồng minh trong range có HP thấp hơn ngưỡng
    CustomPredicate        // callback do dev định nghĩa (hàm bool custom)
}
