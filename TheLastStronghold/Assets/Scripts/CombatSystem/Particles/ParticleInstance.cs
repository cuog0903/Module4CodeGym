using UnityEngine;
using System.Collections;

public class ParticleInstance
{
    GameObject instance;
    ParticleCfg cfg;
    RoleBase owner;
    int level;

    float timeLeft;

    Transform bone;

    public void Init(ParticleCfg cfg, RoleBase owner, int level)
    {
        this.cfg = cfg;
        this.owner = owner;
        this.level = level;

        // lấy thời gian sống theo cấp
        timeLeft = GetDurationByLevel();

        // lấy bone theo tên
        bone = FindBone(owner, cfg.boneName);

        // tạo hiệu ứng
        owner.StartCoroutine(SpawnAfterDelay());
    }

    float GetDurationByLevel()
    {
        if (cfg.duration == null || cfg.duration.Length == 0)
            return 0;

        int index = Mathf.Clamp(level - 1, 0, cfg.duration.Length - 1);
        return cfg.duration[index];
    }
    Transform FindBone(RoleBase owner, string boneName)
    {
        if (string.IsNullOrEmpty(boneName))
            return owner.transform;

        Transform[] all = owner.GetComponentsInChildren<Transform>();
        foreach (var t in all)
        {
            if (t.name == boneName)
                return t;
        }

        return owner.transform; // fallback
    }

    IEnumerator SpawnAfterDelay()
    {
        if (cfg.delayTime > 0)
            yield return new WaitForSeconds(cfg.delayTime);

        Spawn();
    }
    void Spawn()
    {
        // Load prefab theo codeName
        GameObject prefab = Resources.Load<GameObject>("Particles/" + cfg.codeName);

        if (prefab == null)
        {
            Debug.LogError("Particle prefab not found: " + cfg.codeName);
            return;
        }

        instance = GameObject.Instantiate(prefab);

        // gắn vào bone
        instance.transform.SetParent(bone, false);

        // đặt vị trí + offset
        instance.transform.localPosition = cfg.offset;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
    }
    public void Tick(float dt)
    {
        if (instance == null) return;

        timeLeft -= dt;
        if (timeLeft <= 0)
            Destroy();
    }
    public void Destroy()
    {
        if (instance != null)
            GameObject.Destroy(instance);

        instance = null;
    }
}
