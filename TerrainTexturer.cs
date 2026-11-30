using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TerrainTexturer : MonoBehaviour
{
    [Header("Component References")]
    [SerializeField] private terrainGen terrainGen;
    [SerializeField] public Terrain terrain;

    [System.Serializable]
    public class TextureLayer
    {
        public Texture2D texture;
        public float tileSize = 6f;  // world units
        [Range(0, 1)] public float smoothness = 0.1f;

        [HideInInspector] public int layer;
    }

    [Header("Layers")]
    [SerializeField] private TextureLayer main;
    [SerializeField] private TextureLayer snow;

    [Header("Settings")]
    [SerializeField] private float snowHeight = 30f;

    public void Paint()
    {
        if (terrain == null)
        {
            Debug.LogError("Painter - no terrain assigned");
            return;
        }

        var data = terrain.terrainData;

        data.terrainLayers = new TerrainLayer[0];
        MakeLayers(new TextureLayer[] {
            main,
            snow
        });

        int alphaRes = data.alphamapResolution;
        int heightRes = data.heightmapResolution;

        float[,] heights = data.GetHeights(0, 0, heightRes, heightRes);
        float height = data.size.y;

        float[,,] alphas = data.GetAlphamaps(0, 0, alphaRes, alphaRes);

        for (int y = 0; y < alphaRes; y++)
        {
            float v = (float)y / (alphaRes - 1);

            for (int x = 0; x < alphaRes; x++)
            {
                float u = (float)x / (alphaRes - 1);

                float interHeight = TerrainTools.GetTerrainHeightLocalThreadSafe(heights, height, u, v);

                if (interHeight > snowHeight)
                {
                    PaintAlpha(alphas, x, y, snow.layer, 1);
                }
            }
        }

        data.SetAlphamaps(0, 0, alphas);
    }

    private void PaintAlpha(float[,,] alphas, int x, int y, int layer, float value)
    {
        value = Mathf.Clamp01(value);
        float remaining = 1 - value;

        for (int i = 0; i < alphas.GetLength(2); i++)
        {
            if (i != layer)
                alphas[y, x, i] *= remaining;
            else
                alphas[y, x, i] = value;
        }
    }

    private void MakeLayers(TextureLayer[] layers)
    {
        for (int i = 0; i < layers.Length; i++)
            layers[i].layer = i;

        terrain.terrainData.terrainLayers = layers.Select(layer => new TerrainLayer
        {
            diffuseTexture = layer.texture,
            smoothness = layer.smoothness,
            tileSize = new Vector2(layer.tileSize, layer.tileSize)
        }).ToArray();
    }
}