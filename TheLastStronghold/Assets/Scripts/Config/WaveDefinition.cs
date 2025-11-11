using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(menuName = "Configs/WaveDefinition", fileName = "Wave_")]
public class WaveDefinition : ScriptableObject
{
    [Header("Enemy spawn counts per type")]
    [Tooltip("Số lượng mỗi loại enemy trong wave này (index 0 = EnemyTypeA, 1 = EnemyTypeB, 2 = EnemyTypeC...)")]
    public int[] enemyCounts; //Số lượng từng loại enemy trong wave

    [Header("Spawn timing")]
    [Tooltip("Thời gian delay giữa mỗi lần spawn enemy (giây)")]
    public float spawnInterval = 0.4f; //Thời gian giữa các lần spawn enemy

    [Tooltip("Độ trễ giữa các đợt spawn nhỏ trong cùng 1 wave (giây) - optional")]
    public float subWaveDelay = 0f;

    [Header("Optional special config")]
    [Tooltip("Nếu là boss wave thì bật flag này")]
    public bool isBossWave = false;

    [Tooltip("Ghi chú hoặc mô tả wave (ví dụ: 'Wave có nhiều quái tầm xa')")]
    [TextArea(2, 4)]
    public string description;

}
