using UnityEngine;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace CityGen
{

    // This script coordinates the city blueprint and 3d generation under one call point

    public class CityBuilder : MonoBehaviour
    {
        [SerializeField] private City3DGen gen;

        [SerializeField] private CitySettings settings;

        [SerializeField] private int tileSize = 1;
        [SerializeField] private int floorHeight = 1;

        [SerializeField] private Transform cityPosition;

        void Awake()
        {
            gen.ApplySettings(tileSize, floorHeight);
        }

        public async Task Build(Terrain terrain)
        {
            var data = terrain.terrainData;
            var res = data.heightmapResolution;

            Vector3 terrOrigin = terrain.transform.position;
            Vector3 terrSize = data.size;

            Vector3 cityCentre = (cityPosition != null) ? 
                new Vector3(
                    cityPosition.position.x,
                    0,
                    cityPosition.position.z) :
                new Vector3(
                    terrOrigin.x + terrSize.x * 0.5f,
                    0,
                    terrOrigin.z + terrSize.z * 0.5f);

            Vector3 cityOrigin = cityCentre - new Vector3(
                settings.Width * tileSize * 0.5f,
                0,
                settings.Width * tileSize * 0.5f);

            // Creating non-unity vars for worker thread (unity API can only be used on main thread)
            (float x, float z) terrBoundMin = (terrOrigin.x, terrOrigin.z);
            (float x, float z) terrBoundMax = (terrOrigin.x + terrSize.x, terrOrigin.z + terrSize.z);
            (float x, float y) cityOrigin2D = (cityOrigin.x, cityOrigin.z);

            var heights = data.GetHeights(0, 0, res, res);

            // This is called by BlueprintGenerator during Generate (called on worker thread)
            settings.IsBlocked = (x, y) =>
            {
                float worldX = cityOrigin2D.x + (x + 0.5f) * tileSize;
                float worldZ = cityOrigin2D.y + (y + 0.5f) * tileSize;

                if (worldX < terrBoundMin.x ||
                    worldX > terrBoundMax.x ||
                    worldZ < terrBoundMin.z ||
                    worldZ > terrBoundMax.z)
                    return true;

                if (TerrainTools.GetTerrainHeightThreadSafe(heights, terrSize.x, terrSize.y, terrBoundMin, worldX, worldZ) > 30)
                    return true;

                return false;
            };

            // Push blueprint generation onto worker thread so it doesn't lag the simulator
            CityMap blueprint = await Task.Run(() => 
                BlueprintGenerator.Generate(settings));

            gen.Consume(blueprint, terrain, heights, cityCentre);
        }
    }
}
