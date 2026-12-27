using UnityEngine;

public class BurnAway : MonoBehaviour
{
    static readonly int Gone = Shader.PropertyToID("_Burn"); const float Takes = 1.6f; public float wait = 3; public string sound = "bash"; float age, heard = -9; Renderer show; Rigidbody body; MaterialPropertyBlock block;
    void Start() { show = GetComponent<Renderer>(); body = GetComponent<Rigidbody>(); block = new(); }
    void Update()
    {
        age += Time.deltaTime; float k = (age - wait) / Takes; if (k <= 0) return; if (k >= 1) { Cuttable.Discard(gameObject); return; }
        block.SetFloat(Gone, k); show.SetPropertyBlock(block); if (Random.value < Time.deltaTime * 22) { var b = show.bounds; Effects.Now?.Spark(b.center + Vector3.Scale(Random.insideUnitSphere, b.extents), Vector3.up * Random.Range(.3f, .9f), new(2.8f, .9f, .15f), Random.Range(.5f, 1.2f), .006f); }
    }
    void OnCollisionEnter(Collision c)
    {
        if (!body || Time.time < heard + .15f) return; float force = c.impulse.magnitude, energy = force * force / (2 * body.mass); if (energy < .25f) return;
        heard = Time.time; Sounds.Now?.Play(sound, c.GetContact(0).point, Mathf.Clamp(Mathf.Sqrt(energy / 60), .06f, .9f));
    }
}
