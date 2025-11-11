using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
public class ConfigManager
{
    private static readonly Dictionary<string, ClassConfig> classDict = new Dictionary<string, ClassConfig>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        ClassConfig[] configs = Resources.LoadAll<ClassConfig>("Config & Data/Classes");
        Debug.Log(configs.Length);

        classDict.Clear();
        foreach (ClassConfig config in configs)
        {
            Debug.Log($"Loaded: {config.className}");
            if (config != null && !string.IsNullOrEmpty(config.classID))
            {
                classDict[config.classID] = config;
            }  
        }
    }

    public static ClassConfig GetClassConfig(string classID)
    {
        if (classDict.ContainsKey(classID))
        {
            return classDict[classID];
        } else
        {
            return null;
        }
    }
}


//public class ConfigManager : MonoBehaviour
//{
//    public static ConfigManager instance;
//    public ClassConfig[] classConfig;

//    Dictionary<string, ClassConfig> classDict = new Dictionary<string, ClassConfig>();

//    private void Awake()
//    {
//        instance = this;
//        foreach (var config in classConfig)
//        {
//            classDict[config.classID] = config;
//        }
//    }

//    public ClassConfig GetClassConfig(string classID)
//    {
//        if (classDict.ContainsKey(classID))
//        {
//            return classDict[classID];
//        } else
//        {
//            return null;
//        }
//    }

//}
