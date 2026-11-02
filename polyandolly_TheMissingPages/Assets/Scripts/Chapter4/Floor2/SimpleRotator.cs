using UnityEngine;
namespace Chapter4.Floor2
{
    public class SimpleRotator : MonoBehaviour
    {
        public float rotationSpeed = 30f;
        public Vector3 axis = Vector3.up;
        private void Update() { transform.Rotate(axis, rotationSpeed * Time.deltaTime, Space.World); }
    }
}
