using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "NewMagicAttackConfig", menuName = "Configs/MagicAttackConfig")]
public class MagicAttackConfig : AttackConfig
{
    [Header("Magic Settings")]
    public float manaCost = 25f;
    [Header("Projectile")]
    //public GameObject projectilePrefab; // gán prefab ở inspector
    public GameObject impactPrefab;     // Có thể dùng đẻ thêm effect khi va chạm
}
