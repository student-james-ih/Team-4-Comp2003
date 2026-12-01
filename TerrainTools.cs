using UnityEngine;

public class TerrainTools
{
    /// <summary>
    /// Returns sampled terrain height from heightmap at (worldX, worldZ)
    /// </summary>
    /// <param name="terrain">Terrain component to sample from</param>
    /// <param name="heights">height map of terrain component</param>
    /// <param name="worldX">x world position to sample from</param>
    /// <param name="worldZ">z world position to sample from</param>
    /// <returns></returns>
    public static float GetTerrainHeight(Terrain terrain, float[,] heights, float worldX, float worldZ)
    {
        var data = terrain.terrainData;
        var pos = terrain.GetPosition();
        return GetTerrainHeightThreadSafe(
            heights, data.size.x, data.size.y, (pos.x, pos.z), worldX, worldZ);
    }

    /// <summary>
    /// z
    /// </summary>
    /// <param name="heights">height map of terrain</param>
    /// <param name="terrainSize">horizontal size of terrain</param>
    /// <param name="terrainHeight">vertical size of terrain</param>
    /// <param name="terrainOrigin">position of terrain</param>
    /// <param name="worldX">x world position of sample point</param>
    /// <param name="worldZ">z world position of sample point</param>
    /// <returns></returns>
    public static float GetTerrainHeightThreadSafe(
        float[,] heights, float terrainSize, float terrainHeight,
        (float x, float z) terrainOrigin,
        float worldX, float worldZ)
    {
        float localX = worldX - terrainOrigin.x;
        float localZ = worldZ - terrainOrigin.z;

        float fractionalX = localX / terrainSize;
        float fractionalZ = localZ / terrainSize;

        return GetTerrainHeightLocalThreadSafe(heights, terrainHeight, fractionalX, fractionalZ);
    }

    /// <summary>
    /// returns the interpolated height of the heightmap at local fractional point (u, v), scaled by h
    /// </summary>
    /// <param name="heights">2D height map with values 0-1</param>
    /// <param name="h">real height to scale interpolated heightmap value by</param>
    /// <param name="u">local x point on height map from 0-1</param>
    /// <param name="v">local y point on height map from 0-1</param>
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
