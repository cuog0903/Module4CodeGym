using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using System.Security.Cryptography;

public abstract class UnitBase : MonoBehaviour, IAttackable
{
    [Header("Unit Infomation")]
    //public UnitStats stats; //tham chiếu đến cấu hình UnitStats
    public string teamID; //Phan biet Player, Enemy, Trap (xác định phe, tránh đấm nhầm đồng minh)
    public string unitName; //Tên đơn vị

    [Header("Config")]
    [Tooltip("Assign a per-unit ScriptableObject config(EnemyConfig, PlayerConfig, StoneConfig, ...).)")]
    public ScriptableObject unitConfig; //Tham chiếu đến cấu hình cụ thể của từng loại Unit (EnemyConfig, PlayerConfig, StoneConfig,...)



    protected bool isDead;
    public bool IsDead => isDead; //Kiểm tra trạng thái đã chết hay chưa

    [Header("Combat Components")] //composition over inheritance
    private HealthComponent health; //Tham chiếu tới Component chuyên sử lý máu, gắn vào các Unit kế thừa UnitBase
    private AttackComponent attackComponent; //tham chiếu tói component chuyên xử lý tấn công, gắn vào các unit kế thùa UnitBase
    public Transform AttackPoint;//Điểm phát ra đòn đánh, (có thể được gắn trên tay hoặc vũ khí của player sử dụng MeleeAttack)


    //Event System
    //Observer pattern – giúp tách logic xử lý UI, AI, hiệu ứng ra khỏi code combat.
    public event Action<UnitBase> OnTakeDamage; //Sự kiện phát đi khi unit nhận sát thương các UI, AI, hiệu ứng có thể đăng ký lắng nghe
    public event Action<UnitBase, float, float> OnHealthChanged; //Sự kiện phát đi khi máu thay đổi
    public event Action<UnitBase> OnDeath;

    //Lấy config class bao gồm stats, anim...


    protected virtual void Awake()
    {
        health = GetComponent<HealthComponent>();
        attackComponent = GetComponent<AttackComponent>();     
        //Đảm bảo HealthComponent tồn tại, Max/current health được thiết lập đúng
        if (health != null)
        {
            try
            {
                health.SetHealth(health.MaxHealth);
                health.OnHealthChanged += NotifyHealthChanged; //Đăng ký lắng nghe sự kiện thay đổi máu từ HealthComponent
               
            }
            catch (Exception e)
            {
                Debug.LogError($"Lỗi khi thiết lập HealthComponent cho {name}: {e.Message}");
            }
        }

    }
    
    
    bool IAttackable.isDead => isDead;

    //Logic nhận sát thương
    //Logic: Nếu đã chết thì thôi ko đánh
    //Nếu chưa chết: đánh trừ máu->cập nhậ thanh máu-> phát event-> khi máu <=0 thì dọi Die();
    public virtual void TakeDamage(float amount, UnitBase attacker) //Xử lý khi nhận sát thương
    {
        if (isDead) return;

        Debug.Log($"{name} nhận sát thương {amount} từ {attacker.name}: Log ngày 13");
        health.TakeDamage(amount);//để giảm máu
        OnTakeDamage?.Invoke(this); //Phát sự kiện UI, AI, Hiệu ứng
        //Kiểm tra chết
        if (health != null && health.Current <= 0)
            Die();
    }
    
    public virtual void NotifyHealthChanged(float current, float max)
    {
        OnTakeDamage?.Invoke(this);
    }
    public HealthComponent GetHealthComponent() => health; //Cho phép truy cập health từ bên ngoài
    //Đánh dấu Unit bị chết, cho phép class con có thể override lại để thêm hành vi (animation chết, rơi đồ...)
    protected virtual void Die()
    {
        isDead = true;//đánh dấu đã chết
        OnDeath?.Invoke(this);//Phát event để các hệ thống đăng ký nhận event biết
    }
    //GỌi sang AttackComponent để xử lý logic attack
    public virtual void Attack(UnitBase target)
    {
        if (!isDead && attackComponent != null)
        {
            attackComponent.PerformAttack(target);
        }
    }
    //Kiểm tra xem mục tiêu có phải kẻ địch hay không
    public bool IsEnemy(UnitBase other) => other != null && other.teamID != teamID;
    // Gọi khi animation bắt đầu (StartAttack event)
    public void StartAttack()
    {
        attackComponent?.StartAttack(this);
    }
    // Gọi tại frame tấn công trong animation (ExecuteAttack event)
    public void ExecuteAttack(UnitBase target = null)
    {
        attackComponent?.ExecuteAttack(this, target);
    }

    // Gọi khi animation kết thúc (EndAttack event)
    public void EndAttack()
    {
        attackComponent?.EndAttack(this);
    }

}
