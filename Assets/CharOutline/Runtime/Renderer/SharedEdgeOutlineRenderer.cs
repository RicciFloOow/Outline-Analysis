using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace CharOutline
{
    public class SharedEdgeOutlineRenderer : MonoBehaviour
    {
        public OutlineEdgeData EdgeData;

        public float OutlineWidthInPixels;

        public Color OutlineColor;

        #region ----Renderer----
        //仅用于演示, 就混在一起写了
        private SkinnedMeshRenderer m_skinnedMeshRenderer;
        private MeshFilter m_meshFilter;
        public bool IsSkinnedMesh => m_isSkinnedMesh;
        private bool m_isSkinnedMesh;

        private void SetupUniRenderer()
        {
            if (m_skinnedMeshRenderer == null && m_meshFilter == null)
            {
                m_skinnedMeshRenderer = GetComponent<SkinnedMeshRenderer>();
                if (m_skinnedMeshRenderer != null)
                {
                    m_isSkinnedMesh = true;
                    //
                    m_skinnedMeshRenderer.vertexBufferTarget |= GraphicsBuffer.Target.Raw;
                    //一般来说分3个stream, 0:受骨骼影响的数据(pos+noraml) 1:uv等静态的与顶点一一对应的数据 2:(GPU蒙皮用的)骨骼信息
                    VerticesBufferStride = m_skinnedMeshRenderer.sharedMesh.GetVertexBufferStride(0);
                    VerticesBufferPosOffset = m_skinnedMeshRenderer.sharedMesh.GetVertexAttributeOffset(UnityEngine.Rendering.VertexAttribute.Position);
                }
                else
                {
                    m_isSkinnedMesh = false;
                    m_meshFilter = GetComponent<MeshFilter>();
                    if (m_meshFilter == null)
                    {
                        Debug.LogError("No Valid Renderer!");
                        return;
                    }
                    //
                    VerticesBufferStride = Marshal.SizeOf(typeof(Vector3));
                    VerticesBufferPosOffset = 0;
                }
            }
        }
        #endregion

        #region ----Data----
        public int VerticesBufferStride { get; private set; }
        public int VerticesBufferPosOffset { get; private set; }

        public int EdgeCount => EdgeData.Edges.Length;

        public Matrix4x4 ObjectToWorldMatrix
        {
            get
            {
                if (m_isSkinnedMesh)
                {
                    Transform root = m_skinnedMeshRenderer.rootBone;
                    return Matrix4x4.TRS(root.position, root.rotation, Vector3.one);//注意, 这里不能直接用root的localToWorldMatrix
                }
                else
                {
                    return transform.localToWorldMatrix;
                }
            }
        }

        public GraphicsBuffer VerticesBuffer
        {
            get
            {
                if (m_isSkinnedMesh)
                {
                    return m_skinnedMeshRenderer.sharedMesh.GetVertexBuffer(0);
                }
                else
                {
                    return m_mfVerticesBuffer;
                }
            }
        }

        private GraphicsBuffer m_mfVerticesBuffer;

        public ComputeBuffer EdgeOutlineDataBuffer => m_edgeOutlineDataBuffer;
        private ComputeBuffer m_edgeOutlineDataBuffer;
        public ComputeBuffer DispatchedVerticesBuffer => m_dispatchedVerticesBuffer;
        private ComputeBuffer m_dispatchedVerticesBuffer;

        private void SetupBuffer()
        {
            if (GraphicsUtility.AllocateComputeBufferIfNeeded(ref m_edgeOutlineDataBuffer, EdgeCount, Marshal.SizeOf(typeof(OutlineEdge))))
            {
                m_edgeOutlineDataBuffer.SetData(EdgeData.Edges);
            }
            GraphicsUtility.AllocateComputeBufferIfNeeded(ref m_dispatchedVerticesBuffer, EdgeCount * 6, Marshal.SizeOf(typeof(Vector4)));//一条边对应2个三角形, 6个点
            //
            if (!m_isSkinnedMesh)
            {
                //需要自行填充数据
                var vertices = m_meshFilter.sharedMesh.vertices;
                if (GraphicsUtility.AllocateGraphicsBufferIfNeeded(ref m_mfVerticesBuffer, vertices.Length, Marshal.SizeOf(typeof(Vector3)), GraphicsBuffer.Target.Raw))
                {
                    Span<Vector3> verticesSpan = vertices.AsSpan();
                    Span<byte> verticesByteSpan = MemoryMarshal.AsBytes(verticesSpan);
                    uint[] bufferData = new uint[vertices.Length * 3];
                    Span<uint> bufferDataSpan = bufferData.AsSpan();
                    Span<byte> bufferDataByteSpan = MemoryMarshal.AsBytes(bufferDataSpan);
                    //
                    verticesByteSpan.CopyTo(bufferDataByteSpan);
                    //
                    m_mfVerticesBuffer.SetData(bufferData);//Raw的顶点数据
                }
            }
        }

        private void ReleaseBuffer()
        {
            m_edgeOutlineDataBuffer?.Release();
            m_edgeOutlineDataBuffer = null;
            m_dispatchedVerticesBuffer?.Release();
            m_dispatchedVerticesBuffer = null;
            m_mfVerticesBuffer?.Release();
            m_mfVerticesBuffer = null;
        }
        #endregion

        #region ----Unity----
        private void OnEnable()
        {
            SetupUniRenderer();
            GraphicsManager.Instance.RegisterRenderer(this);
        }

        private void Start()
        {
            SetupBuffer();
        }

        private void OnDisable()
        {
            GraphicsManager.Instance.UnregisterRenderer(this);
        }

        private void OnDestroy()
        {
            ReleaseBuffer();
        }
        #endregion
    }
}