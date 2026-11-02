using UnityEngine;
using Chapter1.Common;

namespace Chapter4.Floor2
{
    /// <summary>
    /// Satu balok grid 1x1 m, VERSI SCALE (bukan naik posisi).
    /// Status: Idle -> Warning (berkedip merah 2 detik) -> ScalingUp (scale Y membesar sangat cepat, alas tetap di bawah, atasnya menjulang ke atap) -> Hold 1 detik -> ScalingDown (scale kembali ke 1).
    /// Alas balok tetap di bottomY = startY - 0.5, jadi kesan naik itu dari tingginya yang membesar, bukan posisinya yang pindah.
    /// Mati: pemain masih di atas balok saat scale sudah >= killScale (atas balok >= 22.5, kepala hampir mentok atap y23.75), langsung KillAndRespawn bersama pasangannya (Co-op Chained Together).
    /// </summary>
    public class RisingGridBlock : MonoBehaviour
    {
        public int gridX;
        public int gridZ;
        public Material normalMaterial;
        public Material warningMaterial;
        public float warningDuration = 2f;
        public float scaleSpeed = 28f;
        public float maxScale = 9f;
        public float killScale = 7f;

        public bool IsIdle { get { return _state == 0; } }

        private int _state = 0;
        private float _timer = 0f;
        private float _blinkTimer = 0f;
        private bool _blinkOn = false;
        private float _startY;
        private float _bottomY;
        private Renderer _rend;
        private Transform _poly;
        private Transform _olly;
        private bool _killedThisRise = false;

        private void Awake()
        {
            InitializeBottomY();
            _rend = GetComponent<Renderer>();
            EnsurePlayersFound();
        }

        public void InitializeBottomY()
        {
            _startY = transform.position.y;
            _bottomY = _startY - 0.5f * transform.localScale.y;
        }

        public void ConfigureTargets(Transform poly, Transform olly)
        {
            _poly = poly;
            _olly = olly;
        }

        private void EnsurePlayersFound()
        {
            if (_poly == null) { var poly = GameObject.Find("Poly"); if (poly != null) _poly = poly.transform; }
            if (_olly == null) { var olly = GameObject.Find("Olly"); if (olly != null) _olly = olly.transform; }
        }

        public void StartWarning()
        {
            if (_state != 0) return;
            _state = 1; _timer = 0f; _blinkTimer = 0f; _blinkOn = false;
        }

        private void ApplyScale(float s)
        {
            transform.localScale = new Vector3(1f, s, 1f);
            transform.position = new Vector3(transform.position.x, _bottomY + s * 0.5f, transform.position.z);
        }

        private void Update()
        {
            if (_state == 1)
            {
                _timer += Time.deltaTime; _blinkTimer += Time.deltaTime;
                if (_blinkTimer >= 0.25f)
                {
                    _blinkTimer = 0f;
                    _blinkOn = !_blinkOn;
                    if (_rend != null) _rend.sharedMaterial = _blinkOn ? warningMaterial : normalMaterial;
                }
                if (_timer >= warningDuration)
                {
                    _state = 2;
                    _timer = 0f;
                    _killedThisRise = false;
                    if (_rend != null) _rend.sharedMaterial = warningMaterial;
                }
            }
            else if (_state == 2)
            {
                float oldTop = _bottomY + transform.localScale.y;
                float ns = transform.localScale.y + scaleSpeed * Time.deltaTime;
                if (ns >= maxScale) { ns = maxScale; _state = 3; _timer = 0f; }
                ApplyScale(ns);
                float newTop = _bottomY + ns;
                float deltaY = newTop - oldTop;

                LiftRiders(deltaY, newTop);

                if (!_killedThisRise && ns >= killScale)
                {
                    _killedThisRise = true;
                    CheckKill();
                }
            }
            else if (_state == 3)
            {
                _timer += Time.deltaTime;
                if (_timer >= 1f) { _state = 4; }
            }
            else if (_state == 4)
            {
                float ns = transform.localScale.y - scaleSpeed * Time.deltaTime;
                if (ns <= 1f)
                {
                    ns = 1f;
                    _state = 0;
                    if (_rend != null) _rend.sharedMaterial = normalMaterial;
                    transform.position = new Vector3(transform.position.x, _startY, transform.position.z);
                }
                ApplyScale(ns);
                if (_state == 0) transform.position = new Vector3(transform.position.x, _startY, transform.position.z);
            }
        }

        public void LiftRiders(float deltaY, float newTop)
        {
            if (deltaY <= 0.0001f) return;
            EnsurePlayersFound();

            Transform[] players = new Transform[] { _poly, _olly };
            foreach (var p in players)
            {
                if (p == null) continue;

                // Check horizontal bounds of this 1x1m block
                if (Mathf.Abs(p.position.x - transform.position.x) <= 0.65f &&
                    Mathf.Abs(p.position.z - transform.position.z) <= 0.65f)
                {
                    // Check if player's feet are on or near the rising top surface
                    float playerY = p.position.y;
                    if (playerY >= (newTop - deltaY - 0.5f) && playerY <= (newTop + 1.2f))
                    {
                        Vector3 targetPos = new Vector3(p.position.x, newTop, p.position.z);
                        p.position = targetPos;
                        var rb = p.GetComponent<Rigidbody>();
                        if (rb != null)
                        {
                            rb.position = targetPos;
                            float desiredUpVel = deltaY / Mathf.Max(Time.deltaTime, 0.001f);
                            SetUpwardVelocity(rb, desiredUpVel);
                            NotifyChainLifter(rb);
                        }
                    }
                }
            }
        }

        private void SetUpwardVelocity(Rigidbody rb, float upVel)
        {
            if (rb == null || rb.isKinematic) return;
#if UNITY_6000_0_OR_NEWER
            Vector3 v = rb.linearVelocity;
            rb.linearVelocity = new Vector3(v.x, Mathf.Max(v.y, upVel), v.z);
#else
            Vector3 v = rb.velocity;
            rb.velocity = new Vector3(v.x, Mathf.Max(v.y, upVel), v.z);
#endif
        }

        private CoopChainController _cachedChainCtrl;
        private void NotifyChainLifter(Rigidbody rb)
        {
            if (rb == null) return;
            if (_cachedChainCtrl == null)
            {
                _cachedChainCtrl = Object.FindAnyObjectByType<CoopChainController>();
            }
            if (_cachedChainCtrl != null)
            {
                _cachedChainCtrl.NotifyExternalLift(rb, 0.35f);
            }
        }

        public void CheckKill()
        {
            float top = _bottomY + transform.localScale.y;
            EnsurePlayersFound();

            Transform[] players = new Transform[] { _poly, _olly };
            foreach (var p in players)
            {
                if (p == null) continue;
                if (Mathf.Abs(p.position.x - transform.position.x) < 0.65f &&
                    Mathf.Abs(p.position.z - transform.position.z) < 0.65f &&
                    p.position.y > top - 1f && p.position.y < top + 2f)
                {
                    int pNum = p.name.Contains("2") || p.name.ToLower().Contains("dolly") ? 2 : 1;
                    Debug.LogWarning("[RisingGrid] Player " + p.name + " terjepit atap di balok " + gridX + "," + gridZ);
                    
                    // Eksekusi kematian pemain yang terjepit atap
                    PlayerRespawnSystem.KillAndRespawn(p.gameObject, pNum);

                    // Sesuai mekanik Chained Together: rekan ikut mati bersama (Co-op Wipe)
                    var partner = (p == _poly) ? _olly : _poly;
                    if (partner != null)
                    {
                        int partnerNum = (pNum == 1) ? 2 : 1;
                        Debug.LogWarning("[RisingGrid] Rekan " + partner.name + " ikut mati co-op.");
                        PlayerRespawnSystem.KillAndRespawn(partner.gameObject, partnerNum);
                    }
                }
            }
        }
    }
}
