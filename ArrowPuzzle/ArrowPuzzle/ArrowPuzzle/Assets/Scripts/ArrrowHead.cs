using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArrrowHead : MonoBehaviour
{
    public ArrowComponent arrow;
    // Get parent ArrowComponent

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (arrow == null)
        {
            return;
        }

        // Kiểm tra va chạm với Hole (tag = "Hole")
        if (other.CompareTag("Hole"))
        {
            // Arrow head va chạm với Hole - co lại và destroy
            Debug.Log($"Arrow {arrow.gameObject.name} head collided with Hole. Shrinking and destroying...");
            arrow.ShrinkAndDestroy();
            return;
        }

        // Kiểm tra va chạm với Wall (tag = "Wall")
        if (other.CompareTag("Wall"))
        {
            // Arrow head va chạm với Wall - Stop và Return
            Debug.Log($"Arrow {arrow.gameObject.name} head collided with Wall. Stopping and returning...");
            WayBlock wayBlock = other.GetComponent<WayBlock>();
            if (wayBlock != null)
            {
                wayBlock.BounceRenderer(0.2f, 0.2f, 2);
            }
            arrow.Stop();
            arrow.Return();
            return;
        }

        // Kiểm tra xem arrow hiện tại có đang moving không
        if (!arrow.IsMoving())
        {
            return; // Arrow hiện tại không moving, không xử lý
        }

        // Kiểm tra xem collider kia có phải là ArrowComponent không
        ArrowComponent otherArrow = other.GetComponent<ArrowComponent>();
        if (otherArrow == null)
        {
            // Nếu không phải ArrowComponent, có thể là EdgeCollider2D của arrow khác
            // Tìm ArrowComponent trong parent của other
            otherArrow = other.GetComponentInParent<ArrowComponent>();
        }

        if (otherArrow == null)
        {
            return; // Không phải arrow, không xử lý
        }

        // Kiểm tra xem arrow kia có đang đứng yên không
        if (otherArrow.IsMoving())
        {
            return; // Arrow kia cũng đang moving, không xử lý
        }

        // Arrow đang moving chạm với arrow đang đứng yên
        // Stop và Return arrow hiện tại
        Debug.Log($"Arrow {arrow.gameObject.name} (moving) collided with Arrow {otherArrow.gameObject.name} (stopped). Stopping and returning...");
        // Play collision sound
        // Play a random collision sound from snakeCollisionClip array
        if (SoundManager.Instance.snakeCollisionClip != null && SoundManager.Instance.snakeCollisionClip.Length > 0)
        {
            int randomIndex = UnityEngine.Random.Range(0, SoundManager.Instance.snakeCollisionClip.Length);
            SoundManager.Instance.PlaySFX(SoundManager.Instance.snakeCollisionClip[randomIndex]);
        }
        //HapticPatterns.PlayPreset(HapticPatterns.PresetType.HeavyImpact);

        // Decrease life and update UI
        if (GameManager.Instance != null && GameManager.Instance.uiManager != null && GameManager.Instance.uiManager.GameUI != null)
        {
            GameManager.Instance.uiManager.GameUI.DecreaseLife();
        }
        otherArrow.GetDamage();
        arrow.Stop();
        arrow.Return();
    }
}
