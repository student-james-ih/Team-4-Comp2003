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
        MeshWall(new Vector3(1, 0, 1), new Vector3(-1, 0, 1), 1, verts, tris);
        MeshWall(new Vector3(-1, 0, -1), new Vector3(1, 0, -1), 1, verts, tris);
        MeshWall(new Vector3(1, 0, -1), new Vector3(1, 0, 1), 1, verts, tris);
        MeshWall(new Vector3(-1, 0, 1), new Vector3(-1, 0, -1), 1, verts, tris);

        MeshRoof(
            new Vector3(-1, 2, 1),
            new Vector3(1, 2, 1),
            new Vector3(1, 2, -1),
            new Vector3(-1, 2, -1),
            verts, tris);
    }

    void MeshRoof(Vector3 a, Vector3 b, Vector3 c, Vector3 d, List<Vertex> verts, List<int> tris)
    {
        Vector3 normal = Vector3.up;

        int i = verts.Count;

        float style = 0;
        float region = 1;

        Vector3 uv1 = new(style, region);

        verts.Add(new Vertex(
            pos: a,
            normal: normal,
            uv0: new Vector2(0, 0),
            uv1: uv1
            ));

        verts.Add(new Vertex(
            pos: b,
            normal: normal,
            uv0: new Vector2(0, 1),
            uv1: uv1
            ));

        verts.Add(new Vertex(
            pos: c,
            normal: normal,
            uv0: new Vector2(1, 1),
            uv1: uv1
            ));

        verts.Add(new Vertex(
            pos: d,
            normal: normal,
            uv0: new Vector2(1, 0),
            uv1: uv1
            ));

        tris.Add(i);
        tris.Add(i + 1);
        tris.Add(i + 2);

        tris.Add(i);
        tris.Add(i + 2);
        tris.Add(i + 3);
    }

    void MeshWall(Vector3 a, Vector3 b, int floors,
        List<Vertex> verts, List<int> tris)
    {
        Vector3 a1 = a + floors * floorHeight * Vector3.up;
        Vector3 b1 = b + floors * floorHeight * Vector3.up;

        Vector3 normal = Vector3.Cross(Vector3.up, b - a).normalized;

        MeshWallQuad(a, a1, b1, b, verts, tris, normal);
    }

    void MeshWallQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
        List<Vertex> verts, List<int> tris, Vector3 normal)
    {
        int i = verts.Count;

        float style = 0; // 2nd style 
        float region = 0; // 1st region in that style

        Vector2 uv1 = new(style, region);

        verts.Add(new Vertex(
            pos: a,
            normal: normal,
            uv0: new Vector2(0, 0),
            uv1: uv1
            ));

        verts.Add(new Vertex(
            pos: b,
            normal: normal,
            uv0: new Vector2(0, 1),
            uv1: uv1
            ));

        verts.Add(new Vertex(
            pos: c,
            normal: normal,
            uv0: new Vector2(1, 1),
            uv1: uv1
            ));

        verts.Add(new Vertex(
            pos: d,
            normal: normal,
            uv0: new Vector2(1, 0),
            uv1: uv1
            ));

        tris.Add(i);
        tris.Add(i + 1);
        tris.Add(i + 2);

        tris.Add(i);
        tris.Add(i + 2);
        tris.Add(i + 3);
    }

    /*
    private void MeshQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, List<Vertex> verts, List<int> tris,
        Vector2 uv1, Vector3? normal = null, bool flipWinding = false)
    {
        if (normal == null)
            normal = Vector3.Cross(b - d, c - a);

        if (flipWinding)
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal.Value) < 0f)
                (d, b) = (b, d); // 'flip winding'

        int i = verts.Count;

        verts.Add(new Vertex(
            pos: a,
            normal: normal.Value,
            uv0: new Vector2(0, 0),
            uv1: uv1
            ));

        verts.Add(new Vertex(
            pos: b,
            normal: normal.Value,
            uv0: new Vector2(0, 1),
            uv1: uv1
            ));

        verts.Add(new Vertex(
            pos: c,
            normal: normal.Value,
            uv0: new Vector2(1, 1),
            uv1: uv1
            ));

        verts.Add(new Vertex(
            pos: d,
            normal: normal.Value,
            uv0: new Vector2(1, 0),
            uv1: uv1
            ));


        tris.Add(i);
        tris.Add(i + 1);
        tris.Add(i + 2);

        tris.Add(i);
        tris.Add(i + 2);
        tris.Add(i + 3);
    }
    */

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
