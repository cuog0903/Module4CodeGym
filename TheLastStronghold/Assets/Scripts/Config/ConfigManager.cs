using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
//Tự động load toàn bộ file ClassConfig từ thư mục ...
//Sau đó lưu tất cả các ClassConfig vào Dictionary để truy xuất nhanh qua classID
//Luồng hoạt động
//Game chạy -> Unity gọi tự động ConfigManager.Initialize() (Hàm này load toàn bộ ClassConfig và lưu vào dictionary) khi đó ở mọi nơi trong game có thể gọi ConfigManager.GetClassConfig("classID") để lấy cấu hình class tương ứng, giúp lấy config ngay  lập tuwcs không tốn thời gian load từ resources nữa
public static class ConfigManager
{
    private const string RESOURCES_PATH = "Configs"; //Thư mục trong Resources chứa ClassConfig
    // Dictionary lưu từng type → Dictionary(uniqueID → ScriptableObject)
    private static readonly Dictionary<Type, Dictionary<string, ScriptableObject>> dicts
        = new Dictionary<Type, Dictionary<string, ScriptableObject>>();
    private static bool isInitialized = false;


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]//Unity sẽ tự động gọi hàm này trươc khi load scene đầu tiên, không cần đặt trong gameobject và không cần gọi bằng tay
    //Tác dụng: khi game chạy là config được lóa ngay lập tức
    private static void Initialize()
    {
        if (isInitialized) return; // tránh double-load khi domain reload
        isInitialized = true;

        LoadAllClassConfigs();
    }
    /// <summary>
    /// Force reload (dùng khi thay đổi config runtime muốn refresh)
    /// </summary>
    public static void Reload()
    {
        isInitialized = false;
        Initialize();
    }
    private static void LoadAllClassConfigs()
    {
        dicts.Clear();
        string[] allTypeNames = { "ClassConfig", "EnemyConfig", "ItemConfig", "SkillConfig" , "TargetConfig" };
        foreach (var typeName in allTypeNames)
        {
            Type type = Type.GetType(typeName);
            if(type == null)
            {
                Debug.LogWarning($"[ConfigManager] Không tìm thấy type {typeName}");
                return;
            }
            var configs = Resources.LoadAll<ScriptableObject>(typeName);
            if (configs == null || configs.Length == 0) continue;
            var typeDict = new Dictionary<string, ScriptableObject>(StringComparer.OrdinalIgnoreCase);
            foreach (var cfg in configs)
            {
                string id = GetID(cfg);
                if (string.IsNullOrEmpty(id))
                {
                    Debug.LogError($"[ConfigManager] {cfg.name} thiếu uniqueID!");
                    continue;
                }

                if (typeDict.ContainsKey(id))
                {
                    Debug.LogError($"[ConfigManager] Duplicate uniqueID '{id}' trong type {typeName}: {cfg.name} bị bỏ qua!");
                    continue;
                }

                typeDict.Add(id, cfg);
            }

            dicts[type] = typeDict;
            //Debug.Log($"[ConfigManager] Loaded {typeDict.Count} configs of type {typeName}");
            //foreach (var kv in dicts)
            //{
            //    Debug.Log($"TYPE IN DICT: {kv.Key} - {kv.Value.Count} items");
            //}
        }
    }
    // Lấy ID từ ScriptableObject (bắt buộc có field "uniqueID")
    private static string GetID(ScriptableObject cfg)
    {
        var type = cfg.GetType();
        var field = type.GetField("uniqueID");
        if (field == null) return null;
        return field.GetValue(cfg) as string;
    }
    /// <summary>
    /// Truy xuất config theo type và uniqueID
    /// </summary>
    public static T GetConfig<T>(string uniqueID) where T : ScriptableObject
    {
        Type type = typeof(T);
        if (!dicts.ContainsKey(type)) return null;
        if (dicts[type].TryGetValue(uniqueID, out var cfg))
            return cfg as T;
        return null;
    }
    /// <summary>
    /// Lấy tất cả ID của 1 type (dùng cho dropdown)
    /// </summary>
    public static IEnumerable<string> GetAllIDs<T>() where T : ScriptableObject
    {
        Type type = typeof(T);
        if (!dicts.ContainsKey(type)) yield break;

        foreach (var key in dicts[type].Keys)
            yield return key;
    }
}

#if UNITY_EDITOR
/// <summary>
/// PropertyDrawer để tạo dropdown chọn config trong Inspector
/// </summary>
[CustomPropertyDrawer(typeof(ConfigReferenceAttribute))]
public class ConfigReferenceDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.String)
        {
            EditorGUI.LabelField(position, label.text, "ConfigReference chỉ dùng cho string uniqueID");
            return;
        }

        var attr = (ConfigReferenceAttribute)attribute;
        Type configType = attr.configType;

        // *** FIX: Load config khi đang ở Edit Mode ***
        if (!Application.isPlaying)
        {
            ConfigManager.Reload();
        }

        string[] options;
        try
        {
            var method = typeof(ConfigManager).GetMethod("GetAllIDs").MakeGenericMethod(configType);
            var ids = (IEnumerable<string>)method.Invoke(null, null);
            options = new List<string>(ids).ToArray();
        }
        catch
        {
            options = new string[0];
        }

        int currentIndex = Array.IndexOf(options, property.stringValue);
        int newIndex = EditorGUI.Popup(position, label.text, currentIndex, options);
        if (newIndex >= 0 && newIndex < options.Length)
            property.stringValue = options[newIndex];
    }

}

/// <summary>
/// Attribute gán cho string để chọn config bằng dropdown
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public class ConfigReferenceAttribute : PropertyAttribute
{
    public Type configType;
    public ConfigReferenceAttribute(Type type)
    {
        configType = type;
    }
}
#endif




