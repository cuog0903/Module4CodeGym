using System.Collections;
using System.Collections.Generic;
using UnityEngine;
//Chịu trách nhiệm quản lý các wave progress trong game và xây dựng WavePla
//Không tạo haowcj khởi tạo các prefab
public class WaveManager : MonoBehaviour
{
    [Header("Data")]
    public WaveDefinition[] predefinedWaves; //Các wave được định nghĩa sẵn trong game
    public bool usePredefinedWaves = false; //Sử dụng các wave định nghĩa sẵn hay không

    [Header("Growth settings (used if not using predefined")]
    public int[] baseCounts = new int[3] { 3, 1, 0 }; //Số lượng cơ bản của từng loại enemy nếu không sử dụng wave định nghĩa sẵn
    public float[] growPerRound = new float[3] { 1.2f, 0.5f, 0.2f }; //Tốc độ tăng trưởng của từng loại enemy theo mỗi round

    [Header("References")]
    public MonoBehaviour spawnerBehaviour;//Tham chiếu đến script spawner để gọi hàm spawn enemy
    ISpawner spawner;//Interface spawner để gọi hàm spawn enemy
    public int currentRound { get; private set; } = 0; //Round hiện tại
    private void Awake()
    {
        if (spawnerBehaviour == null)
        {
            Debug.LogError("Spawner behaviour reference is missing in WaveManager.");
        }
        else
        {
            spawner = spawnerBehaviour as ISpawner;
            if (spawner == null)
            {
                Debug.LogError("Spawner behaviour does not implement ISpawner interface in WaveManager.");
            }
        }
    }
    private void Start()
    {
        StartFistWave(5f);
    }
    private void OnEnable()
    {
        if(spawner != null)
        {
            spawner.onWaveCompleted += OnWaveCompleted;
        }
    }
    private void OnDisable()
    {
        if (spawner != null)
        {
            spawner.onWaveCompleted -= OnWaveCompleted;
        }
    }
    public void StartFistWave(float delay = 0.5f)
    {
        StopAllCoroutines();
        StartCoroutine(DelayedStart(delay));
    }
    IEnumerator DelayedStart(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartNextWave();
    }
    public void StartNextWave()
    {
        currentRound++;
        WavePlan plan = BuildPlanForRound(currentRound);
        Debug.Log($"[WaveManager] Starting round {currentRound} (total spawn: {TotalCount(plan)})");
        spawner?.StartWave(plan);

    }
    private int TotalCount(WavePlan plan)
    {
        int total = 0;
        foreach(var count in plan.countsPerType)
        {
            total += count.Value;
        }
        return total;
    }
    private WavePlan BuildPlanForRound(int round)
    {
        WavePlan plan = new WavePlan(round);
        if ((usePredefinedWaves && predefinedWaves != null && round - 1 < predefinedWaves.Length)) //Kiểm tra nếu sử dụng wave định nghĩa sẵn và round hiện tại có định nghĩa wave
        {
            var def = predefinedWaves[round - 1]; //Lấy định nghĩa wave từ mảng predefinedWaves
            plan.spawnInterval = def.spawnInterval;//Lấy thời gian spawn từ định nghĩa wave
            for (int i = 0; i < def.enemyCounts.Length; i++)
            {
                plan.countsPerType[i] = def.enemyCounts[i];//Lấy số lượng từng loại enemy từ định nghĩa wave
            }
        }
        else
        {
            plan.spawnInterval = 0.4f;//Mặc định thời gian spawn nếu không sử dụng wave định nghĩa sẵn
            int typeCount = Mathf.Max(baseCounts.Length, growPerRound.Length);//Lấy số lượng loại enemy từ baseCounts và growPerRound
            for (int i = 0; i < typeCount; i++)
            {
                int baseCount = (i < baseCounts.Length) ? baseCounts[i] : 0;//Lấy số lượng cơ bản của loại enemy
                float grow = (i < growPerRound.Length) ? growPerRound[i] : 0f;//Lấy tốc độ tăng trưởng của loại enemy
                int count = Mathf.RoundToInt(baseCount + grow * (round - 1));//Tính toán số lượng enemy dựa trên round hiện tại
                plan.countsPerType[i] = Mathf.Max(0, count);//Đảm bảo số lượng không âm
            }
        }
        return plan;
    }
    void OnWaveCompleted()
    {
               Debug.Log($"[WaveManager] Wave {currentRound} completed.");
        StartCoroutine(NextWaveDelayCoroutine(2f)); //Delay 2 giây trước khi bắt đầu wave tiếp theo
    }
    IEnumerator NextWaveDelayCoroutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartNextWave();
    }

}
