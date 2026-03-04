using UnityEngine;

public class Hole : MonoBehaviour
{
    [Header("Rotation Settings")]
    [SerializeField] private Transform holeTransform; // Transform cần quay (nếu null thì dùng transform của chính nó)
    [SerializeField] private float rotateSpeed = 90f; // Tốc độ quay (degrees per second)

    private void Awake()
    {
        // Nếu holeTransform chưa được gán, sử dụng transform của chính GameObject này
        if (holeTransform == null)
        {
            holeTransform = transform;
        }
    }

    private void Update()
    {
        // Quay tròn transform liên tục với tốc độ rotateSpeed
        if (holeTransform != null)
        {
            holeTransform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
        }
    }
}

