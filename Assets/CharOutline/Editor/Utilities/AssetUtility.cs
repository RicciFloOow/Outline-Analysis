using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CharOutline.Editor
{
#if UNITY_EDITOR
    public static class AssetUtility
    {
        public static T CreateScriptableObjectAsset<T>(string path, string name) where T : ScriptableObject
        {
            string filePath = path.Replace("/", "\\");
            System.IO.Directory.CreateDirectory(filePath);
            string fileName = name + ".asset";
            //
            filePath = filePath + "\\" + fileName;
            T instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, filePath);
            AssetDatabase.ImportAsset(filePath);
            return instance;
        }
    }
#endif
}