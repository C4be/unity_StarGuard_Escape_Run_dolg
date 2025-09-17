using UnityEngine;
using System.Collections;

public class CapsuleFireManager : MonoBehaviour
{
    [Header("Target Capsules")]
    public CapsuleHealth[] capsules; // список капсул в инспекторе

    [Header("Fire Settings")]
    public float minDelay = 25f;      // минимальное время до нового возгорания
    public float maxDelay = 50f;      // максимальное время
    public float burnDuration = 20f;  // сколько секунд длится возгорание
    public float damagePerSecond = 2f; // урон в секунду

    void Start()
    {
        StartCoroutine(RandomIgnitionLoop());
    }

    IEnumerator RandomIgnitionLoop()
    {
        while (true)
        {
            // ждём случайный промежуток
            yield return new WaitForSeconds(Random.Range(minDelay, maxDelay));

            // выбираем случайную капсулу
            int index = Random.Range(0, capsules.Length);
            CapsuleHealth target = capsules[index];

            if (target != null)
            {
                Debug.Log($"🔥 Capsule {target.gameObject.name} загорелась!");
                StartCoroutine(BurnCapsule(target));
            }
        }
    }

    IEnumerator BurnCapsule(CapsuleHealth target)
    {
        target.StartBurning();

        float elapsed = 0f;
        while (elapsed < burnDuration)
        {
            target.TakeDamage(damagePerSecond * Time.deltaTime);
            elapsed += Time.deltaTime;
            yield return null;
        }

        target.StopBurning();
        Debug.Log($"🔥 Capsule {target.gameObject.name} потушилась");
    }
}
