using UnityEngine;

[DefaultExecutionOrder(250)]
public class Haze : MonoBehaviour
{
    static readonly int Fade = Shader.PropertyToID("_Fade"); static MaterialPropertyBlock paint; public MeshRenderer show; public Mesh mesh; public float enter; const float Leaves = .22f; bool leaving, freed; float k;
    public void Come() { if (!gameObject.activeSelf) { k = enter > 0 ? 0 : 1; gameObject.SetActive(true); } leaving = false; }
    public void Leave() { if (gameObject.activeSelf) leaving = true; }
    public void Free() { if (Application.isPlaying && gameObject.activeInHierarchy) leaving = freed = true; else Destroy(gameObject); }
    void LateUpdate() { k = leaving ? k - Time.deltaTime / Leaves : enter > 0 ? Mathf.Min(1, k + Time.deltaTime / enter) : 1; if (k <= 0 && leaving) { if (freed) Destroy(gameObject); else gameObject.SetActive(false); return; } paint ??= new(); show.GetPropertyBlock(paint); paint.SetFloat(Fade, Mathf.SmoothStep(0, 1, k)); show.SetPropertyBlock(paint); }
    void OnDestroy() { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
}

public class Leaving : MonoBehaviour
{
    public static int Live { get; private set; } int mix; float size, age, life; Vector3 v; MeshRenderer look; void OnEnable() => Live++; void OnDisable() => Live--;
    public static void Go(int mix, Vector3 at, float size, Vector3 v = default, float life = .45f)
    {
        if (mix <= 0 || size < .006f || !Game.Now) return; var g = Spell.Ball("Leaving", mix, size); g.transform.SetParent(Game.Now.transform); g.transform.position = at; var l = g.AddComponent<Leaving>(); l.mix = mix; l.size = size; l.life = life; l.v = v; l.look = g.GetComponent<MeshRenderer>();
    }
    void Update() { float dt = Time.deltaTime; age += dt; float k = age / life; if (k >= 1) { Destroy(gameObject); return; } v *= Mathf.Exp(-dt * 3); transform.position += (v + Vector3.up * (.35f * k)) * dt; transform.localScale = Vector3.one * (size * (1 + .25f * k) * (1 - k * k * k)); Spell.Paint(look, mix, Mathf.SmoothStep(0, 1, k), .5f + .5f * k, Vector3.up); }
}
