using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CharOutline.Editor
{
#if UNITY_EDITOR
    public class EditOutlineEdgesGenerator : MonoBehaviour
    {
        public string Path;

        private void GenerateOutlineEdges(Mesh mesh)
        {
            int[] triangles = mesh.triangles;
            Vector3[] vertices = mesh.vertices;
            //
            var outlines = GraphicsUtility.GetOutlineEdges(triangles, vertices);
            //
            OutlineEdgeData edgeData = AssetUtility.CreateScriptableObjectAsset<OutlineEdgeData>(Path, mesh.name + "_edges");
            edgeData.Edges = outlines;
            //
            edgeData.ForceSave();
        }

        public void GenerateEdges()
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
                GenerateOutlineEdges(mesh);
            }
            else
            {
                var f = GetComponent<MeshFilter>();
                if (f != null)
                {
                    var mesh = f.sharedMesh;
                    GenerateOutlineEdges(mesh);
                }
                else
                {
                    Debug.LogWarning("未能获得有效的Renderer组件!");
                }
            }
        }
    }

    [CustomEditor(typeof(EditOutlineEdgesGenerator))]
    public class EditOutlineEdgesGeneratorEditor : UnityEditor.Editor
    {
        private EditOutlineEdgesGenerator m_generator;

        private void OnEnable()
        {
            m_generator = (EditOutlineEdgesGenerator)target;
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (GUILayout.Button("Generate Outline Edges Data"))
            {
                m_generator.GenerateEdges();
            }
        }
    }
#endif
}