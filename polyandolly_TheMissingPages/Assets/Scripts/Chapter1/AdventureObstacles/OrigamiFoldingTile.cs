using System.Collections;
using UnityEngine;
using PolyAndOlly.Player;

namespace Chapter1.AdventureObstacles
{
    /// <summary>
    /// Ubin jembatan kertas origami Zona 5 yang terbuka melipat saat didekati pemain
    /// dan terlipat sementara setelah diinjak lama (lalu kembali membuka agar tidak soft-lock).
    /// </summary>
    public class OrigamiFoldingTile : MonoBehaviour
    {
        [SerializeField] private Transform foldPivot;
        [SerializeField] private Collider tileCollider;
        [SerializeField] private float unfoldTriggerDistance = 12f;
        [SerializeField] private float standCollapseDelay = 3.0f;
        [SerializeField] private float reformDelay = 2.2f;

        private bool _isUnfolded = false;
        private bool _isCollapsed = false;
        private float _stepTimer = 0f;
        private bool _hasPlayerStepping = false;

        public void Configure(Transform pivot, Collider col)
        {
            foldPivot = pivot;
            tileCollider = col;
            if (foldPivot != null) foldPivot.localRotation = Quaternion.Euler(-82f, 0f, 0f);
            if (tileCollider != null) tileCollider.enabled = false;
        }

        private void Update()
        {
            if (foldPivot == null) return;

            if (!_isUnfolded && !_isCollapsed)
            {
                var players = PolyAndOlly.Core.RuntimeEntityRegistry.GetPlayers();
                float distSqr = unfoldTriggerDistance * unfoldTriggerDistance;
                for (int i = 0; i < players.Count; i++)
                {
                    if (players[i] != null && (players[i].transform.position - transform.position).sqrMagnitude <= distSqr)
                    {
                        _isUnfolded = true;
                        if (tileCollider != null) tileCollider.enabled = true;
                        break;
                    }
                }
            }

            if (_isUnfolded && !_isCollapsed && _hasPlayerStepping)
            {
                _stepTimer += Time.deltaTime;
                if (_stepTimer >= standCollapseDelay)
                {
                    StartCoroutine(CollapseAndReformRoutine());
                }
            }

            Quaternion target = (_isUnfolded && !_isCollapsed)
                ? Quaternion.identity
                : Quaternion.Euler(-82f, 0f, 0f);

            foldPivot.localRotation = Quaternion.Slerp(foldPivot.localRotation, target, Time.deltaTime * 8f);
        }

        private IEnumerator CollapseAndReformRoutine()
        {
            _isCollapsed = true;
            if (tileCollider != null) tileCollider.enabled = false;
            yield return new WaitForSeconds(reformDelay);
            _isCollapsed = false;
            _stepTimer = 0f;
            _hasPlayerStepping = false;
            if (tileCollider != null) tileCollider.enabled = true;
        }

        private void OnCollisionStay(Collision collision)
        {
            if (collision.collider.GetComponentInParent<BasePlayerController>() != null)
            {
                _hasPlayerStepping = true;
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            if (collision.collider.GetComponentInParent<BasePlayerController>() != null)
            {
                _hasPlayerStepping = false;
            }
        }
    }
}
