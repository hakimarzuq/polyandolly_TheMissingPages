using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Chapter3.HouseAssembly
{
    /// <summary>
    /// Pengelola soket pintu dan jendela pada struktur rumah.
    /// Memverifikasi pemasangan 2 jendela dan 1 pintu oleh Player 1.
    /// </summary>
    public class HouseSocketManager : MonoBehaviour
    {
        [Header("Sockets")]
        [SerializeField] private Transform socketWindow1;
        [SerializeField] private Transform socketWindow2;
        [SerializeField] private Transform socketDoor;

        [Header("Events")]
        public UnityEvent OnHouseCompleted;

        public static event System.Action OnHouseFullyAssembled;

        public bool IsHouseComplete => _window1Snapped && _window2Snapped && _doorSnapped;

        private bool _window1Snapped = false;
        private bool _window2Snapped = false;
        private bool _doorSnapped = false;

        private void OnTriggerEnter(Collider other)
        {
            var part = other.GetComponent<HousePart>();
            if (part != null && !part.IsSnapped)
            {
                HandlePartSnap(part);
            }
        }

        private void HandlePartSnap(HousePart part)
        {
            if (part.PartType == HousePartType.Door)
            {
                if (!_doorSnapped && socketDoor != null)
                {
                    _doorSnapped = true;
                    part.SnapToSocket(socketDoor);
                    Debug.Log("[HouseSocketManager] Pintu berhasil dipasang ke rumah!");
                    CheckCompletion();
                }
            }
            else if (part.PartType == HousePartType.Window)
            {
                if (!_window1Snapped && socketWindow1 != null)
                {
                    _window1Snapped = true;
                    part.SnapToSocket(socketWindow1);
                    Debug.Log("[HouseSocketManager] Jendela 1 berhasil dipasang ke rumah!");
                    CheckCompletion();
                }
                else if (!_window2Snapped && socketWindow2 != null)
                {
                    _window2Snapped = true;
                    part.SnapToSocket(socketWindow2);
                    Debug.Log("[HouseSocketManager] Jendela 2 berhasil dipasang ke rumah!");
                    CheckCompletion();
                }
            }
        }

        private void CheckCompletion()
        {
            if (IsHouseComplete)
            {
                Debug.Log("[HouseSocketManager] RUMAH LENGKAP DENGAN 2 JENDELA DAN 1 PINTU! SIAP DIPINDAHKAN KE CONVEYOR OLEH CRANE.");
                OnHouseCompleted?.Invoke();
                OnHouseFullyAssembled?.Invoke();
            }
        }
    }
}
