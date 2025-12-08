using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
// Spawner lắng nghe sự kiện tử vong của kẻ địch và báo hiệu hoàn thành đợt tấn công.
public class WaveSpawner : MonoBehaviour, ISpawner
{
    [Header("Setup")]
    public Transform[] spawnPoints; //Các điểm spawn kẻ địch
    public EnemyPool enemyPool; //Tham chiếu đến EnemyPool để lấy kẻ địch từ pool
    public int maxAliveSimultaneously = 20; //Số lượng kẻ địch tối đa có thể sống cùng lúc

    public event Action<int> onEnemySpawned; //Sự kiện khi kẻ địch được spawn
    public event Action onWaveCompleted; //Sự kiện khi wave hoàn thành

    private Coroutine spawnRoutine;//Tham chiếu đến coroutine spawn
    private int aliveCount = 0; //Số lượng kẻ địch đang sống
    private int totalToSpawn = 0; //Tổng số kẻ địch cần spawn trong wave hiện tại   
    private int spawnedSoFar = 0; //Số kẻ địch đã spawn trong wave hiện tại
    public void StartWave(WavePlan plan)
    {
        StopWave();
        spawnRoutine = StartCoroutine(SpawnRoutine(plan));
    }
    public void StopWave()
    {
        if ((spawnRoutine != null)) //Nếu có coroutine đang chạy
        {
            StopCoroutine(spawnRoutine);//Dừng coroutine
        }
        spawnRoutine = null; //Xóa tham chiếu đến coroutine
    }
    IEnumerator SpawnRoutine(WavePlan plan)
    {
        Queue<int> queue = new Queue<int>();//Hàng đợi kẻ địch cần spawn
        foreach (var enemyType in plan.countsPerType)
        {
            int type = enemyType.Key;
            int count = enemyType.Value;
            for (int i = 0; i < count; i++)
            {
                queue.Enqueue(type);
            }
        }
        totalToSpawn = queue.Count; //Lưu tổng số kẻ địch cần spawn
        spawnedSoFar = 0;//Khởi tạo số kẻ địch đã spawn
        aliveCount = 0;//Khởi tạo số kẻ địch đang sống
        while (queue.Count > 0 || aliveCount > 0)
        {
            while (queue.Count > 0 && aliveCount <maxAliveSimultaneously)
            {
                int type = queue.Dequeue();//Lấy loại kẻ địch từ hàng đợi   
                Spawn(type);//Spawn kẻ địch
                spawnedSoFar++;//Tăng số kẻ địch đã spawn
                yield return new WaitForSeconds(plan.spawnInterval);//Chờ khoảng thời gian spawn
            }
            if (queue.Count == 0)
            {
                yield return new WaitUntil(() => aliveCount == 0);//Chờ đến khi tất cả kẻ địch bị tiêu diệt
            }
            else
            {
                yield return new WaitUntil(() => aliveCount < maxAliveSimultaneously);//Chờ đến khi có thể spawn thêm kẻ địch
            }
        }
        onWaveCompleted?.Invoke();//Gọi sự kiện hoàn thành wave
        spawnRoutine = null;//Xóa tham chiếu đến coroutine
    }
    private void Spawn(int typeIndex)
    {
        Transform spwanPoint  = ChooseSpawnPoint(typeIndex);
        GameObject gameObject = enemyPool.GetObject(typeIndex, spwanPoint.position, spwanPoint.rotation);
        if(gameObject == null)
        {
            Debug.LogWarning($"WaveSpawner: pool returned null for type {typeIndex}");
            return;
        }

        var enemyCtrl = gameObject.GetComponent<EnemyController>();
        if (enemyCtrl != null)
        {
            // optional: pass a groundMask if you want raycast only to certain layers
            LayerMask groundMask = LayerMask.GetMask("Default", "Terrain", "groundMask"); // adjust to your layers
            enemyCtrl.PrepareForSpawn(null, true, groundMask);


        }
        var notifier = gameObject.GetComponent<IDeathNotifier>();
        if (notifier != null)
        {
            notifier.onDeath +=() => OnEnemyDied(gameObject);
        }
        else
        {
            var health = gameObject.GetComponent<EnemyController>();
            if(health != null)
            {
                health.onDeath += () => OnEnemyDied(gameObject);
            }
            else
            {
                Debug.LogWarning("Spawned enemy has no IDeathNotifier or EnemyHealth; spawner won't know when it dies.");
            }
        }
        aliveCount++;//Tăng số kẻ địch đang sống
        onEnemySpawned?.Invoke(typeIndex);//Gọi sự kiện spawn kẻ địch
    }
    private Transform ChooseSpawnPoint(int typeIndex)
    {
        if(spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("WaveSpawner: No spawn points assigned, using spawner's position.");
            return this.transform;
        }
        int index = typeIndex % spawnPoints.Length; //Chọn điểm spawn dựa trên loại kẻ địch
        return spawnPoints[index];
    }
    private void OnEnemyDied(GameObject gameObject)
    {
        aliveCount = Math.Max(0, aliveCount - 1);//Giảm số kẻ địch đang sống
        enemyPool?.Return(gameObject);//Trả kẻ địch về pool
    }
   

}
