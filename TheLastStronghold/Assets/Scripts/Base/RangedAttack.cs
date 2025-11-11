using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//Logic hoạt động
//Khi ExecuteAttack được gọi ta kiểm tra có prefab và mục tiêu không
//Nếu có thì tạo đạn tại vị trí người bắn
//Gán mục tiêu cho thông số đạn để dạn tự bay đến mục tiêu và xử lý sát thương
public class RangedAttack : AttackBase
{
    public GameObject projectilePrefab;//prefab chứa đói tượng bay (đạn)
    private float lastAttackTime;//Dùng để chwck cooldown

    // Kích thước vùng AOE
    public float aoeRadius = 3f;
    public LayerMask enemyLayer;
    // Constructor nhận AttackConfig
    public RangedAttack(AttackConfig attackConfig) : base(attackConfig) 
    {
        this.projectilePrefab = attackConfig.projectilePrefab;
        this.enemyLayer = attackConfig.enemyLayer;
    }
    public override void ExecuteAttack(UnitBase attacker, UnitBase target)//attacker tấn công target
    {
        //Kiểm tra cooldown
        if (Time.time < lastAttackTime + attackConfig.cooldown)
            return;
        Transform spawnPoint = attacker.AttackPoint != null ? attacker.AttackPoint : attacker.transform;

        // Kiểm tra điều kiện spawn projectile
        if (projectilePrefab != null && target != null) //Khi có prefab đạn và có mục tiêu
        {
            //Kiểm tra khoảng cách
            float distance = Vector3.Distance(attacker.transform.position, target.transform.position);
            if (distance > attackConfig.range)
                return;

            // Tạo đạn tại AttackPoint (nếu có) hoặc vị trí attacker
            var projObj = Object.Instantiate(projectilePrefab, spawnPoint.position, spawnPoint.rotation);
           

            // Gán dữ liệu cho projectile
            Projectile proj = projObj.GetComponent<Projectile>();
            if (proj != null)
            {
                proj.Init(target, attackConfig.damage, attacker);
            }
        }
        else //trường hợp không có target
        {
            Collider[] hits = Physics.OverlapSphere(spawnPoint.position, aoeRadius, enemyLayer);

            foreach (Collider hit in hits)
            {
                UnitBase enemy = hit.GetComponent<UnitBase>();
                if (enemy != null && attacker.IsEnemy(enemy))
                {
                    enemy.TakeDamage(attackConfig.damage, attacker);
                }
            }

            Debug.Log($"{attacker.name} tung skill AOE RangedAttack gây damage trong bán kính {aoeRadius}");
        }
            // Cập nhật thời gian tấn công
            lastAttackTime = Time.time;
    }
    public override void StartAttack(UnitBase attacker)
    {
        Debug.Log($"{attacker.name} bắt đầu tấn công (Ranged)");
    }

    public override void EndAttack(UnitBase attacker)
    {
        Debug.Log($"{attacker.name} kết thúc tấn công (Ranged)");
    }
    // Vẽ vùng AOE trong SceneView
    public void OnDrawGizmosSelected(UnitBase attacker)
    {
        if (attacker?.AttackPoint == null) return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(attacker.AttackPoint.position, aoeRadius);
    }
}
