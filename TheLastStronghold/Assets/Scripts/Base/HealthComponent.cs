using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HealthComponent : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 100;
    [SerializeField] private float currentHealth = 100f;
    public float Current => currentHealth;
    public float MaxHealth
    {
        get => maxHealth;
      
    }
    public bool IsDead => currentHealth <= 0;
    //tạo event phát đi khi máu thay đổi (UI health bar có thể sử dụng để thay đổi)
    public event Action<float, float> OnHealthChanged;
    // sự kiện phát khi chết
    public event Action OnDied;
    //gán máu ban đầu
    public void SetHealth(float value)
    {
        maxHealth = value;
        currentHealth = value;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
    //Cập nhật máu hiện tại (khi bị tấn công mất máu hoặc khi sử dụng bình hồi máu)
    public void UpdateHealth(float value)
    {
        currentHealth = Mathf.Clamp(value, 0, maxHealth); //Giới hạn giá trị của value nằm trong khaongr từ 0 đến maxHealth
                                                          //Nếu value < 0 thì currentHealth = 0;
                                                          //Nếu value > maxHealth thì currentHealth = maxHealth;
                                                          //ngược lại thì currentHealth = value;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
   
        if (currentHealth <= 0)
        {
            OnDied?.Invoke();
        }
    }
    //Nhận sát thương
    public void TakeDamage(float amount)
    {
        if (IsDead) return; // đã chết thì bỏ qua thôi ko nhận sát thương nữa
        UpdateHealth(currentHealth - amount);
    }
    //Hồi máu (khi User sử  dụng bình hòi máu)
    public void Heal(float amount)
    {
        if (IsDead) return;//Chết rồi thì thôi không hồi máu nữa
        UpdateHealth(currentHealth + amount);
    }

    /*
     * inheriatance
     * stattype , Function to calculate damage:
     * damage = baseDamage + flatBonus ) * (1 + additivePercent) * (isCritical ? criticalMultiplier : 1) * variance * (1 - reductionFromArmor) * (1 + multiplicativePercent)
     */
}
