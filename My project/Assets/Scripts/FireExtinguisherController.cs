using UnityEngine;

public class FireExtinguisherController : MonoBehaviour
{
    [Header("Particle System")]
    public ParticleSystem spray;

    [Header("Trigger Collider")]
    public Collider sprayTrigger; // BoxCollider спрея

    private bool isSpraying = false;

    void Start()
    {
        if (spray != null)
            spray.Stop();
        if (sprayTrigger != null)
            sprayTrigger.enabled = false;
    }

    void Update()
    {
        // Включаем/выключаем огнетушитель клавишей B
        if (Input.GetKeyDown(KeyCode.B))
            StartSpray();
        if (Input.GetKeyUp(KeyCode.B))
            StopSpray();
    }

    void StartSpray()
    {
        isSpraying = true;
        if (spray != null)
            spray.Play();
        if (sprayTrigger != null)
            sprayTrigger.enabled = true;
    }

    void StopSpray()
    {
        isSpraying = false;
        if (spray != null)
            spray.Stop();
        if (sprayTrigger != null)
            sprayTrigger.enabled = false;
    }

    private void OnTriggerStay(Collider other)
    {
        if (!isSpraying) return;

        CapsuleHealth cap = other.GetComponent<CapsuleHealth>();
        if (cap != null)
        {
            // Капсула сразу гаснет
            cap.Extinguish();
        }
    }
}
