using UnityEngine;

namespace PixelRunner.Collectibles
{
    public enum PowerUpType
    {
        SpeedBoost,
        DoubleJump,
        Shield,
        Magnet
    }

    [RequireComponent(typeof(CircleCollider2D))]
    public class PowerUp : MonoBehaviour
    {
        [SerializeField] private PowerUpType type = PowerUpType.SpeedBoost;
        [SerializeField] private float duration = 5f;
        [SerializeField] private float bobAmplitude = 0.3f;
        [SerializeField] private float bobFrequency = 1.5f;
        [SerializeField] private Color glowColor = Color.yellow;

        private Vector3 _startPos;
        private SpriteRenderer _spriteRenderer;
        private float _timeOffset;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            GetComponent<CircleCollider2D>().isTrigger = true;
        }

        private void OnEnable()
        {
            _startPos = transform.position;
            _timeOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            // Bob and pulse glow
            float t = Time.time + _timeOffset;
            float bobOffset = Mathf.Sin(t * bobFrequency) * bobAmplitude;
            transform.position = _startPos + Vector3.up * bobOffset;

            if (_spriteRenderer != null)
            {
                float pulse = (Mathf.Sin(t * 4f) + 1f) * 0.5f;
                _spriteRenderer.color = Color.Lerp(Color.white, glowColor, pulse * 0.5f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            ApplyPowerUp(other.gameObject);

            Core.AudioManager audioManager = Core.AudioManager.Instance;
            if (audioManager != null)
            {
                audioManager.PlaySFX("PowerUp");
            }

            gameObject.SetActive(false);
        }

        private void ApplyPowerUp(GameObject player)
        {
            PowerUpEffect effect = player.GetComponent<PowerUpEffect>();
            if (effect == null)
            {
                effect = player.AddComponent<PowerUpEffect>();
            }
            effect.Activate(type, duration);
        }
    }

    public class PowerUpEffect : MonoBehaviour
    {
        private PowerUpType _activeType;
        private float _timer;
        private bool _active;

        private Player.PlayerController _controller;

        private void Awake()
        {
            _controller = GetComponent<Player.PlayerController>();
        }

        public void Activate(PowerUpType type, float duration)
        {
            _activeType = type;
            _timer = duration;
            _active = true;

            switch (type)
            {
                case PowerUpType.Shield:
                    Player.PlayerHealth health = GetComponent<Player.PlayerHealth>();
                    if (health != null)
                    {
                        health.Heal(1);
                    }
                    break;
            }
        }

        private void Update()
        {
            if (!_active) return;

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                Deactivate();
            }
        }

        private void Deactivate()
        {
            _active = false;
        }

        public bool IsActive(PowerUpType type)
        {
            return _active && _activeType == type;
        }
    }
}
