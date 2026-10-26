using System.Collections.Generic;
using UnityEngine;

namespace Chapter2.Catapult
{
    /// <summary>
    /// Tempat tumpukan batu amunisi (Ammo Pile).
    /// Menghasilkan batu baru jika batu di sekitar arena berkurang agar amunisi tidak habis.
    /// </summary>
    public class CatapultAmmoDispenser : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [SerializeField] private GameObject boulderPrefab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private int maxActiveBoulders = 3;
        [SerializeField] private float checkInterval = 2.5f;

        private readonly List<CatapultBoulder> _spawnedBoulders = new List<CatapultBoulder>();
        private float _nextCheckTime;

        private void Start()
        {
            SpawnInitialBoulders();
        }

        private void Update()
        {
            if (Time.time >= _nextCheckTime)
            {
                _nextCheckTime = Time.time + checkInterval;
                MaintainBoulders();
            }
        }

        private void SpawnInitialBoulders()
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                spawnPoints = new Transform[] { transform };
            }

            for (int i = 0; i < spawnPoints.Length && i < maxActiveBoulders; i++)
            {
                SpawnBoulderAt(spawnPoints[i].position);
            }
        }

        private void MaintainBoulders()
        {
            // Bersihkan referensi null (batu yang sudah hancur/meledak)
            _spawnedBoulders.RemoveAll(b => b == null || b.State == BoulderState.Launched);

            if (_spawnedBoulders.Count < maxActiveBoulders)
            {
                int needed = maxActiveBoulders - _spawnedBoulders.Count;
                for (int i = 0; i < needed; i++)
                {
                    Transform sp = spawnPoints[Random.Range(0, spawnPoints.Length)];
                    Vector3 spawnPos = sp.position + Vector3.up * 0.5f + Random.insideUnitSphere * 0.5f;
                    spawnPos.y = Mathf.Max(spawnPos.y, 0.5f);
                    SpawnBoulderAt(spawnPos);
                }
            }
        }

        private void SpawnBoulderAt(Vector3 position)
        {
            GameObject boulderObj;

            if (boulderPrefab != null)
            {
                boulderObj = Instantiate(boulderPrefab, position, Quaternion.identity);
            }
            else
            {
                // Fallback: Buat batu bundar primitif
                boulderObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                boulderObj.name = "CatapultBoulder";
                boulderObj.transform.position = position;
                boulderObj.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);

                var rb = boulderObj.AddComponent<Rigidbody>();
                rb.mass = 10f;

                var rend = boulderObj.GetComponent<Renderer>();
                if (rend != null) rend.material.color = new Color(0.45f, 0.45f, 0.45f);
            }

            var comp = boulderObj.GetComponent<CatapultBoulder>();
            if (comp == null)
            {
                comp = boulderObj.AddComponent<CatapultBoulder>();
            }

            // Tandai tag agar dapat diangkat telekinesis Player 2 (Olly)
            boulderObj.tag = "Telekinesable";

            var interactUI = PolyAndOlly.UI.InteractableUI.EnsureAttached(boulderObj, PolyAndOlly.Lobby.ActionPromptType.TelekinesisGrab, "Angkat Batu", 5.0f);
            if (interactUI != null)
            {
                interactUI.TargetPlayer = PolyAndOlly.UI.PromptTargetPlayer.OllyOnly;
            }

            _spawnedBoulders.Add(comp);
        }
    }
}
