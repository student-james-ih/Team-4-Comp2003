using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CityGen
{
    /*
    public enum Style
    {
        Test1 = 0,
        Test2 = 1,
    }
    */

    [Serializable]
    public class Style
    {
        [SerializeField] int _id;
        [SerializeField] int _floorsPerTile;
        [SerializeField] float _tileWidth;
        public int Id => _id;
        public int FloorsPerTile => _floorsPerTile;
        public float TileWidth => _tileWidth;

        public Style(int id, int floorsPerTile, float tileWidth)
        {
            _id = id;
            _floorsPerTile = floorsPerTile;
            _tileWidth = tileWidth;
        }
    }


    public enum Region
    {
        Foundation = 0,
        Wall = 1,
        Roof = 2
    }

    public class Vertex
    {
        public Vertex(Vector3 pos, Vector3? normal = null, Vector2? uv0 = null, Vector2? uv1 = null)
        {
            this.pos = pos; this.normal = normal; this.uv0 = uv0; this.uv1 = uv1;
        }

        public Vector3 pos;
        public Vector3? normal;
        public Vector2? uv0;
        public Vector2? uv1;
    }
    public class ChunkGrid
    {
        private int i = 0;
        private string name = "grid";

        private bool positionOnly = false;

        private Action<ChunkGrid> onUpdate;

        public ChunkGrid(string name = "grid", bool positionOnly = false, int gridSize = 100, 
            Action<ChunkGrid> onUpdate = null)
        {
            GridSize = gridSize;
            this.name = name;
            this.positionOnly = positionOnly;

            this.onUpdate = onUpdate;
            if (onUpdate != null) CityLODManager.Updated += HandleUpdated;
        }

        public int GridSize;
        public Dictionary<(int x, int y), Chunk> Chunks = new();

        public Chunk ChunkAt(Vector3 worldPos)
        {
            int gx = Mathf.FloorToInt(worldPos.x / GridSize) * GridSize;
            int gz = Mathf.FloorToInt(worldPos.z / GridSize) * GridSize;
            return GetFromKey(gx, gz);
        }

        public Chunk GetFromKey(int x, int y)
        {
            if (!Chunks.TryGetValue((x, y), out var chunk))
            {
                Chunks[(x, y)] = new Chunk();
                chunk = Chunks[(x, y)];
            }
            return chunk;
        }

        public void Destroy()
        {
            foreach (var p in Chunks)
            {
                GameObject.Destroy(p.Value.obj);
            }
            Chunks = new();
        }

        public void Build(Material material)
        {
            foreach (var p in Chunks)
            {
                var k = p.Key;
                var chunk = p.Value;

                if (chunk.Verts.Count == 0) continue;

                if (chunk.obj == null) chunk.obj = new GameObject($"{name} {i++}");

                var mesh = new Mesh();
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

                mesh.SetVertices(chunk.Verts.Select(v => v.pos).ToList());
                mesh.SetTriangles(chunk.Tris, 0);
                mesh.RecalculateBounds();

                if (!positionOnly)
                {
                    mesh.SetNormals(chunk.Verts.Select(v => v.normal.Value).ToList());
                    mesh.SetUVs(0, chunk.Verts.Select(v => v.uv0.Value).ToList());
                    mesh.SetUVs(1, chunk.Verts.Select(v => v.uv1.Value).ToList());
                }
                else
                    mesh.RecalculateNormals();
                mesh.RecalculateTangents();

                chunk.obj.AddComponent<MeshRenderer>().sharedMaterial = material;
                chunk.obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            }
        }

        private void HandleUpdated() => onUpdate(this);
    }

    public class Chunk
    {
        public List<Vertex> Verts { get; } = new List<Vertex>();
        public List<int> Tris { get; } = new List<int>();

        public GameObject obj = null;
    }
}
