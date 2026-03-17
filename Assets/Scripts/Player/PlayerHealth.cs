using UnityEngine;
using System;

namespace PixelRunner.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float invincibilityDuration = 1.5f;
        [SerializeField] private float knockbackForce = 5f;

        private int _currentHealth;
        private bool _isInvincible;
        private float _invincibilityTimer;
        private SpriteRenderer _spriteRenderer;
        private Rigidbody2D _rb;
        private float _flashTimer;
        private bool _isDead;

        public event Action<int, int> OnDamaged; // currentHealth, maxHealth
        public event Action OnDied;

        public int CurrentHealth => _currentHealth;
        public int MaxHealth => maxHealth;
        public bool IsInvincible => _isInvincible;
        public bool IsDead => _isDead;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _rb = GetComponent<Rigidbody2D>();
            _currentHealth = maxHealth;
        }

        private void Update()
        {
            if (_isInvincible)
            {
                _invincibilityTimer -= Time.deltaTime;
                _flashTimer += Time.deltaTime;

                // Flash sprite during invincibility
                if (_spriteRenderer != null)
                {
                    _spriteRenderer.enabled = Mathf.Sin(_flashTimer * 20f) > 0f;
                }

                if (_invincibilityTimer <= 0f)
                {
                    _isInvincible = false;
                    if (_spriteRenderer != null)
                    {
                        _spriteRenderer.enabled = true;
                    }
                }
            }
        }

        public void TakeDamage(int damage, Vector2 damageSource)
        {
            if (_isInvincible || _isDead) return;

            _currentHealth = Mathf.Max(0, _currentHealth - damage);

            // Apply knockback away from damage source
            if (_rb != null)
            {
                Vector2 knockbackDir = ((Vector2)transform.position - damageSource).normalized;
                knockbackDir.y = 0.5f;
                _rb.velocity = Vector2.zero;
                _rb.AddForce(knockbackDir * knockbackForce, ForceMode2D.Impulse);
            }

            // Start invincibility frames
            _isInvincible = true;
            _invincibilityTimer = invincibilityDuration;
            _flashTimer = 0f;

            OnDamaged?.Invoke(_currentHealth, maxHealth);

            Core.AudioManager audioManager = Core.AudioManager.Instance;
            if (audioManager != null)
            {
                audioManager.PlaySFX("Hit");
            }

            if (_currentHealth <= 0)
            {
                Die();
            }
        }

        public void TakeDamage(int damage)
        {
            TakeDamage(damage, (Vector2)transform.position + Vector2.left);
        }

        public void Heal(int amount)
        {
            if (_isDead) return;
            _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
        }

        private void Die()
        {
            _isDead = true;
            OnDied?.Invoke();

            Core.AudioManager audioManager = Core.AudioManager.Instance;
            if (audioManager != null)
            {
                audioManager.PlaySFX("Death");
            }

            PlayerController controller = GetComponent<PlayerController>();
            if (controller != null)
            {
                controller.Freeze();
            }

            // Notify GameManager
            Core.GameManager gm = Core.GameManager.Instance;
            if (gm != null)
            {
                gm.GameOver();
            }
        }

        public void ResetHealth()
        {
            _currentHealth = maxHealth;
            _isDead = false;
            _isInvincible = false;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.enabled = true;
            }
        }
    }
}
