using UnityEngine;

namespace PixelRunner.Enemies
{
    public class FlyingEnemy : Enemy
    {
        [SerializeField] private float sineAmplitude = 1.5f;
        [SerializeField] private float sineFrequency = 2f;
        [SerializeField] private float swoopRange = 8f;
        [SerializeField] private float swoopSpeed = 6f;
        [SerializeField] private float returnSpeed = 3f;

        private Vector3 _startPosition;
        private Transform _playerTransform;
        private bool _swooping;
        private Vector3 _swoopTarget;
        private float _timeOffset;

        protected override void Awake()
        {
            base.Awake();
            rb.gravityScale = 0f; // Flying enemies don't fall
            rb.isKinematic = true;
            _timeOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _startPosition = transform.position;
            _swooping = false;
        }

        private void Start()
        {
            _startPosition = transform.position;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                _playerTransform = player.transform;
            }
        }

        protected override void Move()
        {
            if (_playerTransform == null)
            {
                // Try to find player again
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) _playerTransform = player.transform;
                else
                {
                    SineWaveMovement();
                    return;
                }
            }

            float distToPlayer = Vector2.Distance(transform.position, _playerTransform.position);

            if (!_swooping && distToPlayer < swoopRange)
            {
                _swooping = true;
                _swoopTarget = _playerTransform.position;
            }

            if (_swooping)
            {
                transform.position = Vector3.MoveTowards(transform.position, _swoopTarget, swoopSpeed * Time.deltaTime);

                if (Vector2.Distance(transform.position, _swoopTarget) < 0.3f)
                {
                    _swooping = false;
                }
            }
            else
            {
                // Return toward start position with sine wave
                transform.position = Vector3.MoveTowards(transform.position, _startPosition, returnSpeed * Time.deltaTime);
                SineWaveMovement();
            }

            // Flip sprite to face player
            if (_playerTransform != null && spriteRenderer != null)
            {
                spriteRenderer.flipX = _playerTransform.position.x < transform.position.x;
            }
        }

        private void SineWaveMovement()
        {
            float sineOffset = Mathf.Sin((Time.time + _timeOffset) * sineFrequency) * sineAmplitude;
            Vector3 pos = transform.position;
            pos.y = _startPosition.y + sineOffset;
            transform.position = pos;
        }
    }
}
