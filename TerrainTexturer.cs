using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System;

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
    [SerializeField] private TextureLayer rock;
    [SerializeField] private TextureLayer snow;

    [Header("Settings")]
    [SerializeField] private float snowHeightLeast = 40f;
    [SerializeField] private float snowHeightMax = 50f;
    [SerializeField] private float snowHeightVariation = 10f;
    [SerializeField] private float rockSlopeLeast = 25f;
    [SerializeField] private float rockSlopeMax = 60f;


    // stop terrain layers from being garbage collected
    TextureLayer[] layers = new TextureLayer[0];

    public void Paint()
    {
        if (terrain == null)
        {
            Debug.LogError("Painter - no terrain assigned");
            return;
        }

        var data = terrain.terrainData;

        MakeLayers(data, new TextureLayer[] {
            main,
            rock,
            snow
        });

        int alphaRes = data.alphamapResolution;
        int heightRes = data.heightmapResolution;

        float[,] heights = data.GetHeights(0, 0, heightRes, heightRes);
        float height = data.size.y;

        float[,,] alphas = data.GetAlphamaps(0, 0, alphaRes, alphaRes);

        var snowSeed = UnityEngine.Random.Range(0f, 1000f);

        for (int y = 0; y < alphaRes; y++)
        {
            float v = (float)y / (alphaRes - 1);

            for (int x = 0; x < alphaRes; x++)
            {
                float u = (float)x / (alphaRes - 1);

                // Mountain rock

                float mx = (u * (heightRes - 1) + terrainGen.offset.x) / terrainGen.mountainScale;
                float my = (v * (heightRes - 1) + terrainGen.offset.y) / terrainGen.mountainScale;
                float mountainMask = terrainGen.mountainMask(mx, my);

                float slope = data.GetSteepness(u, v);

                float rockAmount = Mathf.InverseLerp(
                    rockSlopeLeast*(1-mountainMask), rockSlopeMax*(1-mountainMask), slope
                    );

                PaintAlpha(alphas, x, y, rock.layer, rockAmount);

                // Snow
                float sampleHeight = TerrainTools.GetTerrainHeightLocalThreadSafe(
                    heights, height, u, v);

                float snowOffsetFrequency = data.size.x * 0.04f;

                float snowOffset = (Mathf.PerlinNoise(snowSeed + u * snowOffsetFrequency, snowSeed + v * snowOffsetFrequency) - 0.5f) * snowHeightVariation;


                float snowAmount = Mathf.SmoothStep(0, 1,
                    Mathf.InverseLerp(
                        snowHeightLeast+snowOffset, 
                        snowHeightMax+snowOffset, 
                        sampleHeight
                        )
                    );


                PaintAlpha(alphas, x, y, snow.layer, snowAmount);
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

    private void MakeLayers(TerrainData data, TextureLayer[] newLayers)
    {
        data.terrainLayers = new TerrainLayer[0];
        layers = newLayers;

        for (int i = 0; i < newLayers.Length; i++)
            newLayers[i].layer = i;

        terrain.terrainData.terrainLayers = newLayers.Select(layer => new TerrainLayer
        {
            diffuseTexture = layer.texture,
            smoothness = layer.smoothness,
            tileSize = new Vector2(layer.tileSize, layer.tileSize)
        }).ToArray();
    }
}