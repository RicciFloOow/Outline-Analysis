using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace CharOutline.Demo
{
    public class DemoSimpleSharedEdgeOutlineCamera : MonoBehaviour
    {
        #region ----Rendering Data----
        public ComputeShader OutlineEdgeCS;
        [Range(1, 100)]
        public float OutlineFarDis = 40;
        [Range(0, 10)]
        public float OutlineNearDis = 1;
        #endregion

        #region ----Camera----
        private Camera m_renderCam;

        private void SetupCamera()
        {
            if (m_renderCam == null)
            {
                m_renderCam = GetComponent<Camera>();
                m_renderCam.allowHDR = false;
                m_renderCam.allowMSAA = false;
            }
        }
        #endregion

        #region ----Buffer----
        private static readonly int[] k_rectIndices = new int[] { 0, 1, 2, 3, 4, 5 };

        private GraphicsBuffer m_SharedEdgeRectIndicesBuffer;//0~5的索引
        private ComputeBuffer m_EdgeOutlineArgBuffer;//这里只维护这两个Buffer, 其余的由Renderer自行维护

        private void SetupBuffers()
        {
            GraphicsUtility.AllocateGraphicsBufferIfNeeded(ref m_SharedEdgeRectIndicesBuffer, 6, sizeof(uint), GraphicsBuffer.Target.Index);
            m_SharedEdgeRectIndicesBuffer.SetData(k_rectIndices);
            GraphicsUtility.AllocateComputeBufferIfNeeded(ref m_EdgeOutlineArgBuffer, 5, sizeof(uint), ComputeBufferType.IndirectArguments);
        }

        private void ReleaseBuffers()
        {
            m_EdgeOutlineArgBuffer?.Release();
            m_EdgeOutlineArgBuffer = null;
            m_SharedEdgeRectIndicesBuffer?.Release();
            m_SharedEdgeRectIndicesBuffer = null;
        }
        #endregion

        #region ----Material----
        private Material m_SharedEdgeOutlineMat;

        private void SetupMaterials()
        {
            m_SharedEdgeOutlineMat = new Material(Shader.Find("CharOutline/MeshEdgeInstancedOutline"));
        }

        private void ReleaseMaterials()
        {
            if (m_SharedEdgeOutlineMat != null)
            {
                Destroy(m_SharedEdgeOutlineMat);
                m_SharedEdgeOutlineMat = null;
            }
        }
        #endregion

        #region ----Shader Helper----
        private static readonly int k_ShaderProperty_OutlineWidth = Shader.PropertyToID("_OutlineWidth");
        private static readonly int k_ShaderProperty_OutlineFarDis = Shader.PropertyToID("_OutlineFarDis");
        private static readonly int k_ShaderProperty_OutlineNearDis = Shader.PropertyToID("_OutlineNearDis");
        private static readonly int k_ShaderProperty_MeshEdgeCount = Shader.PropertyToID("_MeshEdgeCount");
        private static readonly int k_ShaderProperty_VerticesBufferStride = Shader.PropertyToID("_VerticesBufferStride");
        private static readonly int k_ShaderProperty_VerticesBufferOffset = Shader.PropertyToID("_VerticesBufferOffset");
        private static readonly int k_ShaderProperty_OutlineColor = Shader.PropertyToID("_OutlineColor");
        private static readonly int k_ShaderProperty_ObjToWorldMatrix = Shader.PropertyToID("_ObjToWorldMatrix");
        private static readonly int k_ShaderProperty_BakedVerticesBuffer = Shader.PropertyToID("_BakedVerticesBuffer");
        private static readonly int k_ShaderProperty_MeshOutlineDataBuffer = Shader.PropertyToID("_MeshOutlineDataBuffer");
        private static readonly int k_ShaderProperty_RW_EdgeArgBuffer = Shader.PropertyToID("RW_EdgeArgBuffer");
        private static readonly int k_ShaderProperty_ClipSpaceEdgeVerticesBuffer = Shader.PropertyToID("_ClipSpaceEdgeVerticesBuffer");
        private static readonly int k_ShaderProperty_RW_ClipSpaceEdgeVerticesBuffer = Shader.PropertyToID("RW_ClipSpaceEdgeVerticesBuffer");
        #endregion

        #region ----Draw Outline Pass----
        private const CameraEvent k_OutlinePassCamEvent = CameraEvent.AfterForwardOpaque;
        private CommandBuffer m_OutlinePassCmdBuffer;

        private void ReleaseOutlinePass()
        {
            if (m_renderCam != null && m_OutlinePassCmdBuffer != null)
            {
                m_renderCam.RemoveCommandBuffer(k_OutlinePassCamEvent, m_OutlinePassCmdBuffer);
                m_OutlinePassCmdBuffer.Release();
                m_OutlinePassCmdBuffer = null;
            }
        }

        private void SetupOutlinePass()
        {
            ReleaseOutlinePass();
            if (m_renderCam != null)
            {
                m_OutlinePassCmdBuffer = new CommandBuffer()
                {
                    name = "Outline Pass"
                };
                //
                var outlineRenderers = GraphicsManager.Instance.OutlineRendererList;
                for (int i = 0; i < outlineRenderers.Count; i++)
                {
                    var r = outlineRenderers[i];
                    GraphicsBuffer verticesBuffer = null;
                    try
                    {
                        verticesBuffer = r.VerticesBuffer; // 获取 GraphicsBuffer
                        if (verticesBuffer == null)
                            continue;
                        ExecuteInitEdgeArgBufferKernel(ref m_OutlinePassCmdBuffer, OutlineEdgeCS);
                        ExecuteDispatchSilhouetteEdges(ref m_OutlinePassCmdBuffer, OutlineEdgeCS, verticesBuffer, r.EdgeOutlineDataBuffer, r.DispatchedVerticesBuffer, r.EdgeCount, r.VerticesBufferStride, r.VerticesBufferPosOffset, r.OutlineWidthInPixels, r.ObjectToWorldMatrix);
                        DrawEdgeOutlineInstances(ref m_OutlinePassCmdBuffer, r.OutlineColor, r.DispatchedVerticesBuffer);
                    }
                    finally
                    {
                        if (verticesBuffer != null && r.IsSkinnedMesh)
                        {
                            verticesBuffer.Release();
                        }
                    }
                }
                //
                m_renderCam.AddCommandBuffer(k_OutlinePassCamEvent, m_OutlinePassCmdBuffer);
            }
        }

        private void ExecuteInitEdgeArgBufferKernel(ref CommandBuffer cmd, ComputeShader cs)
        {
            int kernelIndex = cs.FindKernel("InitEdgeArgBufferKernel");
            cmd.SetComputeBufferParam(cs, kernelIndex, k_ShaderProperty_RW_EdgeArgBuffer, m_EdgeOutlineArgBuffer);
            cmd.DispatchCompute(cs, kernelIndex, 1, 1, 1);
        }

        private void ExecuteDispatchSilhouetteEdges(ref CommandBuffer cmd, ComputeShader cs, GraphicsBuffer verticesBuffer, ComputeBuffer outlineDataBuffer, ComputeBuffer dispatchedVerticesBuffer, 
            int edgeCount, int bufferStride, int bufferOffset, float outlineWidth, Matrix4x4 l2wMat)
        {
            int kernelIndex = cs.FindKernel("DispatchSilhouetteEdges");
            //int kernelIndex = cs.FindKernel("DispatchAllEdges");//TODO: 检查为什么Cube不行
            cs.GetKernelThreadGroupSizes(kernelIndex, out uint x, out uint y, out uint z);
            cmd.SetComputeFloatParam(cs, k_ShaderProperty_OutlineWidth, outlineWidth);
            cmd.SetComputeFloatParam(cs, k_ShaderProperty_OutlineFarDis, OutlineFarDis);
            cmd.SetComputeFloatParam(cs, k_ShaderProperty_OutlineNearDis, OutlineNearDis);
            cmd.SetComputeIntParam(cs, k_ShaderProperty_MeshEdgeCount, edgeCount);
            cmd.SetComputeIntParam(cs, k_ShaderProperty_VerticesBufferStride, bufferStride);
            cmd.SetComputeIntParam(cs, k_ShaderProperty_VerticesBufferOffset, bufferOffset);
            cmd.SetComputeMatrixParam(cs, k_ShaderProperty_ObjToWorldMatrix, l2wMat);//TODO: 可能无效
            cmd.SetComputeBufferParam(cs, kernelIndex, k_ShaderProperty_RW_EdgeArgBuffer, m_EdgeOutlineArgBuffer);
            cmd.SetComputeBufferParam(cs, kernelIndex, k_ShaderProperty_BakedVerticesBuffer, verticesBuffer);
            cmd.SetComputeBufferParam(cs, kernelIndex, k_ShaderProperty_MeshOutlineDataBuffer, outlineDataBuffer);
            cmd.SetComputeBufferParam(cs, kernelIndex, k_ShaderProperty_RW_ClipSpaceEdgeVerticesBuffer, dispatchedVerticesBuffer);
            cmd.DispatchCompute(cs, kernelIndex, Mathf.CeilToInt(edgeCount / (float)x), 1, 1);
        }

        private void DrawEdgeOutlineInstances(ref CommandBuffer cmd, Color outlineColor, ComputeBuffer dispatchedVerticesBuffer)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor(k_ShaderProperty_OutlineColor, outlineColor);
            block.SetBuffer(k_ShaderProperty_ClipSpaceEdgeVerticesBuffer, dispatchedVerticesBuffer);
            cmd.DrawProceduralIndirect(m_SharedEdgeRectIndicesBuffer, Matrix4x4.identity, m_SharedEdgeOutlineMat, 0, MeshTopology.Triangles, m_EdgeOutlineArgBuffer, 0, block);
        }
        #endregion

        #region ----Control----
        private Vector2 m_lastFrameRightMousePosition;
        private Vector3 m_cam_EulerAngle;
        [Range(0.1f, 20f)]
        public float CamMoveSpeed = 5;

        private void CameraControl()
        {
            //Rot
            if (Input.GetMouseButtonDown(1))
            {
                m_lastFrameRightMousePosition = Input.mousePosition;
            }
            else if (Input.GetMouseButton(1))
            {
                Vector2 _mousePosition = Input.mousePosition;
                Vector2 deltaMousePosition = _mousePosition - m_lastFrameRightMousePosition;
                deltaMousePosition *= -0.1f;
                m_cam_EulerAngle += 240 * Time.deltaTime * new Vector3(deltaMousePosition.y, -deltaMousePosition.x, 0);
                transform.eulerAngles = m_cam_EulerAngle;
                m_lastFrameRightMousePosition = _mousePosition;
            }
            //Move
            float h = Input.GetAxis("Horizontal");
            float v = Input.GetAxis("Vertical");
            transform.position += CamMoveSpeed * Time.deltaTime * (h * transform.right + v * transform.forward);
            if (Input.GetKey(KeyCode.E))
            {
                transform.position += CamMoveSpeed * Time.deltaTime * transform.up;
            }
            else if (Input.GetKey(KeyCode.Q))
            {
                transform.position -= CamMoveSpeed * Time.deltaTime * transform.up;
            }
        }
        #endregion

        #region ----Unity----
        private void OnEnable()
        {
            SetupCamera();
            SetupBuffers();
        }

        private void Start()
        {
            SetupMaterials();
        }

        private void Update()
        {
            CameraControl();
        }

        private void OnPreRender()
        {
            SetupOutlinePass();
        }

        private void OnDisable()
        {
            ReleaseOutlinePass();
            ReleaseBuffers();
        }

        private void OnDestroy()
        {
            ReleaseMaterials();
        }

#if UNITY_EDITOR
        private void Reset()
        {
            OutlineEdgeCS = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/CharOutline/Shader/SharedEdgeOutline/OutlineEdgeCS.compute");
        }
#endif
        #endregion
    }
}