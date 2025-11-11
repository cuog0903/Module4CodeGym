using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Thực hiện tạo để xây dựng theo tính năng quản lý exp đê giúp người chơi tăng level
//bổ sung ngày 07/10/2025
[CreateAssetMenu(fileName = "EnemyConfig", menuName = "Configs/EnemyConfig")]
public class EnemyConfig : ScriptableObject
{
    public string enemyName;
    public int enemyLevel;
    public int enemyDamage;
    public int enemyDefense;
    public int expReward;

}