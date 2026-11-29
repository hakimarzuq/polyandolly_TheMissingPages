using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Chapter3.NetBuild
{
    /// <summary>
    /// Platform tempat jaring-jaring bangun ruang diletakkan.
    /// Memiliki cekungan (sunken well) di mana tepat 1 jaring diletakkan di dasarnya.
    /// Ketika jaring selesai dirangkai dan terbang, platform akan otomatis me-respawn jaring baru yang dibutuhkan.
    /// </summary>
    [DisallowMultipleComponent]
    public class NetBuildPlatform : MonoBehaviour
    {
        [Header("Platform Config")]
        [SerializeField] private string platformId = "A";
        [SerializeField] private Transform sunkenNetAnchor;
        [SerializeField] private float platformRadius = 4.0f;

        private NetBuildItem _currentItem;
        private Coroutine _respawnRoutine;

        public string PlatformId => platformId;
        public NetBuildItem CurrentItem => _currentItem;
        public Transform SunkenNetAnchor => sunkenNetAnchor;

        public void SetSunkenAnchor(Transform anchor)
        {
            sunkenNetAnchor = anchor;
        }

        public void ClearPlatform()
        {
            if (_respawnRoutine != null)
            {
                StopCoroutine(_respawnRoutine);
                _respawnRoutine = null;
            }

            if (_currentItem != null)
            {
                if (NetBuildMinigame.Instance != null)
                {
                    NetBuildMinigame.Instance.UnregisterItem(_currentItem);
                }
                Destroy(_currentItem.gameObject);
                _currentItem = null;
            }
        }

        public NetBuildItem SpawnSingleNet(NetBuildShape shape, GameObject prefab)
        {
            ClearPlatform();

            if (prefab == null)
            {
                Debug.LogWarning($"[NetBuildPlatform {platformId}] Prefab untuk {shape} tidak ditemukan!");
                return null;
            }

            Vector3 spawnPos = (sunkenNetAnchor != null) ? sunkenNetAnchor.position : (transform.position + new Vector3(0f, 0.05f, 0f));
            Quaternion spawnRot = (sunkenNetAnchor != null) ? sunkenNetAnchor.rotation : Quaternion.identity;

            GameObject netGo = Instantiate(prefab, spawnPos, spawnRot, transform);
            netGo.name = $"Net_{shape}_{platformId}";

            NetBuildItem item = netGo.GetComponent<NetBuildItem>();
            if (item == null) item = netGo.AddComponent<NetBuildItem>();

            item.Initialize(shape);
            item.AttachInteractUI(5.0f);

            item.OnFoldCompleted += HandleItemFoldCompleted;
            _currentItem = item;

            if (NetBuildMinigame.Instance != null)
            {
                NetBuildMinigame.Instance.RegisterSingleItem(item);
            }

            return item;
        }

        private void HandleItemFoldCompleted(NetBuildItem item)
        {
            if (_currentItem == item)
            {
                _currentItem = null;
            }

            if (gameObject.activeInHierarchy)
            {
                if (_respawnRoutine != null) StopCoroutine(_respawnRoutine);
                _respawnRoutine = StartCoroutine(RespawnRoutine());
            }
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(1.2f);

            if (NetBuildPhaseController.Instance != null)
            {
                NetBuildPhaseController.Instance.RequestPlatformRespawn(this);
                if (Application.isPlaying)
                {
                    PolyAndOlly.Audio.AudioManager.Library?.ch3NetRespawnPop?.PlayAt(transform.position, 0.78f);
                }
            }
        }
    }
}
