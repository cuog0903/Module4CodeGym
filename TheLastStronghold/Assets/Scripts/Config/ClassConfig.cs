using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "ClassConfig_", menuName = "Configs/ClassConfig", order = 1)]
public class ClassConfig : ScriptableObject
{
    [Header("Unique ID (Bắt buộc)")]
    public string uniqueID;
    [Header("TeamID phân biệt Enemy")]
    public string teamID;

    [Header("Class Name")]
    public string className;

    [Header("Base Stats")]
    public float maxHP;
    public float attack;
    public float defense;
    //Bổ sung phần này để làm tính năng tăng level của Player
    //Ngày thực hiện: 07/10/2025
    [Header("Level và EXP ban đầu")]
    public int startLevel = 1;
    public int startExp = 0;
    public int startExpToNext = 100;
    [Header("Tỷ lệ tăng EXP cần thiết mỗi level(%)")] //Cấp sau cần nhiều exp hơn cấp trước để tăng cấp
    [Range(0f, 5f)]
    public float expRateEachLevel = 1.2f;
}
