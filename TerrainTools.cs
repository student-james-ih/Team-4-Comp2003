using UnityEngine;

public class TerrainTools
{
    public static float GetTerrainHeight(Terrain terrain, float[,] heights, float worldX, float worldZ)
    {
        var data = terrain.terrainData;
        var pos = terrain.GetPosition();
        return GetTerrainHeightThreadSafe(
            heights, data.size.x, data.size.y, (pos.x, pos.z), worldX, worldZ);
    }

    public static float GetTerrainHeightThreadSafe(
        float[,] heights, float terrainSize, float terrainHeight,
        (float x, float y) terrainOrigin,
        float worldX, float worldZ)
    {
        int res = heights.GetLength(0);

        float localX = worldX - terrainOrigin.x;
        float resX = (localX / terrainSize) * (res - 1);
        if (resX < 0) resX = 0;

        float localZ = worldZ - terrainOrigin.y;
        float resZ = (localZ / terrainSize) * (res - 1);
        if (resZ < 0) resZ = 0;

        int xA = (int)(resX);
        int zA = (int)(resZ);

        int xB = Mathf.Min(xA + 1, res - 1);
        int zB = Mathf.Min(zA + 1, res - 1);

        // heights is indexed [z, x]

        float hAA = heights[zA, xA];
        float hBA = heights[zB, xA];
        float hAB = heights[zA, xB];
        float hBB = heights[zB, xB];

        float lerpX1 = Mathf.Lerp(hAA, hAB, resX - xA);
        float lerpX2 = Mathf.Lerp(hBA, hBB, resX - xA);
        float lerpZ = Mathf.Lerp(lerpX1, lerpX2, resZ - zA);

        return lerpZ * terrainHeight;
    }

    /// <summary>
    /// returns the interpolated height of the heightmap at local fractional point (u, v), scaled by h
    /// </summary>
    /// <param name="heights">2D height map with values 0-1</param>
    /// <param name="h">real height to scale interpolated heightmap value by</param>
    /// <param name="u">local x coordinate on height map from 0-1</param>
    /// <param name="v">local y coordinate on height map from 0-1</param>
    /// <returns></returns>
    public static float GetTerrainHeightLocalThreadSafe(float[,] heights, float h, float u, float v)
    {
        if (u < 0 || u > 1 || v < 0 || v > 1) return 0;

        int res = heights.GetLength(0); // this arr is always square

        float uF = (u * (res - 1));
        float vF = (v * (res - 1));

        int uA = (int)uF;
        int vA = (int)vF;

        int uB = Mathf.Min(uA + 1, res - 1);
        int vB = Mathf.Min(vA + 1, res - 1);

        float uT = uF - uA;
        float vT = vF - vA;

        float lerp1 = Mathf.Lerp(heights[vA, uA], heights[vA, uB], uT);
        float lerp2 = Mathf.Lerp(heights[vB, uA], heights[vB, uB], uT);

        return Mathf.Lerp(lerp1, lerp2, vT) * h;
    }
}
