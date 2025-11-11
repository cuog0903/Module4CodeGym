using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class MeleeAttack : AttackBase //todo
{
    private float lastAttackTime;
    private List<Collider> hitEnemies = new List<Collider>();
    private MeleeAttackConfig meleeConfig;
    public Vector3 boxSize;
    public LayerMask enemyLayer;
    public MeleeAttack(MeleeAttackConfig attackConfig) : base(attackConfig) 
    {
        meleeConfig = attackConfig;
        boxSize = attackConfig.boxSize;
        enemyLayer = attackConfig.enemyLayer;
    }
    public override void ExecuteAttack(UnitBase attacker, UnitBase target)
    {
        
        //Kiểm tra cooldown
        if (Time.time < lastAttackTime + attackConfig.cooldown)
            return;
        //Nếu có target cụ thể
        if (target != null)
        {
            //Kiểm tra khoảng cách
            float distance = Vector3.Distance(attacker.transform.position, target.transform.position);
            if (distance > attackConfig.range)
                return;
            //gây dame
            target.TakeDamage(attackConfig.damage, attacker);

        }
        else
        {
            
            //Nếu không có target, chuyển sang quét vùng
            Transform attackPoint = attacker.AttackPoint;
                if (attackPoint == null) return;
                Collider[] hits = Physics.OverlapBox(
                    attackPoint.position,
                    boxSize / 2f,
                    attackPoint.rotation,
                    enemyLayer
                    );
            Debug.Log("Hits count = " + hits.Length);
            foreach (var hit in hits)
            {
                if (!hitEnemies.Contains(hit))
                {
                    Debug.Log("CHeck gọi vào chỗ này chưa");
                    Debug.Log($"Hit object: {hit.name}, Layer: {LayerMask.LayerToName(hit.gameObject.layer)}");
                    Debug.Log($"EnemyLayer mask (value): {enemyLayer.value}");
                    hitEnemies.Add(hit);
                    
                    hit.GetComponentInParent<UnitBase>()?.TakeDamage(attackConfig.damage, attacker);
                }
            }
        }

        //Cập nhật thời gian tấn công
        lastAttackTime = Time.time;
    }
    public override void StartAttack(UnitBase attacker)
    {
        hitEnemies.Clear();
        //Debug.Log($"{attacker.name} bắt đầu tấn công (Melee)");
    }

    public override void EndAttack(UnitBase attacker)
    {
        Debug.Log($"{attacker.name} kết thúc tấn công (Melee)");
    }

 

}
