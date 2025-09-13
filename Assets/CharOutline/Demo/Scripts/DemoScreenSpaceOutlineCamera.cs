using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace CharOutline.Demo
{
    public class DemoScreenSpaceOutlineCamera : MonoBehaviour
    {
        public enum OutlineMethod
        {
            SobelFilter,
            NearestNeighbor
        }

        #region ----Rendering Data----
        public ComputeShader SSOutlineCS;
        public Texture2D SourceTex;
        #endregion

        public OutlineMethod Method;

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

        #region ----Material----
        private Material m_BlitterMat;

        private void SetupMaterials()
        {
            m_BlitterMat = new Material(Shader.Find("CharOutline/Blitter"));
        }

        private void ReleaseMaterials()
        {
            if (m_BlitterMat != null)
            {
                Destroy(m_BlitterMat);
                m_BlitterMat = null;
            }
        }
        #endregion

        #region ----Render Texture----
        private RenderTexture m_ResultRT;

        private void SetupRTs()
        {
            m_ResultRT = new RenderTexture(SourceTex.width, SourceTex.height, 0, GraphicsFormat.R8G8B8A8_UNorm);
            m_ResultRT.enableRandomWrite = true;
        }

        private void ReleaseRTs()
        {
            m_ResultRT?.Release();
            m_ResultRT = null;
        }
        #endregion

        #region ----Draw Outline Pass----
        private const CameraEvent k_OutlinePassCamEvent = CameraEvent.AfterEverything;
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
                m_OutlinePassCmdBuffer.SetRenderTarget(m_ResultRT);
                m_OutlinePassCmdBuffer.ClearRenderTarget(false, true, Color.clear);
                //
                switch (Method)
                {
                    case OutlineMethod.SobelFilter:
                        ExecuteSobelFilterEdgeDetectKernel(ref m_OutlinePassCmdBuffer, SSOutlineCS);
                        break;
                    case OutlineMethod.NearestNeighbor:
                        ExecuteNearestNeighborNormalEdgeDetectKernel(ref m_OutlinePassCmdBuffer, SSOutlineCS);
                        break;
                }
                //
                {
                    m_OutlinePassCmdBuffer.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
                    MaterialPropertyBlock block = new MaterialPropertyBlock();
                    block.SetTexture("_MainTex", m_ResultRT);
                    m_OutlinePassCmdBuffer.DrawProcedural(Matrix4x4.identity, m_BlitterMat, 0, MeshTopology.Triangles, 3, 1, block);
                }
                //
                m_renderCam.AddCommandBuffer(k_OutlinePassCamEvent, m_OutlinePassCmdBuffer);
            }
        }

        private void ExecuteNearestNeighborNormalEdgeDetectKernel(ref CommandBuffer cmd, ComputeShader cs)
        {
            int kernelIndex = cs.FindKernel("NearestNeighborNormalEdgeDetectKernel");
            cs.GetKernelThreadGroupSizes(kernelIndex, out uint x, out uint y, out uint z);
            cmd.SetComputeVectorParam(cs, "_TexSize", new Vector4(SourceTex.width, SourceTex.height, 1f / SourceTex.width, 1f / SourceTex.height));
            cmd.SetComputeTextureParam(cs, kernelIndex, "InputTex", SourceTex);
            cmd.SetComputeTextureParam(cs, kernelIndex, "RW_OutputTex", m_ResultRT);
            cmd.DispatchCompute(cs, kernelIndex, Mathf.CeilToInt(SourceTex.width / (float)x), Mathf.CeilToInt(SourceTex.height / (float)y), 1);
        }

        private void ExecuteSobelFilterEdgeDetectKernel(ref CommandBuffer cmd, ComputeShader cs)
        {
            int kernelIndex = cs.FindKernel("SobelFilterEdgeDetectKernel");
            cs.GetKernelThreadGroupSizes(kernelIndex, out uint x, out uint y, out uint z);
            cmd.SetComputeVectorParam(cs, "_InputTexSize", new Vector2(SourceTex.width, SourceTex.height));
            cmd.SetComputeTextureParam(cs, kernelIndex, "InputTex", SourceTex);
            cmd.SetComputeTextureParam(cs, kernelIndex, "RW_OutputTex", m_ResultRT);
            cmd.DispatchCompute(cs, kernelIndex, Mathf.CeilToInt(SourceTex.width / ((float)x - 2)), Mathf.CeilToInt(SourceTex.height / ((float)y - 2)), 1);
        }
        #endregion

        #region ----Unity----
        private void OnEnable()
        {
            SetupCamera();
        }

        private void Start()
        {
            SetupMaterials();
            SetupRTs();
        }

        private void OnPreRender()
        {
            SetupOutlinePass();
        }

        private void OnDisable()
        {
            ReleaseOutlinePass();
        }

        private void OnDestroy()
        {
            ReleaseMaterials();
            ReleaseRTs();
        }

#if UNITY_EDITOR
        private void Reset()
        {
            SSOutlineCS = UnityEditor.AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/CharOutline/Shader/SSOutline/EdgeDetectCS.compute");
        }
#endif
        #endregion
    }
}