using System.Collections;
using UnityEngine;
using Chapter1.Common;
using PolyAndOlly.Audio;
using PolyAndOlly.Player;
using PolyAndOlly.VFX;

namespace Chapter2.Obstacles
{
    /// <summary>
    /// Patahan Es Langit-Langit Goa Es (Chapter 2):
    /// Saat dipicu oleh pemain masuk ke zona di bawahnya:
    ///   1. Telegraph (0.85s): es bergoyang keras, suara retak, serbuk es berjatuhan, dan ring cyan menyala di lantai.
    ///   2. Plunge: meluncur jatuh menancap ke lantai gua & mendorong pemain jika tertabrak.
    ///   3. Regrow: menancap sejenak lalu tumbuh kembali di langit-langit gua.
    /// </summary>
    public class FallingIcicleHazard : MonoBehaviour
    {
        [Header("Drop Geometry")]
        [SerializeField] private Transform icicleVisual;
        [SerializeField] private Transform telegraphRing;
        [SerializeField] private float ceilingY = 10.6f;
        [SerializeField] private float floorY = 3.5f;

        [Header("Timing & Impact")]
        [SerializeField] private float warningDuration = 0.85f;
        [SerializeField] private float gravityAccel = 28f;
        [SerializeField] private float impactRadius = 2.0f;
        [SerializeField] private float lingerOnFloorDuration = 0.85f;
        [SerializeField] private float regrowDuration = 3.2f;
        [SerializeField] private bool killPlayerOnHit = true;
        [SerializeField] private float knockbackSpeed = 9.5f;
        [SerializeField] private float knockbackUp = 4.5f;

        private bool _isBusy = false;
        private Vector3 _ceilingLocalPos;
        private Vector3 _ringBaseScale;
        private readonly System.Collections.Generic.HashSet<BasePlayerController> _hitThisDrop = new System.Collections.Generic.HashSet<BasePlayerController>();

        public void Configure(Transform visual, Transform ring, float ceilY, float groundY, float warnSec = 0.85f)
        {
            icicleVisual = visual;
            telegraphRing = ring;
            ceilingY = ceilY;
            floorY = groundY;
            warningDuration = warnSec;
            InitPositions();
        }

        private void Awake()
        {
            InitPositions();
        }

        private void InitPositions()
        {
            if (icicleVisual != null)
            {
                _ceilingLocalPos = new Vector3(0f, ceilingY - transform.position.y, 0f);
                icicleVisual.localPosition = _ceilingLocalPos;
            }
            if (telegraphRing != null)
            {
                _ringBaseScale = telegraphRing.localScale;
                telegraphRing.position = new Vector3(transform.position.x, floorY + 0.05f, transform.position.z);
                telegraphRing.gameObject.SetActive(false);
            }
        }

        public void TriggerDropSequence()
        {
            if (_isBusy || !gameObject.activeInHierarchy) return;
            StartCoroutine(DropRoutine());
        }

        private IEnumerator DropRoutine()
        {
            _isBusy = true;

            if (telegraphRing != null)
            {
                telegraphRing.position = new Vector3(transform.position.x, floorY + 0.05f, transform.position.z);
                telegraphRing.gameObject.SetActive(true);
            }
            if (AudioManager.Library != null && AudioManager.Library.ch2IceBoulderCrack != null)
                AudioManager.Library.ch2IceBoulderCrack.PlayAt(new Vector3(transform.position.x, ceilingY, transform.position.z), 0.72f);

            // 1. Telegraph shake & glowing warning ring pulse
            float elapsed = 0f;
            while (elapsed < warningDuration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, warningDuration));
                if (icicleVisual != null)
                {
                    float jx = Mathf.Sin(Time.time * 42f) * (0.06f + u * 0.10f);
                    float jz = Mathf.Cos(Time.time * 38f) * (0.06f + u * 0.10f);
                    icicleVisual.localPosition = _ceilingLocalPos + new Vector3(jx, -u * 0.25f, jz);
                }
                if (telegraphRing != null)
                {
                    float pulse = 0.75f + 0.35f * Mathf.Sin(Time.time * 16f);
                    telegraphRing.localScale = new Vector3(_ringBaseScale.x * (0.4f + 0.6f * u) * pulse, _ringBaseScale.y, _ringBaseScale.z * (0.4f + 0.6f * u) * pulse);
                }
                if (Random.value < Time.deltaTime * 10f)
                    VFXManager.PlaySnowStepPuff(new Vector3(transform.position.x, ceilingY - 1.4f, transform.position.z), 0.75f);
                yield return null;
            }

            // 2. Fall plunge under gravity until reaching floorY
            _hitThisDrop.Clear();
            float curWorldY = ceilingY - 0.25f;
            float vy = 0f;
            // Mesh tip extends down to local y=-2.47 from top anchor y=0; land at floorY+1.85 so spear stabs cleanly into snow floor
            float targetFloorY = floorY + 1.85f;
            while (curWorldY > targetFloorY)
            {
                vy += gravityAccel * Time.deltaTime;
                curWorldY = Mathf.Max(targetFloorY, curWorldY - vy * Time.deltaTime);
                if (icicleVisual != null)
                    icicleVisual.position = new Vector3(transform.position.x, curWorldY, transform.position.z);
                if (killPlayerOnHit)
                    CheckFatalPlayerStrike(new Vector3(transform.position.x, curWorldY - 1.25f, transform.position.z), impactRadius * 0.78f, allowHeightWindow: 2.2f);
                yield return null;
            }

            // 3. Floor impact: shatter SFX/VFX & kill (or knockback) any player standing in danger radius
            Vector3 impactPt = new Vector3(transform.position.x, floorY + 0.25f, transform.position.z);
            if (AudioManager.Library != null && AudioManager.Library.ch2IceBoulderShatter != null)
                AudioManager.Library.ch2IceBoulderShatter.PlayAt(impactPt, 0.9f);
            VFXManager.PlaySnowImpactBurst(impactPt, 1.55f);
            VFXManager.PlayOrigamiDebris(impactPt + Vector3.up * 0.4f, new Color(0.55f, 0.90f, 0.98f), 1.35f, impactPt);
            GameFeelManager.AddCameraTrauma(0.32f, impactPt, 24f, PlayerType.Poly);

            if (killPlayerOnHit)
            {
                CheckFatalPlayerStrike(impactPt, impactRadius, allowHeightWindow: 3.2f);
            }
            else
            {
                var players = FindObjectsByType<BasePlayerController>(FindObjectsSortMode.None);
                for (int i = 0; i < players.Length; i++)
                {
                    var p = players[i];
                    if (p == null || p.IsMountedVehicle) continue;
                    Vector3 d = p.transform.position - impactPt;
                    float dHoriz = new Vector2(d.x, d.z).magnitude;
                    if (dHoriz <= impactRadius && Mathf.Abs(d.y) < 3.2f)
                    {
                        Vector3 push = (new Vector3(d.x, 0f, d.z).sqrMagnitude > 0.01f ? new Vector3(d.x, 0f, d.z).normalized : Vector3.right);
                        p.ApplyKnockback(push * knockbackSpeed + Vector3.up * knockbackUp, 0.30f);
                    }
                }
            }

            if (telegraphRing != null) telegraphRing.gameObject.SetActive(false);
            yield return new WaitForSeconds(lingerOnFloorDuration);

            // 4. Hide briefly & regrow cleanly back up at the cavern ceiling
            if (icicleVisual != null)
            {
                icicleVisual.gameObject.SetActive(false);
                icicleVisual.localPosition = _ceilingLocalPos;
            }
            yield return new WaitForSeconds(Mathf.Max(0.4f, regrowDuration - lingerOnFloorDuration));

            if (icicleVisual != null)
            {
                Vector3 endScale = icicleVisual.localScale;
                icicleVisual.localScale = endScale * 0.1f;
                icicleVisual.gameObject.SetActive(true);
                float t = 0f;
                while (t < 0.35f)
                {
                    t += Time.deltaTime;
                    icicleVisual.localScale = Vector3.Lerp(endScale * 0.1f, endScale, Mathf.Clamp01(t / 0.35f));
                    yield return null;
                }
                icicleVisual.localScale = endScale;
            }

            _isBusy = false;
        }

        private void CheckFatalPlayerStrike(Vector3 hazardWorldPos, float radius, float allowHeightWindow)
        {
            if (PolyAndOlly.Core.DeveloperModeManager.IsGodMode) return;
            var players = FindObjectsByType<BasePlayerController>(FindObjectsSortMode.None);
            for (int i = 0; i < players.Length; i++)
            {
                var p = players[i];
                if (p == null || !p.gameObject.activeInHierarchy || p.IsMountedVehicle || _hitThisDrop.Contains(p)) continue;
                Vector3 d = p.transform.position - hazardWorldPos;
                float dHoriz = new Vector2(d.x, d.z).magnitude;
                if (dHoriz <= radius && Mathf.Abs(d.y) <= allowHeightWindow)
                {
                    _hitThisDrop.Add(p);
                    int pNum = p.Type == PlayerType.Olly ? 2 : 1;
                    PlayerRespawnSystem.KillAndRespawn(p.gameObject, pNum, null);
                }
            }
        }
    }
}
