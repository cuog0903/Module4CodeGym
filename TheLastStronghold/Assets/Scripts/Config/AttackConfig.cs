using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public enum AttackType { Melee, Ranged, Magic, Custom }
[CreateAssetMenu(fileName = "NewAttackConfig", menuName = "Configs/AttackConfig")]
//Cập nhật ngày 20-10:
//Tách Factory sang class mới: tách riêng data va logic

public abstract  class AttackConfig : ScriptableObject
{
    [Header("General Settings")]
    public AttackType type = AttackType.Melee;//Sử dụng với game nhỏ có 1 số loại attack cố định được liệt kê qua enum
    public string attackTypeName; //Chỉ dùng khi type là Custom mà thôi
    [Header("Attack Stats")]
    public float damage = 100f;
    public float range = 1f;
    public float cooldown = 1f;
    [Header("Projectile (For Ranged or Magic)")]
    public GameObject projectilePrefab;//Dùng cho RangedAttack
    public LayerMask enemyLayer;


    // Factory method: mỗi config biết cách tạo AttackBase tương ứng
   // public abstract AttackBase CreateAttackBehavior();
}
