using System.Collections.Generic;
using UnityEngine;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Jembatan petak berpola ritmis bergaya Biped 2 (dengan bar penanda kuning terang).
    /// Memberi waktu tumpang tindih aman antar grup A & B serta kedipan peringatan 0.8s sebelum nonaktif.
    /// </summary>
    public class TimingPatternTilesObstacle : MonoBehaviour
    {
        [System.Serializable]
        public class PatternTile
        {
            public Transform tileRoot;
            public Renderer barIndicatorRenderer;
            public Collider solidCollider;
            public bool isGroupA = true;
            public float restY;
        }

        [Header("Cycle Timing")]
        [SerializeField] private float halfCycleSeconds = 2.6f;
        [SerializeField] private float overlapWindowSeconds = 0.7f;
        [SerializeField] private float warningBlinkSeconds = 0.75f;
        [SerializeField] private List<PatternTile> tiles = new List<PatternTile>();

        private Color _safeColor = new Color(1.0f, 0.84f, 0.14f);
        private Color _warnColor = new Color(1.0f, 0.35f, 0.18f);
        private Color _offColor = new Color(0.24f, 0.24f, 0.28f);

        public void Configure(List<PatternTile> tileList, float halfCycle = 2.6f)
        {
            tiles = tileList ?? new List<PatternTile>();
            halfCycleSeconds = halfCycle;
            foreach (var t in tiles)
            {
                if (t.tileRoot != null) t.restY = t.tileRoot.localPosition.y;
            }
        }

        private void Awake()
        {
            foreach (var t in tiles)
            {
                if (t.tileRoot != null) t.restY = t.tileRoot.localPosition.y;
            }
        }

        private void Update()
        {
            float period = Mathf.Max(2.0f, halfCycleSeconds * 2f);
            float tMod = Mathf.Repeat(Time.time, period);

            // Group A aktif di [0 .. halfCycle + overlap], Group B aktif di [halfCycle .. period] & [0 .. overlap]
            bool aActive = tMod <= (halfCycleSeconds + overlapWindowSeconds);
            bool bActive = (tMod >= (halfCycleSeconds - overlapWindowSeconds)) || (tMod <= overlapWindowSeconds * 0.5f);

            bool aWarn = aActive && tMod > (halfCycleSeconds + overlapWindowSeconds - warningBlinkSeconds);
            bool bWarn = bActive && tMod > (period - warningBlinkSeconds);

            float blink = (Mathf.Sin(Time.time * 22f) > 0f) ? 1f : 0.25f;

            for (int i = 0; i < tiles.Count; i++)
            {
                var tile = tiles[i];
                bool active = tile.isGroupA ? aActive : bActive;
                bool warn = tile.isGroupA ? aWarn : bWarn;

                if (tile.solidCollider != null)
                {
                    tile.solidCollider.enabled = active;
                }

                if (tile.tileRoot != null)
                {
                    Vector3 lp = tile.tileRoot.localPosition;
                    float targetY = active ? tile.restY : tile.restY - 0.55f;
                    lp.y = Mathf.Lerp(lp.y, targetY, Time.deltaTime * 10f);
                    tile.tileRoot.localPosition = lp;
                }

                if (tile.barIndicatorRenderer != null)
                {
                    Color col = !active ? _offColor : (warn ? Color.Lerp(_offColor, _warnColor, blink) : _safeColor);
                    Material m = Application.isPlaying ? tile.barIndicatorRenderer.material : tile.barIndicatorRenderer.sharedMaterial;
                    if (m != null)
                    {
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                        m.color = col;
                        if (m.HasProperty("_EmissionColor"))
                        {
                            m.EnableKeyword("_EMISSION");
                            m.SetColor("_EmissionColor", active ? col * (warn ? 1.4f : 1.1f) : Color.black);
                        }
                    }
                }
            }
        }
    }
}
