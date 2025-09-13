using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CharOutline.Editor
{
#if UNITY_EDITOR
    public class EditNormalFixer : MonoBehaviour
    {
        public string Path;

        private void GenerateFixedNormalData(Mesh mesh)
        {
            int[] triangles = mesh.triangles;
            Vector3[] vertices = mesh.vertices;
            //直接用normal也不是不行, 只是基于顶点重建会更安全一点
            Vector3[] hNormals = GraphicsUtility.RecalculateNormal(triangles, vertices);
            //
            Vector3[] avgNormal = GraphicsUtility.GetAvgNormal(vertices, hNormals);
            Vector3[] boundaryFixedAvgNormal = GraphicsUtility.GetBoundaryFixedAvgNormal(triangles, vertices, hNormals);
            //
            FixedNormalData fixedNormalData = AssetUtility.CreateScriptableObjectAsset<FixedNormalData>(Path, mesh.name);
            fixedNormalData.FixedNormals = avgNormal;
            fixedNormalData.WithBoundaryFixedNormals = boundaryFixedAvgNormal;
            //
            fixedNormalData.ForceSave();
        }

        public void FixMeshNormal()
        {
            if (string.IsNullOrEmpty(Path))
            {
                Debug.LogError("储存路径不能为空!");
                return;
            }
            var r = GetComponent<SkinnedMeshRenderer>();
            if (r != null)
            {
                var mesh = r.sharedMesh;
                GenerateFixedNormalData(mesh);
            }
            else
            {
                var f = GetComponent<MeshFilter>();
                if (f != null)
                {
                    var mesh = f.sharedMesh;
                    GenerateFixedNormalData(mesh);
                }
                else
                {
                    Debug.LogWarning("未能获得有效的Renderer组件!");
                }
            }
        }
    }

    [CustomEditor(typeof(EditNormalFixer))]
    public class EditNormalFixerEditor : UnityEditor.Editor
    {
        private EditNormalFixer m_fixer;

        private void OnEnable()
        {
            m_fixer = (EditNormalFixer)target;
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (GUILayout.Button("Generate Fixed Normal Data"))
            {
                m_fixer.FixMeshNormal();
            }
        }
    }
#endif
}