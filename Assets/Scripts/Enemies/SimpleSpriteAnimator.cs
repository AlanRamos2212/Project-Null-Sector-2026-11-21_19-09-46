using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SimpleSpriteAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(0.01f)] private float framesPerSecond = 8f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool playOnAwake = true;

    private SpriteRenderer sr;
    private int index;
    private float timer;
    private bool playing;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (playOnAwake)
            Play();
    }

    private void Update()
    {
        if (!playing || sr == null || frames == null || frames.Length == 0 || framesPerSecond <= 0f)
            return;

        timer += Time.deltaTime;
        float frameDuration = 1f / framesPerSecond;
        while (timer >= frameDuration)
        {
            timer -= frameDuration;
            AdvanceFrame();
            if (!playing)
                break;
        }
    }

    private void AdvanceFrame()
    {
        if (frames == null || frames.Length == 0)
            return;

        int nextIndex = index + 1;
        if (nextIndex >= frames.Length)
        {
            if (loop)
            {
                nextIndex = 0;
            }
            else
            {
                index = frames.Length - 1;
                sr.sprite = frames[index];
                playing = false;
                return;
            }
        }

        index = nextIndex;
        if (frames[index] != null)
            sr.sprite = frames[index];
    }

    public void Play()
    {
        if (frames == null || frames.Length == 0)
        {
            playing = false;
            return;
        }

        index = Mathf.Clamp(index, 0, frames.Length - 1);
        timer = 0f;
        playing = true;
        if (sr != null && frames[index] != null)
            sr.sprite = frames[index];
    }

    public void Stop()
    {
        playing = false;
    }

    public void SetFrames(Sprite[] newFrames, float fps, bool shouldLoop)
    {
        frames = newFrames;
        framesPerSecond = Mathf.Max(0.01f, fps);
        loop = shouldLoop;
        index = 0;
        timer = 0f;

        if (sr == null)
            sr = GetComponent<SpriteRenderer>();

        if (frames == null || frames.Length == 0)
        {
            playing = false;
            return;
        }

        if (sr != null && frames[0] != null)
            sr.sprite = frames[0];

        if (playOnAwake || playing)
            playing = true;
    }
}
