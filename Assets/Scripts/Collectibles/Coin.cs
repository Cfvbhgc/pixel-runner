using UnityEngine;

namespace PixelRunner.Collectibles
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class Coin : MonoBehaviour
    {
        [SerializeField] private int value = 1;
        [SerializeField] private float rotateSpeed = 180f;
        [SerializeField] private float bobAmplitude = 0.2f;
        [SerializeField] private float bobFrequency = 2f;
        [SerializeField] private GameObject collectParticlesPrefab;

        private Vector3 _startPos;
        private float _timeOffset;

        private void OnEnable()
        {
            _startPos = transform.position;
            _timeOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            // Rotate the coin
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);

            // Bob up and down
            float bobOffset = Mathf.Sin((Time.time + _timeOffset) * bobFrequency) * bobAmplitude;
            transform.position = _startPos + Vector3.up * bobOffset;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            // Add to coin manager
            CoinManager coinManager = FindObjectOfType<CoinManager>();
            if (coinManager != null)
            {
                coinManager.CollectCoin(value);
            }

            // Spawn particle effect
            if (collectParticlesPrefab != null)
            {
                GameObject particles = Instantiate(collectParticlesPrefab, transform.position, Quaternion.identity);
                Destroy(particles, 2f);
            }

            // Play sound
            Core.AudioManager audioManager = Core.AudioManager.Instance;
            if (audioManager != null)
            {
                audioManager.PlaySFX("Coin");
            }

            gameObject.SetActive(false);
        }
    }
}
