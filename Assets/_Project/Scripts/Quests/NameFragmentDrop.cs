using UnityEngine;

[RequireComponent(typeof(Health))]
public sealed class NameFragmentDrop : MonoBehaviour
{
    [SerializeField] private NameFragmentPickup fragmentPrefab;
    [SerializeField] private Vector2 spawnOffset = new Vector2(0.8f, 0.35f);
    [SerializeField] private bool dropped;

    private Health health;

    private void Awake() => health = GetComponent<Health>();

    private void OnEnable()
    {
        if (health == null) health = GetComponent<Health>();
        health.Died += SpawnFragment;
    }

    private void OnDisable()
    {
        if (health != null) health.Died -= SpawnFragment;
    }

    private void SpawnFragment()
    {
        if (dropped || fragmentPrefab == null) return;
        dropped = true;
        CreateFragment();
    }

    public void RestoreDroppedFragment(bool alreadyCollected)
    {
        if (dropped) return;
        dropped = true;
        if (!alreadyCollected && fragmentPrefab != null)
            CreateFragment();
    }

    private void CreateFragment()
    {
        Vector3 spawnPosition = transform.position + (Vector3)spawnOffset;
        Instantiate(fragmentPrefab, spawnPosition, Quaternion.identity);
    }
}
