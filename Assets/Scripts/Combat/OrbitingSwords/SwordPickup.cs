using UnityEngine;

[DisallowMultipleComponent]
public sealed class SwordPickup : MonoBehaviour
{
    [SerializeField] private Transform floatingVisual;
    [SerializeField, Min(0f)] private float floatHeight = 0.44f;
    [SerializeField, Min(0f)] private float bobHeight = 0.08f;
    [SerializeField, Min(0f)] private float bobSpeed = 5f;

    private float spawnTime;
    private Camera viewCamera;

    public bool IsExpired(float lifetime) => Time.time - spawnTime >= lifetime;

    public void Spawn(Vector3 position)
    {
        transform.SetPositionAndRotation(position, Quaternion.identity);
        spawnTime = Time.time;
        gameObject.SetActive(true);
        UpdateVisual();
    }

    private void LateUpdate()
    {
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (floatingVisual == null)
        {
            return;
        }

        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }

        float offset = Mathf.Sin((Time.time - spawnTime) * bobSpeed) * bobHeight;
        floatingVisual.localPosition = Vector3.up * (floatHeight + offset);
        if (viewCamera != null)
        {
            floatingVisual.rotation = viewCamera.transform.rotation;
        }
    }
}
