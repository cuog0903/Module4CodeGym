using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "NewRangedAttackConfig", menuName = "Configs/RangedAttackConfig")]
public class RangedAttackConfig : AttackConfig
{
    [Header("Ranged Settings")]
    public float projectileSpeed = 10f;
}
