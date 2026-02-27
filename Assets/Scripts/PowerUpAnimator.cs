using UnityEngine;

public class PowerUpAnimator : MonoBehaviour
{
    [Header("Animation Settings")]
    public Sprite[] animationFrames; // Drag your 3 sprites here
    public float framesPerSecond = 6f; // How fast it cycles

    private SpriteRenderer spriteRenderer;
    private int currentFrame;
    private float timer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (animationFrames.Length == 0) return;

        timer += Time.deltaTime;

        // If enough time has passed, move to the next sprite
        if (timer >= 1f / framesPerSecond)
        {
            timer = 0;
            currentFrame = (currentFrame + 1) % animationFrames.Length;
            spriteRenderer.sprite = animationFrames[currentFrame];
        }
    }
}