using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
[System.Serializable]
public class PoolEntry
{
    public GameObject prefab; // Prefab của đối tượng trong pool
    public int initialSize; // Kích thước ban đầu của pool cho loại đối tượng này
    public int maxSize;// Kích thước tối đa của pool cho loại đối tượng này
}

public class EnemyPool : MonoBehaviour
{
    public PoolEntry[] entries; // Mảng các mục pool để cấu hình trong Inspector
    private List<Queue<GameObject>> pools; // Danh sách các hàng đợi đối tượng cho mỗi mục pool
    public RectTransform hpBarContainer;
    private void Awake()
    {
        IntializePools();
    }
    private void IntializePools()
    {
        if (entries == null || entries.Length == 0)
        {
            Debug.LogWarning("[EnemyPool] No pool entries configured (entries is null or empty).");
            pools = new List<Queue<GameObject>>();
            return;
        }
        pools = new List<Queue<GameObject>>(entries.Length);// Khởi tạo danh sách các hàng đợi
        for (int entryIndex = 0; entryIndex < entries.Length; entryIndex++)
        {
            var entry = entries[entryIndex];
            if (entry == null)
            {
                Debug.LogWarning($"[EnemyPool] entries[{entryIndex}] is null. Creating empty queue placeholder.");
                pools.Add(new Queue<GameObject>());
                continue;
            }
            if (entry.prefab == null)
            {
                Debug.LogWarning($"[EnemyPool] entries[{entryIndex}].prefab is null. Skipping prewarm for this entry.");
                pools.Add(new Queue<GameObject>());
                continue;
            }
            Queue<GameObject> objectPool = new Queue<GameObject>();// Tạo hàng đợi mới cho mục pool hiện tại
            int prewarm = Mathf.Max(0, entry.initialSize);// Xác định số lượng đối tượng để khởi tạo trước
            for (int j = 0; j < prewarm; j++)
            {
                GameObject obj = InstantiateNew(entry.prefab, entryIndex);
                obj.SetActive(false);
                objectPool.Enqueue(obj);
            }
            pools.Add(objectPool);
        }
    }
    private GameObject InstantiateNew(GameObject prefab, int typeIndex)
    {
        if (prefab == null)
        {
            Debug.LogError("[EnemyPool] InstantiateNew called with null prefab.");
            return null;
        }
        GameObject obj = Instantiate(prefab, transform);// Tạo một đối tượng mới từ prefab
        HealthBarSpawner hbs = obj.GetComponent<HealthBarSpawner>();
        if (hbs != null)
        {
            hbs.SetHPBarContainer(hpBarContainer);
        }
        var member = obj.GetComponent<PoolMember>();// Kiểm tra và thêm thành phần PoolMember nếu chưa có
        if (member == null)
            member = obj.AddComponent<PoolMember>();
        member.typeIndex = typeIndex;
        obj.SetActive(false);
        return obj;
    }
    public GameObject GetObject(int typeIndex, Vector3 pos, Quaternion rot)
    {
        if (entries == null || typeIndex < 0 || typeIndex >= pools.Count)
        {
            Debug.LogError("Invalid typeIndex requested from pool: " + typeIndex);
            return null;
        }
        var entry = entries[typeIndex];// Lấy mục pool tương ứng
        var pool = (pools != null && typeIndex < pools.Count) ? pools[typeIndex] : null;// Lấy hàng đợi đối tượng tương ứng
        GameObject obj;// Biến để giữ đối tượng được lấy từ pool
        if (pool.Count > 0)
        {
            obj = pool.Dequeue();// Lấy đối tượng từ hàng đợi nếu có sẵn
            obj.transform.SetParent(null);// Tháo đối tượng khỏi pool
        }
        else
        {
            int totalExisting = transform.childCount;// Đếm tổng số đối tượng hiện có trong pool
            if (entry.maxSize > 0 && totalExisting >= entry.maxSize)
            {
                obj = InstantiateNew(entry.prefab, typeIndex);// Tạo đối tượng mới nếu đã đạt đến kích thước tối đa
            }
            else
            {
                obj = InstantiateNew(entry.prefab, typeIndex);// Tạo đối tượng mới từ prefab
            }

        }
        obj.transform.position = pos;// Đặt vị trí và xoay của đối tượng
        obj.transform.rotation = rot;
        obj.SetActive(true);// Kích hoạt đối tượng
        return obj;// Trả về đối tượng đã lấy từ pool
    }
    public void Return(GameObject gameObject)
    {
        if (gameObject == null)
        {
            Debug.LogWarning("Trying to return a null object to the pool.");
            return;
        }
        var member = gameObject.GetComponent<PoolMember>();// Lấy thành phần PoolMember để xác định loại đối tượng
        // Kiểm tra tính hợp lệ của đối tượng trước khi trả về pool
        if (member == null || member.typeIndex < 0 || member.typeIndex >= pools.Count)
        {
            Debug.LogError("Trying to return an object that doesn't belong to any pool.");
            Destroy(gameObject);
            return;
        }

        int idx = member.typeIndex;
        if (pools == null || idx < 0 || idx >= pools.Count)
        {
            Debug.LogError($"[EnemyPool] Trying to return an object that doesn't belong to any pool (typeIndex={idx}). Destroying.");
            Destroy(gameObject);
            return;
        }
        gameObject.SetActive(false);// Vô hiệu hóa đối tượng trước khi trả về pool
        gameObject.transform.SetParent(transform);// Đặt đối tượng trở lại dưới quản lý của pool
        pools[member.typeIndex].Enqueue(gameObject);// Thêm đối tượng trở lại hàng đợi của pool tương ứng
    }

}
