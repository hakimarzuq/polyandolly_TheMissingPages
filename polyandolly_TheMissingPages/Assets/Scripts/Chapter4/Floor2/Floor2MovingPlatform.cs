using UnityEngine;
namespace Chapter4.Floor2
{
    /// <summary>
    /// Platform obby yang bergerak bolak-balik (ping-pong) di satu sumbu.
    /// Mirip SimpleRotator, tapi translasi, bukan rotasi. Tidak ada sistem baru:
    /// posisi = posisi awal + sumbu * sin(waktu * kecepatan) * jarak.
    /// Pemain cukup menunggu platform mendekat, lalu lompat ke atasnya / melewatinya.
    /// </summary>
    public class Floor2MovingPlatform : MonoBehaviour
    {
        public Vector3 moveAxis = Vector3.right;
        public float moveDistance = 4f;
        public float moveSpeed = 1f;
        private Vector3 _startPos;
        private void Awake() { _startPos = transform.position; }
        private void Update()
        {
            transform.position = _startPos + moveAxis.normalized * Mathf.Sin(Time.time * moveSpeed) * moveDistance;
        }
    }
}
