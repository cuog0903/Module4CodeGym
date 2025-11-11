using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Bổ sung class PlayerStats để thực hiện tính năng tăng level cho Player khi đủ exp
//Ngày thực hiện: 07/10/2025
public class PlayerStats : MonoBehaviour
{
    //Thử dùng Singleton chỗ này xem sao
    private static PlayerStats _instance;
    public static PlayerStats Instance => _instance;
  

    [Header("Cấu hình exp và level")]
    [SerializeField] private StatConfigBase configBase;
    private int level;
    private int currentExp;
    private int expToNextLevel;
    public int Level => level;
    public int CurrentExp => currentExp;
    public int ExpToNext => expToNextLevel;
    //Sự kiện thông báo cho UI khi lên level
    public event Action<int> OnLevelChanged;
    private void Awake()
    {
        if(_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        LoadConfigData();
    }
    private void LoadConfigData()
    {
        if(configBase == null)
        {
            Debug.Log("Chưa có StatConfigBase");
            return;
        }
        level = configBase.startLevel;
        currentExp = configBase.startExp;
        expToNextLevel = configBase.startExpToNext;
        //Gửi tín hiệu ban đầu cho UI
        OnLevelChanged?.Invoke(level);
    }
    //Thêm exp
    public void AddExp(int amount)
    {
        currentExp += amount;
        Debug.Log($"Nhận được: {amount}. Exp hiện tại: {currentExp} / {expToNextLevel}");
        CheckLevelUp();

    }
    private void CheckLevelUp()
    {
        while (currentExp >= expToNextLevel)
        {
            currentExp -= expToNextLevel;
            LevelUp();
        }
    }
    private void LevelUp()
    {
        level++;
        expToNextLevel = Mathf.RoundToInt(expToNextLevel * configBase.expRateEachLevel);
        Debug.Log($"Lên cấp {level}! Bạn cần thêm {expToNextLevel} EXP để lên cấp tiếp theo" );
        //Gửi sự kieejnj cho UI khi  Player lên level
        OnLevelChanged?.Invoke(level);
    }


}
