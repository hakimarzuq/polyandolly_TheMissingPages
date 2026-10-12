using UnityEngine;

namespace Chapter5.Laser
{
    public enum CapsuleButtonType
    {
        Add100,
        Add10,
        Add1,
        Reset,
        SubmitOpen
    }

    /// <summary>
    /// Tombol fisik di tanah/konsol terminal kapsul.
    /// Ketika diinjak oleh pemain (Player 1 atau Player 2),
    /// tombol akan sedikit turun dan memicu aksi di CapsuleVolumePuzzleManager.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CapsuleTerminalButton : MonoBehaviour
    {
        [Header("Button Configuration")]
        [SerializeField] private CapsuleVolumePuzzleManager puzzleManager;
        [SerializeField] private CapsuleButtonType buttonType = CapsuleButtonType.Add1;
        [SerializeField] private string playerTag = "Player";

        [Header("Visual Press Animation")]
        [SerializeField] private Transform buttonCap;
        [SerializeField] private float pressDepth = 0.08f;
        [SerializeField] private float moveSpeed = 8f;

        private Vector3 _unpressedLocalPos;
        private Vector3 _pressedLocalPos;
        private bool _isPressed = false;

        private void Awake()
        {
            if (buttonCap == null) buttonCap = transform;

            _unpressedLocalPos = buttonCap.localPosition;
            _pressedLocalPos = _unpressedLocalPos - new Vector3(0f, pressDepth, 0f);

            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void Update()
        {
            Vector3 target = _isPressed ? _pressedLocalPos : _unpressedLocalPos;
            buttonCap.localPosition = Vector3.MoveTowards(buttonCap.localPosition, target, moveSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isPressed) return;
            if (!IsValidPlayer(other)) return;

            _isPressed = true;
            TriggerAction();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_isPressed) return;
            if (!IsValidPlayer(other)) return;

            _isPressed = false;
        }

        private bool IsValidPlayer(Collider col)
        {
            return string.IsNullOrEmpty(playerTag) || col.CompareTag(playerTag) || col.transform.root.CompareTag(playerTag);
        }

        private void TriggerAction()
        {
            if (puzzleManager == null) return;

            switch (buttonType)
            {
                case CapsuleButtonType.Add100:
                    puzzleManager.AddVolume(100);
                    break;
                case CapsuleButtonType.Add10:
                    puzzleManager.AddVolume(10);
                    break;
                case CapsuleButtonType.Add1:
                    puzzleManager.AddVolume(1);
                    break;
                case CapsuleButtonType.Reset:
                    puzzleManager.ResetVolume();
                    break;
                case CapsuleButtonType.SubmitOpen:
                    puzzleManager.TrySubmitOpenCapsule();
                    break;
            }
        }
    }
}
