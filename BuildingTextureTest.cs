using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class BuildingTextureTest : MonoBehaviour
{
    [SerializeField] Material material;

    [SerializeField] Style buildingStyle = Style.Test1;
    [SerializeField] float floorHeight = 2;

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
        int floors = 1;

        float a = 0; // foundation base height
        float b = 1; // foundation top height
        float c = b + floors * floorHeight; // wall top height

        MeshWall(new Vector2(1, 1), new Vector2(-1, 1), a, b, c, verts, tris, buildingStyle);
        MeshWall(new Vector2(-1, -1), new Vector2(1, -1), a, b, c, verts, tris, buildingStyle);
        MeshWall(new Vector2(1, -1), new Vector2(1, 1), a, b, c, verts, tris, buildingStyle);
        MeshWall(new Vector2(-1, 1), new Vector2(-1, -1), a, b, c, verts, tris, buildingStyle);

        MeshRoof(
            new Vector3(-1, c, 1),
            new Vector3(1, c, 1),
            new Vector3(1, c, -1),
            new Vector3(-1, c, -1),
            verts, tris, buildingStyle);
    }

    void MeshRoof(Vector3 a, Vector3 b, Vector3 c, Vector3 d, List<Vertex> verts, List<int> tris,
        Style style)
    {
        Vector3 normal = Vector3.up;

        int i = verts.Count;

        Vector3 uv1 = new(
            (int)style, 
            (int)Region.Roof
            );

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

    void MeshWall(Vector2 a, Vector2 b, float foundationBaseHeight, float foundationTopHeight, float wallTopHeight,
        List<Vertex> verts, List<int> tris, Style style)
    {
        // Base verts that are at the bottom of the foundation.
        // The intention is that one of these will clip the terrain, instead of using more vertices
        // to follow the terrain exactly.
        Vector3 a1 = new(a.x, foundationBaseHeight, a.y);
        Vector3 b1 = new(b.x, foundationBaseHeight, b.y);

        // Verts that are at the top of the foundation.
        Vector3 a2 = new(a.x, foundationTopHeight, a.y);
        Vector3 b2 = new(b.x, foundationTopHeight, b.y);

        // Verts that are at the top of the wall.
        Vector3 a3 = new(a.x, wallTopHeight, a.y);
        Vector3 b3 = new(b.x, wallTopHeight, b.y);

        Vector3 normal = Vector3.Cross(Vector3.up, b1 - a1).normalized;

        MeshWallQuad(a1, a2, b2, b1, verts, tris, normal, style, Region.Foundation); // foundation
        MeshWallQuad(a2, a3, b3, b2, verts, tris, normal, style, Region.Wall); // main wall
    }

    void MeshWallQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
        List<Vertex> verts, List<int> tris, Vector3 normal, Style style, Region region)
    {
        int i = verts.Count;

        Vector2 uv1 = new((int)style, (int)region);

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

    public enum Style
    {
        Test1 = 0,
        Test2 = 1,
    }

    public enum Region
    {
        Foundation = 0,
        Wall = 1,
        Roof = 2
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
