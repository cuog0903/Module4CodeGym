using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Cập nhật ngày 20/10
[CreateAssetMenu(fileName = "NewMeleeAttack", menuName = "Configs/MeleeAttackConfig")]
public class MeleeAttackConfig : AttackConfig
{
    [Header("Melee Settings")]
    public Vector3 boxSize = new Vector3(3f, 3f, 2f);
}
