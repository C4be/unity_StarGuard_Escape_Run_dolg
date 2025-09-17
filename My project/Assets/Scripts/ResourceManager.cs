using UnityEngine;

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    [Header("Resource Settings")]
    public float maxResource = 100f;
    public float currentResource = 0f;
    public float resourceDrainRate = 1f; // Уменьшение ресурса в секунду при активной станции


    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void AddResource(float amount)
    {
        currentResource += amount;
        currentResource = Mathf.Clamp(currentResource, 0f, maxResource);
        Debug.Log($"Resource added: {amount}, Current: {currentResource}/{maxResource}");
    }

    public void DrainResource(float amount)
    {
        currentResource -= amount;
        currentResource = Mathf.Clamp(currentResource, 0f, maxResource);
        Debug.Log($"Resource drained: {amount}, Current: {currentResource}/{maxResource}");
    }
}