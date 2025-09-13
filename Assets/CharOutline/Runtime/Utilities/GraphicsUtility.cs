using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CharOutline
{
    public static class GraphicsUtility
    {
        #region ----Normal----
        public static Vector3[] RecalculateNormal(int[] triangles, Vector3[] vertices)
        {
            Vector3[] normals = new Vector3[vertices.Length];
            //
            int trianglesCount = triangles.Length / 3;
            for (int i = 0; i < trianglesCount; i++)
            {
                int v0 = triangles[i * 3];
                int v1 = triangles[i * 3 + 1];
                int v2 = triangles[i * 3 + 2];
                //
                Vector3 p0 = vertices[v0];
                Vector3 p1 = vertices[v1];
                Vector3 p2 = vertices[v2];
                //
                //TODO: 更好的归一化, 如果顶点过近, 当前归一化会得到零向量(阈值相对有点高了, 对一些默认比例错误的就很容易出错了)
                Vector3 n = Vector3.Cross((p1 - p0).normalized, (p2 - p0).normalized).normalized;
                //
                normals[v0] = n;
                normals[v1] = n;
                normals[v2] = n;
            }
            //
            return normals;
        }

        public static Vector3[] GetAvgNormal(Vector3[] vertices, Vector3[] ns)
        {
            Vector3[] normals = new Vector3[vertices.Length];
            //
            Dictionary<GeoPoint, List<int>> vertTriDict = new Dictionary<GeoPoint, List<int>>();
            for (int i = 0; i < vertices.Length; i++)
            {
                GeoPoint geoPoint = new GeoPoint(vertices[i]);
                if (!vertTriDict.ContainsKey(geoPoint))
                {
                    vertTriDict[geoPoint] = new List<int>();
                }
                vertTriDict[geoPoint].Add(i);
            }
            //
            foreach (var vt in vertTriDict)
            {
                Vector3 sumNormal = Vector3.zero;
                List<int> indices = vt.Value;
                foreach (int index in indices)
                {
                    //注意，这里加权(比如基于三角形面积)反而结果会不好
                    sumNormal += ns[index];
                }
                sumNormal = sumNormal.normalized;//TODO: 更好的归一化
                foreach (int index in indices)
                {
                    normals[index] = sumNormal;
                }
            }
            //
            return normals;
        }

        private static void AddEdgeTriangle(ref Dictionary<GeoEdge, List<int>> edgeCounter, GeoPoint p0, GeoPoint p1, int tri)
        {
            var edge = new GeoEdge(p0, p1);
            if (edgeCounter.ContainsKey(edge))
            {
                edgeCounter[edge].Add(tri);
            }
            else
            {
                edgeCounter.Add(edge, new List<int>() { tri });
            }
        }

        /// <summary>
        /// 获得边界上的点: 如果一条边不被两个三角形共享，那么其顶点就是边界上的点
        /// </summary>
        /// <param name="triangles"></param>
        /// <param name="vertices"></param>
        /// <returns></returns>
        private static Dictionary<GeoPoint, List<GeoEdge>> GetBoundaryGeoPoints(int[] triangles, Vector3[] vertices, out Dictionary<GeoEdge, List<int>> edgeCounter)
        {
            edgeCounter = new Dictionary<GeoEdge, List<int>>();//list中记录三角形索引
            //
            int trianglesCount = triangles.Length / 3;
            for (int i = 0; i < trianglesCount; i++)
            {
                int v0 = triangles[i * 3];
                int v1 = triangles[i * 3 + 1];
                int v2 = triangles[i * 3 + 2];
                //
                var p0 = new GeoPoint(vertices[v0]);
                var p1 = new GeoPoint(vertices[v1]);
                var p2 = new GeoPoint(vertices[v2]);
                //
                AddEdgeTriangle(ref edgeCounter, p0, p1, i);
                AddEdgeTriangle(ref edgeCounter, p1, p2, i);
                AddEdgeTriangle(ref edgeCounter, p2, p0, i);
            }
            //
            var boundaryPoints = new Dictionary<GeoPoint, List<GeoEdge>>();
            //
            foreach (var edge in edgeCounter)
            {
                if (edge.Value.Count == 1)
                {
                    if (boundaryPoints.ContainsKey(edge.Key.v0))
                    {
                        boundaryPoints[edge.Key.v0].Add(edge.Key);
                    }
                    else
                    {
                        List<GeoEdge> edges = new List<GeoEdge>();
                        edges.Add(edge.Key);
                        boundaryPoints.Add(edge.Key.v0, edges);
                    }
                    //
                    if (boundaryPoints.ContainsKey(edge.Key.v1))
                    {
                        boundaryPoints[edge.Key.v1].Add(edge.Key);
                    }
                    else
                    {
                        List<GeoEdge> edges = new List<GeoEdge>();
                        edges.Add(edge.Key);
                        boundaryPoints.Add(edge.Key.v1, edges);
                    }
                }
            }
            //
            return boundaryPoints;
        }

        public static Vector3[] GetBoundaryFixedAvgNormal(int[] triangles, Vector3[] vertices, Vector3[] ns)
        {
            var boundaryPoints = GetBoundaryGeoPoints(triangles, vertices, out Dictionary<GeoEdge, List<int>> edgeCounter);
            //
            Vector3[] normals = new Vector3[vertices.Length];
            //
            Dictionary<GeoPoint, List<int>> vertTriDict = new Dictionary<GeoPoint, List<int>>();
            for (int i = 0; i < vertices.Length; i++)
            {
                GeoPoint geoPoint = new GeoPoint(vertices[i]);
                if (!vertTriDict.ContainsKey(geoPoint))
                {
                    vertTriDict[geoPoint] = new List<int>();
                }
                vertTriDict[geoPoint].Add(i);
            }
            //
            foreach (var vt in vertTriDict)
            {
                Vector3 sumNormal = Vector3.zero;
                List<int> indices = vt.Value;
                //
                if (boundaryPoints.ContainsKey(vt.Key))
                {
                    //需要计算边界点
                    var edges = boundaryPoints[vt.Key];
                    //注意, 边的方向叉乘包含该边的三角形的法线, 就是垂直该边且指向外侧的的方向
                    //我们只需累加这样的方向
                    foreach (var edge in edges)
                    {
                        int triIndex = edgeCounter[edge][0];//这里肯定有且只有一个三角形符合
                        Vector3 triNormal = ns[triangles[triIndex * 3]];
                        Vector3 edgeDir = (edge.v1.Pos - edge.v0.Pos).normalized;
                        //
                        sumNormal += Vector3.Cross(edgeDir, triNormal);
                    }
                }
                else
                {
                    foreach (int index in indices)
                    {
                        sumNormal += ns[index];
                    }
                }
                //
                foreach (int index in indices)
                {
                    normals[index] = sumNormal.normalized;
                }
            }
            //
            return normals;
        }
        #endregion

        #region ----Edge Process----
        private static void AddEdgeTriangle(ref Dictionary<GeoEdge, List<Vector2Int>> edgeCounter, GeoPoint p0, GeoPoint p1, int tri, int offset)
        {
            var edge = new GeoEdge(p0, p1);
            if (edgeCounter.ContainsKey(edge))
            {
                edgeCounter[edge].Add(new Vector2Int(tri, offset));
            }
            else
            {
                edgeCounter.Add(edge, new List<Vector2Int>() { new Vector2Int(tri, offset) });
            }
        }

        private static void GetVerticesIndices(Vector2Int info, int[] triangles, out int v0, out int v1, out int v2, out int v3)
        {
            int triBaseIndex = info.x * 3;
            //
            int[] tris = new int[]
            {
                triangles[triBaseIndex],
                triangles[triBaseIndex + 1],
                triangles[triBaseIndex + 2]
            };
            //
            v0 = tris[(info.y + 2) % 3];
            v1 = tris[info.y];
            v2 = tris[(info.y + 1) % 3];
            v3 = tris[(info.y + 2) % 3];
        }

        private static void GetVerticesIndices(Vector2Int t0Info, Vector2Int t1Info, int[] triangles, out int v0, out int v1, out int v2, out int v3)
        {
            int triBaseIndex = t0Info.x * 3;
            //
            int[] tris = new int[]
            {
                triangles[triBaseIndex],
                triangles[triBaseIndex + 1],
                triangles[triBaseIndex + 2]
            };
            //
            v0 = tris[(t0Info.y + 2) % 3];
            v1 = tris[t0Info.y];
            v2 = tris[(t0Info.y + 1) % 3];
            v3 = triangles[t1Info.x * 3 + ((2 + t1Info.y) % 3)];
        }


        public static OutlineEdge[] GetOutlineEdges(int[] triangles, Vector3[] vertices)
        {
            var edgeCounter = new Dictionary<GeoEdge, List<Vector2Int>>();//list中记录三角形索引以及当前边的offset
            //
            int trianglesCount = triangles.Length / 3;
            for (int i = 0; i < trianglesCount; i++)
            {
                int v0 = triangles[i * 3];
                int v1 = triangles[i * 3 + 1];
                int v2 = triangles[i * 3 + 2];
                //
                var p0 = new GeoPoint(vertices[v0]);
                var p1 = new GeoPoint(vertices[v1]);
                var p2 = new GeoPoint(vertices[v2]);
                //
                AddEdgeTriangle(ref edgeCounter, p0, p1, i, 0);
                AddEdgeTriangle(ref edgeCounter, p1, p2, i, 1);
                AddEdgeTriangle(ref edgeCounter, p2, p0, i, 2);
            }
            //
            var outlineEdges = new List<OutlineEdge>();
            //
            foreach (var ec in edgeCounter)
            {
                int v0, v1, v2, v3;
                var tris = ec.Value;
                if (tris.Count < 2)
                {
                    if (tris.Count == 1)
                    {
                        Vector2Int tInfo = tris[0];
                        GetVerticesIndices(tInfo, triangles, out v0, out v1, out v2, out v3);
                        outlineEdges.Add(new OutlineEdge(1, v0, v1, v2, v3));
                    }
                    //如果小于1, 显然是异常的, 直接无视这样的边
                }
                else
                {
                    Vector2Int t0Info = tris[0];
                    Vector2Int t1Info = tris[1];
                    GetVerticesIndices(t0Info, t1Info, triangles, out v0, out v1, out v2, out v3);
                    outlineEdges.Add(new OutlineEdge(2, v0, v1, v2, v3));
                }
            }
            //
            return outlineEdges.ToArray();
        }
        #endregion

        #region ----Compute Buffer----
        public static bool AllocateComputeBufferIfNeeded(ref ComputeBuffer cb, int count, int stride, ComputeBufferType cbt = ComputeBufferType.Structured, ComputeBufferMode cbm = ComputeBufferMode.Immutable)
        {
            if (cb == null || cb.count != count || cb.stride != stride)
            {
                cb?.Release();
                cb = new ComputeBuffer(count, stride, cbt, cbm);
                return true;
            }
            return false;
        }
        #endregion

        #region ----Graphics Buffer----
        public static bool AllocateGraphicsBufferIfNeeded(ref GraphicsBuffer gb, int count, int stride, GraphicsBuffer.Target target = GraphicsBuffer.Target.Structured, GraphicsBuffer.UsageFlags flags = GraphicsBuffer.UsageFlags.None)
        {
            if (gb == null || gb.count != count || gb.stride != stride)
            {
                gb?.Release();
                gb = new GraphicsBuffer(target, flags, count, stride);
                return true;
            }
            return false;
        }
        #endregion
    }
}