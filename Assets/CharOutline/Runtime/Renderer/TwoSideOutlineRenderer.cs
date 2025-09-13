using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace CharOutline
{
    public class TwoSideOutlineRenderer : MonoBehaviour
    {
        public FixedNormalData NormalData;

        public bool IsBoundaryHandled;
        private bool m_isBoundaryHandled;

        public bool UseFixedNormal;
        private bool m_useFixedNormal;

        #region ----Renderer----
        private static readonly int k_shaderProperty_Buffer_FixedNormalBuffer = Shader.PropertyToID("_FixedNormalBuffer");

        private Renderer m_renderer;

        private Material[] m_materials;

        private ComputeBuffer m_normalBuffer;

        private void SetupBuffer()
        {
            //我们这里就不处理NormalData空或是WithBoundaryFixedNormals与FixedNormals长度不一致的异常了(正常不会发生)
            GraphicsUtility.AllocateComputeBufferIfNeeded(ref m_normalBuffer, NormalData.FixedNormals.Length, Marshal.SizeOf(typeof(Vector3)));
        }

        private void SetupBufferData()
        {
            if (m_isBoundaryHandled)
            {
                m_normalBuffer.SetData(NormalData.WithBoundaryFixedNormals);
            }
            else
            {
                m_normalBuffer.SetData(NormalData.FixedNormals);
            }
            //
            for (int i = 0; i < m_materials.Length; i++)
            {
                m_materials[i].SetBuffer(k_shaderProperty_Buffer_FixedNormalBuffer, m_normalBuffer);
            }
        }

        private void SetupKeyword()
        {
            if (m_useFixedNormal)
            {
                for (int i = 0; i < m_materials.Length; i++)
                {
                    m_materials[i].EnableKeyword("_USE_FIXED_NORMAL");
                }
            }
            else
            {
                for (int i = 0; i < m_materials.Length; i++)
                {
                    m_materials[i].DisableKeyword("_USE_FIXED_NORMAL");
                }
            }
        }

        private void ReleaseBuffer()
        {
            m_normalBuffer?.Release();
            m_normalBuffer = null;
        }

        private void SetupMaterials()
        {
            //
            m_renderer = GetComponent<Renderer>();
            if (m_renderer != null)
            {
                var mats = m_renderer.sharedMaterials;
                m_materials = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    m_materials[i] = Instantiate(mats[i]);
                }
                m_renderer.sharedMaterials = m_materials;
            }
        }

        private void ReleaseMaterials()
        {
            if (m_materials != null)
            {
                for (int i = 0; i < m_materials.Length; i++)
                {
                    var material = m_materials[i];
                    if (material != null)
                    {
                        Destroy(material);
                        material = null;
                    }
                }
            }
        }
        #endregion

        #region ----Unity----
        private void Start()
        {
            SetupBuffer();
            SetupMaterials();
            //
            {
                m_isBoundaryHandled = IsBoundaryHandled;
                SetupBufferData();
            }
            {
                m_useFixedNormal = UseFixedNormal;
                SetupKeyword();
            }
        }

        private void Update()
        {
            if (m_isBoundaryHandled != IsBoundaryHandled)
            {
                m_isBoundaryHandled = IsBoundaryHandled;
                SetupBufferData();
            }
            if (m_useFixedNormal != UseFixedNormal)
            {
                m_useFixedNormal = UseFixedNormal;
                SetupKeyword();
            }
        }

        private void OnDestroy()
        {
            ReleaseMaterials();
            ReleaseBuffer();
        }
        #endregion
    }
}