using System.Collections;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace CharOutline
{
    public class FixedNormalData : ScriptableObject
    {
        public Vector3[] FixedNormals;

        public Vector3[] WithBoundaryFixedNormals;

#if UNITY_EDITOR
        [ContextMenu("强制保存")]
        public void ForceSave()
        {
            //
            EditorUtility.SetDirty(this);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            //
            Debug.Log("保存成功!");
        }
#endif
    }
}