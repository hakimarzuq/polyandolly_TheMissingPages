using UnityEngine;

namespace Chapter2.Farmland
{
    public enum GrassShape
    {
        Square,
        Triangle
    }

    /// <summary>
    /// Petak lempengan rumput hasil cetakan GrassCraftingMachine.
    /// Memiliki bentuk (Persegi / Segitiga) dan nilai luas (Area).
    /// Dapat diangkat Telekinesis (Player 1) untuk di-snap ke lahan.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CraftedGrass : MonoBehaviour
    {
        [Header("Grass Specifications")]
        [SerializeField] private GrassShape shape = GrassShape.Square;
        [SerializeField] private int areaValue = 4;
        [SerializeField] private bool isSnapped;

        public GrassShape Shape => shape;
        public int AreaValue => areaValue;
        public bool IsSnapped => isSnapped;

        private Rigidbody _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void Initialize(GrassShape grassShape, int area)
        {
            shape = grassShape;
            areaValue = area;

            if (shape == GrassShape.Square)
            {
                // Jika persegi, hitung dimensi proporsional misal sqrt(area) atau skala representatif
                float side = Mathf.Sqrt(areaValue);
                if (side < 1f) side = 1f;
                transform.localScale = new Vector3(side, 0.2f, side);
            }
            else
            {
                // Jika segitiga siku-siku / prisma
                float side = Mathf.Sqrt(areaValue * 2f);
                transform.localScale = new Vector3(side, 0.2f, side);
            }
        }

        public void SnapToGrid()
        {
            isSnapped = true;
            _rb.isKinematic = true;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;

            // Efek visual rumput hijau subur
            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = new Color(0.2f, 0.75f, 0.2f);
            }
        }
    }
}
