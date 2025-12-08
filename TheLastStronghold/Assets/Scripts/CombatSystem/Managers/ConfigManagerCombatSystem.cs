using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// - Quản lý toàn bộ dữ liệu cấu hình (role, skill, effect, particle)
/// - Tự động load từ Resources/Configs nếu không có dữ liệu được gán trong inspector.
/// - Ánh xạ codeName -> id (int) để runtime dùng id (nhanh, ít bộ nhớ).
/// - Chuẩn hoá tham chiếu string -> int[] (ví dụ SkillCfg.effectIds)
/// - Kiểm tra tham chiếu (validation)
/// </summary>
public class ConfigManagerCombatSystem : MonoBehaviour
{
    [Header("Nếu muốn, có thể gán trực tiếp các ScriptableObject ở đây; nếu để trống sẽ tự load từ Resources/Configs")]
    public RoleCfg[] roleCfgsInspector;
    public SkillCfg[] skillCfgsInspector;
    public EffectCfg[] effectCfgsInspector;
    public ParticleCfg[] particleCfgsInspector;
    //Dữ  liệu nội bộ (immutable sau khi load)
    //Mảng index theo id
    private static RoleCfg[] _roleById;
    private static SkillCfg[] _skillById;
    private static EffectCfg[] _effectById;
    private static ParticleCfg[] _particleById;
    //Map từ codename qua id để runtime sẽ suer dụng id(nhanh và tốn ít bộ nhwos hơn so với dùng string)
    private static Dictionary<string, int> _roleNameToId;
    private static Dictionary<string, int> _skillNameToId;
    private static Dictionary<string, int> _effectNameToId;
    private static Dictionary<string, int> _particleNameToId;
    private static bool _initialized = false; //trạng thái khởi tạo
    public static ConfigManagerCombatSystem Instance { get; private set; }
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (!_initialized)
            Initialize();
    }
    //Khỏi tạo và load toàn bộ cấu hình
    public static void Initialize()
    {
        if (_initialized) return;
        //tạo các map tạm
        var roleList = new List<RoleCfg>();
        var skillList = new List<SkillCfg>();
        var effectList = new List<EffectCfg>();
        var particleList = new List<ParticleCfg>();
        //Có thể lóa dữ liệu từ inspector nếu có
        var instanceObj = Instance;
        if (instanceObj != null)
        {
            if (instanceObj.roleCfgsInspector != null && instanceObj.roleCfgsInspector.Length > 0)
                roleList.AddRange(instanceObj.roleCfgsInspector);
            if (instanceObj.skillCfgsInspector != null && instanceObj.skillCfgsInspector.Length > 0)
                skillList.AddRange(instanceObj.skillCfgsInspector);
            if (instanceObj.effectCfgsInspector != null && instanceObj.effectCfgsInspector.Length > 0)
                effectList.AddRange(instanceObj.effectCfgsInspector);
            if (instanceObj.particleCfgsInspector != null && instanceObj.particleCfgsInspector.Length > 0)
                particleList.AddRange(instanceObj.particleCfgsInspector);
        }
        //Nếu không kéo vào inspector thì load tù configs
        if (roleList.Count == 0)
        {
            var arr = Resources.LoadAll<RoleCfg>("CombatSystem/Configs");
            if (arr != null && arr.Length > 0) roleList.AddRange(arr);
        }
        if (skillList.Count == 0)
        {
            var arr = Resources.LoadAll<SkillCfg>("CombatSystem/Configs");
            if (arr != null && arr.Length > 0) skillList.AddRange(arr);
        }
        if (effectList.Count == 0)
        {
            var arr = Resources.LoadAll<EffectCfg>("CombatSystem/Configs");
            if (arr != null && arr.Length > 0) effectList.AddRange(arr);
        }
        if (particleList.Count == 0)
        {
            var arr = Resources.LoadAll<ParticleCfg>("CombatSystem/Configs");
            if (arr != null && arr.Length > 0) particleList.AddRange(arr);
        }
        //Build CodeName -> id maps
        _roleNameToId = new Dictionary<string, int>(roleList.Count * 2);
        _skillNameToId = new Dictionary<string, int>(skillList.Count * 2);
        _effectNameToId = new Dictionary<string, int>(effectList.Count * 2);
        _particleNameToId = new Dictionary<string, int>(particleList.Count * 2);
        int nextRoleId = 1;
        foreach (var r in roleList)
        {
            if (r == null) return;
            if (string.IsNullOrEmpty(r.codeName))
            {
                Debug.LogError("[ConfigManagerCombatSystem] RoleCfg thiếu codeName: " + (r.name ?? "unnamed"));
                continue;
            }
            if (_roleNameToId.ContainsKey(r.codeName))
            {
                Debug.LogError("[ConfigManagerCombatSystem] RoleCfg trùng codeName: " + r.codeName);
                continue;
            }
            _roleNameToId[r.codeName] = nextRoleId++;


        }
        int nextSkillId = 1;
        foreach (var s in skillList)
        {
            if (s == null) continue;
            if (string.IsNullOrEmpty(s.codeName))
            {
                Debug.LogError("[ConfigManagerCombatSystem] SkillCfg thiếu codeName: " + (s.name ?? "unnamed"));
                continue;
            }
            if (_skillNameToId.ContainsKey(s.codeName))
            {
                Debug.LogError("[ConfigManagerCombatSystem] SkillCfg trùng codeName: " + s.codeName);
                continue;
            }
            _skillNameToId[s.codeName] = nextSkillId++;
        }
        int nextEffectId = 1;
        foreach (var e in effectList)
        {
            if (e == null) continue;
            if (string.IsNullOrEmpty(e.codeName))
            {
                Debug.LogError("[ConfigManagerCombatSystem] EffectCfg thiếu codeName: " + (e.name ?? "unnamed"));
                continue;
            }
            if (_effectNameToId.ContainsKey(e.codeName))
            {
                Debug.LogError("[ConfigManagerCombatSystem] EffectCfg trùng codeName: " + e.codeName);
                continue;
            }
            _effectNameToId[e.codeName] = nextEffectId++;
        }
        int nextParticleId = 1;
        foreach (var p in particleList)
        {
            if (p == null) continue;
            if (string.IsNullOrEmpty(p.codeName))
            {
                Debug.LogError("[ConfigManagerCombatSystem] ParticleCfg thiếu codeName: " + (p.name ?? "unnamed"));
                continue;
            }
            if (_particleNameToId.ContainsKey(p.codeName))
            {
                Debug.LogError("[ConfigManagerCombatSystem] ParticleCfg trùng codeName: " + p.codeName);
                continue;
            }
            _particleNameToId[p.codeName] = nextParticleId++;
        }
        //Build Arrays index theo id
        _roleById = new RoleCfg[nextRoleId];
        foreach (var r in roleList)
        {
            if (r == null) continue;
            _roleById[_roleNameToId[r.codeName]] = r;
        }
        _skillById = new SkillCfg[nextSkillId];
        foreach (var s in skillList)
        {
            if (s == null) continue;
            _skillById[_skillNameToId[s.codeName]] = s;
        }

        _effectById = new EffectCfg[nextEffectId];
        foreach (var e in effectList)
        {
            if (e == null) continue;
            _effectById[_effectNameToId[e.codeName]] = e;
        }

        _particleById = new ParticleCfg[nextParticleId];
        foreach (var p in particleList)
        {
            if (p == null) continue;
            _particleById[_particleNameToId[p.codeName]] = p;
        }
        //Chuẩn hóa tham chiếu : chuyển mọi string[] reference thành int[] reference
        NormalizeReferences();
        ValidateAll();//kiểm tra tham chiếu
        _initialized = true;
        Debug.Log($"[ConfigManagerCombatSystem] Đã load: roles={_roleById.Length - 1}, skills={_skillById.Length - 1}, effects={_effectById.Length - 1}, particles={_particleById.Length - 1}");
    }
    /// <summary>
    /// Chuyển các tham chiếu dạng codeName (string) trong từng Cfg sang id (int).
    /// Yêu cầu: các lớp RoleCfg, SkillCfg, EffectCfg phải có trường chứa dạng chuỗi gốc (vd listSkillCodeName)
    /// và có trường int[] tương ứng (vd skillIds) để lưu kết quả.
    /// </summary>
    private static void NormalizeReferences()
    {
        //RoleCfg: Chuyển list skill (string) thành skillIds (int)
        if (_roleById != null)
        {
            for (int i = 1; i < _roleById.Length; i++)
            {
                var role = _roleById[i];
                if(role == null) continue;  
                if(role.skills !=  null && role.skills.Count > 0)
                {
                    var ids = new int[role.skills.Count];
                    for(int j = 0; j < role.skills.Count; ++j)
                    {
                        var code = role.skills[j].codeName;
                        if (string.IsNullOrEmpty(code))
                        {
                            ids[j] = 0;
                            Debug.LogError($"[ConfigManagerCombatSystem] Role {role.codeName} có skillCodeName rỗng ở index {j}");
                            continue;
                        }
                        if(!_skillNameToId.TryGetValue(code, out var id))
                        {
                            ids[j] = 0;
                            Debug.LogError($"[ConfigManagerCombatSystem] Role {role.codeName} tham chiếu tới skill không tồn tại: {code}");
                            continue;
                        }
                        ids[j] = id;
                    }
                    role.skillIds = ids;
                }
                else
                {
                    role.skillIds = new int[0];
                }
            }
        }
        //SkillCfg: Chuyển list effect code thành effetIds
        if(_skillById != null)
        {
            for (int i = 1; i < _skillById.Length; ++i)
            {
                var skill = _skillById[i];
                if (skill == null) continue;

                if (skill.effectCfgs != null && skill.effectCfgs.Count > 0)
                {
                    var ids = new int[skill.effectCfgs.Count];
                    for (int j = 0; j < skill.effectCfgs.Count; ++j)
                    {
                        var code = skill.effectCfgs[j].codeName;
                        if (string.IsNullOrEmpty(code))
                        {
                            ids[j] = 0;
                            Debug.LogError($"[ConfigManagerCombatSystem] Skill {skill.codeName} có effectCodeName rỗng ở index {j}");
                            continue;
                        }
                        if (!_effectNameToId.TryGetValue(code, out var id))
                        {
                            ids[j] = 0;
                            Debug.LogError($"[ConfigManagerCombatSystem] Skill {skill.codeName} tham chiếu tới effect không tồn tại: {code}");
                            continue;
                        }
                        ids[j] = id;
                    }
                    skill.effectIds = ids;
                }
                else
                {
                    skill.effectIds = new int[0];
                }
            }
        }
        //EffectCfg: Chuyển particle code thành particleIds (một effect có thể có nhiều particle)
        if (_effectById != null)
        {
            for (int i = 1; i < _effectById.Length; ++i)
            {
                var eff = _effectById[i];
                if (eff == null) continue;

                if (eff.particleCfgs != null && eff.particleCfgs.Count > 0)
                {
                    var ids = new int[eff.particleCfgs.Count];
                    for (int j = 0; j < eff.particleCfgs.Count; ++j)
                    {
                        var code = eff.particleCfgs[j].codeName;
                        if (string.IsNullOrEmpty(code))
                        {
                            ids[j] = 0;
                            Debug.LogError($"[ConfigManagerCombatSystem] Effect {eff.codeName} có particleCodeName rỗng ở index {j}");
                            continue;
                        }
                        if (!_particleNameToId.TryGetValue(code, out var id))
                        {
                            ids[j] = 0;
                            Debug.LogError($"[ConfigManagerCombatSystem] Effect {eff.codeName} tham chiếu tới particle không tồn tại: {code}");
                            continue;
                        }
                        ids[j] = id;
                    }
                    eff.particleIds = ids;
                }
                else
                {
                    eff.particleIds = new int[0];
                }
            }
        }
    }
    /// <summary>
    /// Kiểm tra một lượt các ràng buộc cơ bản (ví dụ skill có effect? effect có particle?). Không quá sâu,
    /// nhưng giúp phát hiện lỗi dữ liệu lớn ngay ở load stage.
    /// </summary>
    private static void ValidateAll()
    {
        //Skill ref đến effect
        if (_skillById != null)
        {
            for (int i = 1; i < _skillById.Length; ++i)
            {
                var s = _skillById[i];
                if (s == null) continue;
                // example: nếu skill cần ít nhất 1 effect thì kiểm tra
                if (s.effectIds == null || s.effectIds.Length == 0)
                {
                    Debug.LogWarning($"[ConfigManagerCombatSystem] Skill {s.codeName} không có effect nào - kiểm tra lại nếu là skill có tác dụng");
                }
            }
        }
        // Effect -> particle
        if (_effectById != null)
        {
            for (int i = 1; i < _effectById.Length; ++i)
            {
                var e = _effectById[i];
                if (e == null) continue;
                // không bắt buộc effect phải có particle, chỉ log info
                if (e.particleIds == null || e.particleIds.Length == 0)
                {                  
                    Debug.Log($"Effect {e.codeName} không có particle.");
                }
            }
        }
    }
    //API truy xuất nhanh bằng id và codeName
    public static RoleCfg GetRoleById(int id) 
    {
        if (!_initialized) Initialize();
        if (_roleById == null || id <= 0 || id >= _roleById.Length) 
            return null;
        return _roleById[id];
    }
    public static RoleCfg GetRoleByCode(string codeName)
    {
        if (!_initialized) Initialize();
        if (string.IsNullOrEmpty(codeName)) return null;
        if (!_roleNameToId.TryGetValue(codeName, out var id)) return null;
        return GetRoleById(id);
    }

    public static SkillCfg GetSkillById(int id)
    {
        if (!_initialized) Initialize();
        if (_skillById == null || id <= 0 || id >= _skillById.Length) return null;
        return _skillById[id];
    }
    public static SkillCfg GetSkillByCode(string codeName)
    {
        if (!_initialized) Initialize();
        if (string.IsNullOrEmpty(codeName)) return null;
        if (!_skillNameToId.TryGetValue(codeName, out var id)) return null;
        return GetSkillById(id);
    }

    public static EffectCfg GetEffectById(int id)
    {
        if (!_initialized) Initialize();
        if (_effectById == null || id <= 0 || id >= _effectById.Length) return null;
        return _effectById[id];
    }
    public static EffectCfg GetEffectByCode(string codeName)
    {
        if (!_initialized) Initialize();
        if (string.IsNullOrEmpty(codeName)) return null;
        if (!_effectNameToId.TryGetValue(codeName, out var id)) return null;
        return GetEffectById(id);
    }

    public static ParticleCfg GetParticleById(int id)
    {
        if (!_initialized) Initialize();
        if (_particleById == null || id <= 0 || id >= _particleById.Length) return null;
        return _particleById[id];
    }
    public static ParticleCfg GetParticleByCode(string codeName)
    {
        if (!_initialized) Initialize();
        if (string.IsNullOrEmpty(codeName)) return null;
        if (!_particleNameToId.TryGetValue(codeName, out var id)) return null;
        return GetParticleById(id);
    }

    // Lấy id từ codeName (dùng khi spawn runtime cần id nhanh)
    public static int GetSkillIdByCode(string codeName)
    {
        if (!_initialized) Initialize();
        if (string.IsNullOrEmpty(codeName)) return 0;
        return _skillNameToId.TryGetValue(codeName, out var id) ? id : 0;
    }
    public static int GetEffectIdByCode(string codeName)
    {
        if (!_initialized) Initialize();
        if (string.IsNullOrEmpty(codeName)) return 0;
        return _effectNameToId.TryGetValue(codeName, out var id) ? id : 0;
    }
    //in ra danh sách tên/các mapping dùng dề debug nếu cần thiết
    public static void DumpSummary()
    {
        if (!_initialized) Initialize();
        Debug.Log($"[ConfigManagerAuto] Roles: {_roleById.Length - 1}, Skills: {_skillById.Length - 1}, Effects: {_effectById.Length - 1}, Particles: {_particleById.Length - 1}");
    }
}
