using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CharOutline
{
    public struct GeoPoint : IEquatable<GeoPoint>
    {
        public Vector3 Pos;
        private const float K_ToLerance = 1e-5f;
        private const float K_SqrToLerance = K_ToLerance * K_ToLerance;

        public GeoPoint(Vector3 pos)
        {
            Pos = pos;
        }

        public bool Equals(GeoPoint other)
        {
            return (Pos - other.Pos).magnitude < K_SqrToLerance;
        }

        public override bool Equals(object obj)
        {
            if (obj is GeoPoint)
            {
                return Equals((GeoPoint)obj);
            }
            return false;
        }

        public override int GetHashCode()
        {
            int x = Mathf.RoundToInt(Pos.x / K_ToLerance);
            int y = Mathf.RoundToInt(Pos.y / K_ToLerance);
            int z = Mathf.RoundToInt(Pos.z / K_ToLerance);
            return x.GetHashCode() ^ y.GetHashCode() << 2 ^ z.GetHashCode() >> 2;
        }
    }

    public struct GeoEdge : IEquatable<GeoEdge>
    {
        public GeoPoint v0;
        public GeoPoint v1;

        public GeoEdge(GeoPoint v0, GeoPoint v1)
        {
            this.v0 = v0;
            this.v1 = v1;
        }

        public bool Equals(GeoEdge other)
        {
            return (v0.Equals(other.v1) && v1.Equals(other.v0)) || (v0.Equals(other.v0) && v1.Equals(other.v1));
        }

        public override int GetHashCode()
        {
            return v0.GetHashCode() ^ v1.GetHashCode();
        }
    }

    [System.Serializable]
    public struct OutlineEdge
    {
        /// <summary>
        /// 共享的三角形的数量, 正常就1或2, 因此实际上我们可以和下面的宽度数据压缩为一个, 减少一些带宽
        /// </summary>
        public int SharedTriCount;

        public float EdgeBaseWidth;

        //我们按照如下顺序记录顶点索引
        //1, 3
        //0, 2
        public int V0Index;
        public int V1Index;
        public int V2Index;
        public int V3Index;

        public OutlineEdge(int sharedTriCount, int v0Index, int v1Index, int v2Index, int v3Index, float edgeBaseWidth = 1)
        {
            SharedTriCount = sharedTriCount;
            EdgeBaseWidth = edgeBaseWidth;
            V0Index = v0Index;
            V1Index = v1Index;
            V2Index = v2Index;
            V3Index = v3Index;
        }
    }
}