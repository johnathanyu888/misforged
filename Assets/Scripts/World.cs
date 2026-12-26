using UnityEngine;

/// How awake the world is. Each area goes from 0 (moonlit) to 1 (sunrise); winning a round sets a target and it fades there.
[ExecuteAlways]
public class World : MonoBehaviour
{
    [Range(0, 1)] public float courtyard, valley, sky;
    [Range(0, 1.5f)] public float fire = 1;
    public float fadeSeconds = 6;
    static readonly int Wake = Shader.PropertyToID("_MfWake");
    Vector4 now;

    void OnEnable() => Shader.SetGlobalVector(Wake, now = Target);
    Vector4 Target => new(courtyard, valley, sky, fire);
    void Update()
    {
        now = Application.isPlaying ? Vector4.MoveTowards(now, Target, Time.deltaTime / fadeSeconds) : Target;
        Shader.SetGlobalVector(Wake, now);
    }
}
