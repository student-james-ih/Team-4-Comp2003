using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityGen
{
    public class CityLODManager : MonoBehaviour
    {
        [SerializeField] private new Camera camera;

        public static event Action Updated;

        public static CityLODManager Instance { get; private set; }

        public ChunkGrid BuildingChunks;
        public ChunkGrid StreetChunks;

        private void Awake()
        {
            if (Instance == null)
                Instance = this;
            else
                Destroy(this);

            BuildingChunks = new ChunkGrid("buildings");

            StreetChunks = new ChunkGrid("streets", positionOnly: true,
            onUpdate: grid =>
            {
                foreach (var pair in grid.Chunks)
                {
                    var chunk = pair.Value;
                    var (x, z) = pair.Key;

                    var centre = new Vector3(
                        x + grid.GridSize*0.5f, 
                        0, 
                        z + grid.GridSize*0.5f);

                    float cameraDistance = Vector3.Distance(centre, camera.transform.position);
                    float lift = Mathf.InverseLerp(0, 100, cameraDistance);

                    var pos = chunk.obj.transform.position;
                    chunk.obj.transform.position = new Vector3(pos.x, lift, pos.z);
                }
            });
        }

        private void LateUpdate()
        {
            Updated?.Invoke();
        }
    }
}