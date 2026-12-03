using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static UnityEngine.Rendering.DebugUI;

public class TerrainTexturer : MonoBehaviour
{
    [Header("Component References")]
    [SerializeField] private terrainGen terrainGen;
    [SerializeField] public Terrain terrain;

    [System.Serializable]
    public class TextureLayer
    {
        public Texture2D texture;
        public Texture2D normal;
        public float tileSize = 6f;  // world units
        [Range(0, 1)] public float normalStrength;
        [Range(0, 1)] public float smoothness = 0.1f;

        [HideInInspector] public int layer;
    }

    // TEST
    [SerializeField] private bool activePainting = false;
    private bool first = true;
    private float timeSinceLastPaint = 0;
    //

    [Header("Layers")]
    [SerializeField] private TextureLayer mainA;
    [SerializeField] private TextureLayer mainB;
    [SerializeField] private TextureLayer rockA;
    [SerializeField] private TextureLayer rockB;
    [SerializeField] private TextureLayer snow;

    [Header("Rock")]
    [Tooltip("Terrain angle where rock begins to generate")]
    [SerializeField] private float rockSlopeLeast = 25f;
    [Tooltip("Terrain angle where texture becomes completely rock")]
    [SerializeField] private float rockSlopeMax = 60f;

    [Header("Snow")]
    [SerializeField] private float snowHeightLeast = 40f;
    [SerializeField] private float snowHeightMax = 50f;
    [SerializeField] private float snowHeightVariation = 10f;
    [SerializeField] private float snowHeightVariationFrequency = 0.04f;

    [Tooltip("Terrain angle where snow can no longer generate")]
    [SerializeField] private float snowAngleLeast = 85f;

    [Tooltip("Terrain angle where snow can fully generate")]
    [SerializeField] private float snowAngleMax = 45f;

    private void LateUpdate()
    {
        timeSinceLastPaint += Time.deltaTime;
        if (activePainting && timeSinceLastPaint > 1)
        {
            Paint();
            timeSinceLastPaint = 0;
        }
    }

    public void Paint()
    {
        if (terrain == null)
        {
            Debug.LogError("Painter - no terrain assigned");
            return;
        }

        var data = terrain.terrainData;

        // TEST
        if (first)
        {
            //data.size = new Vector3(1000, 150, 1000);
            //data.size *= 100;
            //snowHeightVariationFrequency /= 100;
            first = false;
        }
        //

        MakeLayers(data, new TextureLayer[] {
            mainA,
            mainB,
            rockA,
            rockB,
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

                // Blend mainB texture into ground before applying other textures
                PaintAlpha(alphas, x, y, mainB.layer, 0.5f);


                float slope = data.GetSteepness(u, v);

                // Mountain rock

                float mx = (u * (heightRes - 1) + terrainGen.offset.x) / terrainGen.mountainScale;
                float my = (v * (heightRes - 1) + terrainGen.offset.y) / terrainGen.mountainScale;
                float mountainMask = terrainGen.mountainMask(mx, my);

                float rockAmount = Mathf.InverseLerp(
                    rockSlopeLeast*(1-mountainMask), rockSlopeMax*(1-mountainMask), slope
                    );

                PaintDualAlphas(alphas, x, y, rockA.layer, rockAmount*0.5f, rockB.layer, rockAmount * 0.5f);

                // Snow

                float sampleHeight = TerrainTools.GetTerrainHeightLocalThreadSafe(
                    heights, height, u, v);

                float snowOffsetFrequency = data.size.x * snowHeightVariationFrequency;

                float snowOffset = (Mathf.PerlinNoise(snowSeed + u * snowOffsetFrequency, snowSeed + v * snowOffsetFrequency) - 0.5f) * snowHeightVariation;

                float snowAmount = Mathf.SmoothStep(0, 1,
                    Mathf.InverseLerp(
                        snowHeightLeast+snowOffset, 
                        snowHeightMax+snowOffset, 
                        sampleHeight
                        )
                    );

                snowAmount *= Mathf.SmoothStep(0, 1, 
                    Mathf.InverseLerp(snowAngleLeast, snowAngleMax, slope));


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
    private void PaintDualAlphas(float[,,] alphas, int x, int y, int layer1, float value1, int layer2, float value2)
    {
        value1 = Mathf.Clamp01(value1);
        value2 = Mathf.Clamp01(value2);

#if UNITY_EDITOR
        if (value1 + value2 > 1) Debug.LogWarning("alpha paint values exceed 1");
#endif

        float remaining = 1 - (value1 + value2);

        for (int i = 0; i < alphas.GetLength(2); i++)
        {
            if (i == layer1)
                alphas[y, x, i] = value1;
            else if (i == layer2)
                alphas[y, x, i] = value2;
            else
                alphas[y, x, i] *= remaining;
        }
    }

    private void MakeLayers(TerrainData data, TextureLayer[] newLayers)
    {
        data.terrainLayers = new TerrainLayer[0];

        for (int i = 0; i < newLayers.Length; i++)
            newLayers[i].layer = i;

        terrain.terrainData.terrainLayers = newLayers.Select(layer => new TerrainLayer
        {
            diffuseTexture = layer.texture,
            normalMapTexture = layer.normal,
            smoothness = layer.smoothness,
            normalScale = layer.normalStrength,
            tileSize = new Vector2(layer.tileSize, layer.tileSize),
        }).ToArray();
    }
}