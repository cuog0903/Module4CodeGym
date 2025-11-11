using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AttackComponent : MonoBehaviour
{
    public AttackBase attackBehavior;// xác định kiểu tấn công
    private UnitBase unitBase;
    private void Awake()
    {
        unitBase = GetComponent<UnitBase>();
    }
    //GỌi khi muốn tấn công một mục tiêu cụ thể
    public void PerformAttack(UnitBase target)

    {
        if (attackBehavior == null || unitBase == null) return;

        if (target != null && unitBase.IsEnemy(target))//Với mục tiêu có Implement IAttackable, dựa trên teamID trong UnitBase để tránh tấn công phe mình
        {
            attackBehavior.ExecuteAttack(unitBase, target);
        }
    }
    //Tạo chuỗi vòng đời của một đòn tấn công

    // Gọi khi animation bắt đầu (StartAttack event).
    
    public void StartAttack(UnitBase attacker)
    {
        if (attackBehavior == null) return;
        attackBehavior.StartAttack(attacker);
    }

    
    // Gọi tại frame ra đòn (ExecuteAttack event).
    // Nếu có target → target-based, nếu không → area-based (OverlapBox).
   
    public void ExecuteAttack(UnitBase attacker, UnitBase target = null)
    {
        if (attackBehavior == null) return;
        attackBehavior.ExecuteAttack(attacker, target);
    }
    
    // Gọi khi animation kết thúc (EndAttack event).
    
    public void EndAttack(UnitBase attacker)
    {
        if (attackBehavior == null) return;
        attackBehavior.EndAttack(attacker);
    }
    // Cho phép đổi hành vi tấn công trong runtime (ví dụ thay vũ khí).
    public void SetAttackBehavior(AttackBase newBehavior)
    {
        attackBehavior = newBehavior;
    }
}
