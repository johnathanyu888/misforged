using UnityEngine;

[ExecuteAlways]
public class World : MonoBehaviour
{
    [Range(0, 1)] public float courtyard, valley, sky;
    [Range(0, 1.5f)] public float fire = 1;
    public float fadeSeconds = 6;
    static readonly int Wake = Shader.PropertyToID("_MfWake");
    Vector4 now;

    static readonly Vector4[] Steps = { new(0, 0, 0, 1), new(.05f, 0, 0, 1.1f), new(.10f, .05f, .02f, 1.15f), new(.14f, .13f, .05f, 1.15f), new(.20f, .18f, .08f, 1.2f), new(.25f, .28f, .12f, 1.2f), new(.32f, .34f, .18f, 1.25f), new(.42f, .58f, .32f, 1.25f), new(1, 1, 1, 1.3f) };
    // shortcut: whole areas brighten together. Lighting torches, windows and the bell tower one by one needs each marked in the map models.
    public void Woken(int beaten) { var s = Steps[Mathf.Clamp(beaten, 0, 8)]; (courtyard, valley, sky, fire) = (s.x, s.y, s.z, s.w); }

    void OnEnable() => Shader.SetGlobalVector(Wake, now = Target);
    Vector4 Target => new(courtyard, valley, sky, fire);
    void Update()
    {
        now = Application.isPlaying ? Vector4.MoveTowards(now, Target, Time.deltaTime / fadeSeconds) : Target;
        Shader.SetGlobalVector(Wake, now);
    }
}
