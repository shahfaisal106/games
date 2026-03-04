using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;

public class WayBlock : MonoBehaviour
{
    [Header("Life Settings")]
    [SerializeField] private int life = 3; // Số mạng của WayBlock
    [SerializeField] private TextMeshPro lifeText; // TextMeshPro để hiển thị life

    public GameObject rendererObject;

    private int currentLife; // Life hiện tại

    private void Start()
    {
        // Initialize current life
        currentLife = life;

        // Update life text
        UpdateLifeText();
    }

    /// <summary>
    /// Giảm life của WayBlock
    /// </summary>
    public void DecreaseLife()
    {
        if (currentLife <= 0)
        {
            return; // Đã hết life, không làm gì
        }

        currentLife--;
        UpdateLifeText();

        // Tạo hiệu ứng bounce khi bị giảm life
        BounceRenderer(0.2f, 0.2f, 2);

        // Nếu life = 0, destroy block
        if (currentLife <= 0)
        {
            DestroyBlock();
        }
    }

    /// <summary>
    /// Cập nhật text hiển thị life
    /// </summary>
    private void UpdateLifeText()
    {
        if (lifeText != null)
        {
            lifeText.text = currentLife.ToString();
        }
    }

    /// <summary>
    /// Destroy block khi life = 0
    /// </summary>
    private void DestroyBlock()
    {
        Debug.Log($"WayBlock {gameObject.name} destroyed (life = 0)");

        // Có thể thêm animation hoặc effect trước khi destroy
        // StartCoroutine(DestroyAnimation());

        // Destroy block
        Destroy(gameObject);
    }

    /// <summary>
    /// Get current life
    /// </summary>
    public int GetCurrentLife()
    {
        return currentLife;
    }

    /// <summary>
    /// Set initial life (có thể gọi từ BoardManager khi spawn)
    /// </summary>
    public void SetLife(int newLife)
    {
        life = newLife;
        currentLife = life;
        UpdateLifeText();
    }

    /// <summary>
    /// Tạo hiệu ứng Bounce cho rendererObject
    /// </summary>
    /// <param name="duration">Thời gian bounce (mặc định 0.3s)</param>
    /// <param name="strength">Độ mạnh của bounce (mặc định 0.2f)</param>
    /// <param name="loops">Số lần loop hiệu ứng (mặc định 1, -1 = vô hạn)</param>
    public void BounceRenderer(float duration = 0.3f, float strength = 0.2f, int loops = 1)
    {
        if (rendererObject == null)
        {
            Debug.LogWarning("RendererObject is null! Cannot bounce.");
            return;
        }

        // Lưu scale ban đầu
        Vector3 originalScale = rendererObject.transform.localScale;

        // Tạo sequence để có thể loop toàn bộ hiệu ứng (scale up rồi về lại)
        Sequence bounceSequence = DOTween.Sequence();

        // Scale up
        bounceSequence.Append(rendererObject.transform.DOScale(originalScale * (1f + strength), duration * 0.5f)
            .SetEase(Ease.OutQuad));

        // Scale về lại ban đầu
        bounceSequence.Append(rendererObject.transform.DOScale(originalScale, duration * 0.5f)
            .SetEase(Ease.InQuad));

        // Set số lần loop
        bounceSequence.SetLoops(loops);
    }
}

