using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class BuildingTextureTest : MonoBehaviour
{
    [SerializeField] Material material;

    float floorHeight = 2;

    MeshFilter mFilter;
    MeshRenderer mRenderer;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mFilter = gameObject.AddComponent<MeshFilter>();
        mRenderer = gameObject.AddComponent<MeshRenderer>();
        mRenderer.sharedMaterial = material;

        List<Vertex> verts = new();
        List<int> tris = new();

        BuildBuilding(verts, tris);

        MakeMesh(verts, tris);
    }

    void MakeMesh(List<Vertex> verts, List<int> tris)
    {
        Mesh mesh = new Mesh();

        mesh.SetVertices(verts.Select(v => v.pos).ToList());
        mesh.SetTriangles(tris, 0);
        mesh.SetNormals(verts.Select(v => v.normal).ToList());
        mesh.SetUVs(0, verts.Select(v => v.uv0).ToList());
        mesh.SetUVs(1, verts.Select(v => v.uv1).ToList());

        mFilter.sharedMesh = mesh;
    }

    void BuildBuilding(List<Vertex> verts, List<int> tris)
    {
        MeshWall(new Vector3(1, 0, 0), new Vector3(-1, 0, 0), 1, verts, tris);
    }

    void MeshWall(Vector3 a, Vector3 b, int floors,
        List<Vertex> verts, List<int> tris)
    {
        Vector3 a1 = a + Vector3.up * floorHeight;
        Vector3 b1 = b + Vector3.up * floorHeight;

        Vector3 normal = Vector3.Cross(Vector3.up, b - a).normalized;

        int i = verts.Count;

        verts.Add(new Vertex(
            pos: a,
            normal: normal,
            uv0: new Vector2(0, 0),
            uv1: new Vector2(0, 0)
            ));

        verts.Add(new Vertex(
            pos: a1,
            normal: normal,
            uv0: new Vector2(0, 4),
            uv1: new Vector2(0, 0)
            ));

        verts.Add(new Vertex(
            pos: b1,
            normal: normal,
            uv0: new Vector2(2, 4),
            uv1: new Vector2(0, 0)
            ));

        verts.Add(new Vertex(
            pos: b,
            normal: normal,
            uv0: new Vector2(2, 0),
            uv1: new Vector2(0, 0)
            ));

        tris.Add(i);
        tris.Add(i + 1);
        tris.Add(i + 2);

        tris.Add(i);
        tris.Add(i + 2);
        tris.Add(i + 3);
    }

    private class Vertex
    {
        public Vertex(Vector3 pos, Vector3 normal, Vector2 uv0, Vector2 uv1)
        {
            this.pos = pos; this.normal = normal; this.uv0 = uv0; this.uv1 = uv1;
        }

        public Vector3 pos;
        public Vector3 normal;
        public Vector2 uv0;
        public Vector2 uv1;
    }
}
