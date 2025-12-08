using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Thực hiện tạo để xây dựng theo tính năng quản lý exp đê giúp người chơi tăng level
//bổ sung ngày 07/10/2025
[CreateAssetMenu(fileName = "EnemyConfig_", menuName = "Configs/EnemyConfig", order = 2)]
public class EnemyConfig : ScriptableObject
{
    [Header("Unique ID (Bắt buộc)")]
    public string uniqueID;
    [Header("TeamID phân biệt Enemy")]
    public string teamID;

    [Header("Enemy Name")]
    public string enemyName;

    [Header("Stats")]
    public int maxHP;
    public int attack;
    public float attackCooldown;
    [Tooltip("The value should be set between 10 and 20")]
    public float attackRotationSpeed;
    public int defense;
    public float moveSpeed;

    [Header("AI")]
    public float detectionRange;
    public float attackRange;

    [Header("Prefab Reference")]
    public GameObject enemyPrefab;

}