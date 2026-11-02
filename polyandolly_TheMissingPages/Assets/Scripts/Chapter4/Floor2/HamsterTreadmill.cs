using UnityEngine;
using System.Collections.Generic;

namespace Chapter4.Floor2
{
    // Hamster treadmill v2: ring HANYA berputar kalau ada pemain yang benar-benar
    // sedang jalan/lari di dalam trigger. Berdiri diam = ring melambat sampai berhenti
    // dan charge tidak bertambah. Kecepatan putar sebanding dengan kecepatan jalan pemain.
    public class HamsterTreadmill : MonoBehaviour
    {
        public Transform wheelTransform;
        public TextMesh percentText;
        public Transform[] glassFills;
        public float chargeRatePerPlayer = 12f;
        public float ringRadius = 2.2f;
        public float minMoveSpeed = 0.3f;
        public float maxSpinSpeed = 180f;
        public float spinAccel = 240f;
        private float _charge = 0f;
        private bool _isComplete = false;
        private float _currentSpin = 0f;
        private readonly HashSet<GameObject> _players = new HashSet<GameObject>();
        public float ChargePercent => _charge;
        public bool IsComplete => _isComplete;
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) _players.Add(other.gameObject);
        }
        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player")) _players.Remove(other.gameObject);
        }
        private void Update()
        {
            int movingCount = 0;
            float totalSpeed = 0f;
            foreach (var p in _players)
            {
                if (p == null) continue;
                Rigidbody rb = p.GetComponent<Rigidbody>();
                if (rb == null) continue;
                Vector3 v = rb.linearVelocity;
                float speed = new Vector3(v.x, 0f, v.z).magnitude;
                if (speed > minMoveSpeed)
                {
                    movingCount++;
                    totalSpeed += speed;
                }
            }
            float avgSpeed = movingCount > 0 ? totalSpeed / movingCount : 0f;
            float targetSpin = movingCount > 0 ? Mathf.Clamp(avgSpeed / ringRadius * Mathf.Rad2Deg, 0f, maxSpinSpeed) : 0f;
            _currentSpin = Mathf.MoveTowards(_currentSpin, targetSpin, spinAccel * Time.deltaTime);
            if (wheelTransform != null && _currentSpin > 0.01f)
            {
                wheelTransform.Rotate(0f, 0f, -_currentSpin * Time.deltaTime, Space.Self);
            }
            if (_isComplete) return;
            if (movingCount > 0)
            {
                _charge = Mathf.Clamp(_charge + movingCount * chargeRatePerPlayer * Time.deltaTime, 0f, 100f);
                if (_charge >= 100f)
                {
                    _charge = 100f;
                    _isComplete = true;
                    if (percentText != null) percentText.text = "HAMSTER: 100% - BATERAI TERISI!";
                    foreach (var f in glassFills) if (f != null) f.gameObject.SetActive(true);
                    Debug.Log("[HamsterTreadmill] 100%! Selang kaca terisi.");
                    return;
                }
            }
            if (percentText != null)
            {
                if (_players.Count > 0 && movingCount == 0) percentText.text = "HAMSTER: " + _charge.ToString("F0") + "% - JALAN DULU!";
                else percentText.text = "HAMSTER: " + _charge.ToString("F0") + "%";
            }
        }
    }
}
