using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Gán thanh máu  lên đối tượng khi nó được sinh ra
public class HealthBarSpawner : MonoBehaviour
{
    [SerializeField] private GameObject healthBarPrefab;
    [SerializeField] private Transform attachPoint; // chỗ trên đầu nhân vật

    private HealthComponent health;
    private HealthBar ui;
    private HealthBarFollow follow;

    void Start()
    {
        health = GetComponent<HealthComponent>();
        if (health == null)
        {
            Debug.LogError("HealthBarSpawner: Không tìm thấy HealthComponent trên đối tượng!");
            return;
        }
        var bar = Instantiate(healthBarPrefab);//Tạo thanh máu từ prefab
        if (bar == null)
        {
            Debug.LogError("HealthBarSpawner: Instantiate prefab thất bại!");
            return;
        }
        ui = bar.GetComponent<HealthBar>();
        follow = bar.GetComponent<HealthBarFollow>();
        Debug.Log($"[Spawner] ui = {ui}, follow = {follow}");
        if (follow == null)
        {
            Debug.LogError("HealthBarSpawner: healthBarPrefab is missing HealthBarFollow component!");
            return;
        }

        var target = attachPoint ? attachPoint : transform;
        Debug.Log($"[Spawner] Attach target = {target}");

        follow.Attach(target);

        health.OnHealthChanged += ui.SetHealth;
        health.OnDied += () => Destroy(bar, 0.5f);

        ui.SetHealth(health.Current, health.MaxHealth);
        

    }
}
