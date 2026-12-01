using UnityEngine;

public sealed class SimpleSpriteFx : MonoBehaviour
{
    private SpriteRenderer sr;
    private Sprite[] frames;
    private float fps = 18f;
    private int idx;
    private float t;

    public void Init(Sprite[] frames, float fps)
    {
        this.frames = frames;
        this.fps = Mathf.Max(0.01f, fps);
        idx = 0;
        t = 0f;

        if (sr == null)
            sr = GetComponent<SpriteRenderer>();

        if (sr != null && this.frames != null && this.frames.Length > 0)
            sr.sprite = this.frames[0];
    }

    private void Awake()
    {
        if (sr == null)
            sr = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0 || sr == null)
        {
            Destroy(gameObject);
            return;
        }

        t += Time.unscaledDeltaTime;
        float frameDuration = 1f / Mathf.Max(0.01f, fps);
        while (t >= frameDuration)
        {
            t -= frameDuration;
            idx++;
            if (idx >= frames.Length)
            {
                Destroy(gameObject);
                return;
            }

            sr.sprite = frames[idx];
        }
    }
}
