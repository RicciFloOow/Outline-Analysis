using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CharOutline
{
    public class GraphicsManager
    {
        #region ----Singleton----
        private static GraphicsManager instance;
        public static GraphicsManager Instance => instance ??= new GraphicsManager();
        #endregion

        #region ----Outline----
        public IReadOnlyList<SharedEdgeOutlineRenderer> OutlineRendererList => m_outlineRendererList.AsReadOnly();
        private List<SharedEdgeOutlineRenderer> m_outlineRendererList;

        public void RegisterRenderer(SharedEdgeOutlineRenderer renderer)
        {
            if (!m_outlineRendererList.Contains(renderer))
            {
                m_outlineRendererList.Add(renderer);
            }
        }

        public void UnregisterRenderer(SharedEdgeOutlineRenderer renderer)
        {
            if (m_outlineRendererList.Contains(renderer))
            {
                m_outlineRendererList.Remove(renderer);
            }
        }
        #endregion


        public GraphicsManager()
        {
            m_outlineRendererList = new List<SharedEdgeOutlineRenderer>();
        }
    }
}