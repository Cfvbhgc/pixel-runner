using UnityEngine;

namespace PixelRunner.Player
{
    /// <summary>
    /// Main player controller handling movement, jumping, wall interactions,
    /// and state management for the PixelRunner 2D platformer.
    ///
    /// This controller implements several advanced platformer techniques:
    /// - Variable jump height (hold jump for higher jumps)
    /// - Coyote time (grace period after leaving a platform)
    /// - Jump buffering (register jump input slightly before landing)
    /// - Wall sliding and wall jumping
    ///
    /// Attach to a GameObject with Rigidbody2D and BoxCollider2D.
    /// Configure the serialized fields in the Unity Inspector for fine-tuning.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        #region Enums

        /// <summary>
        /// Represents the current movement state of the player.
        /// Used for animation and logic branching.
        /// </summary>
        public enum PlayerState
        {
            Idle,
            Running,
            Jumping,
            Falling,
            WallSliding
        }

        #endregion

        #region Serialized Fields — Movement

        [Header("Movement Settings")]
        [Tooltip("Maximum horizontal movement speed in units per second.")]
        [SerializeField] private float moveSpeed = 8f;

        [Tooltip("How quickly the player reaches max speed. Higher = snappier.")]
        [SerializeField] private float acceleration = 50f;

        [Tooltip("How quickly the player decelerates when no input. Higher = snappier stops.")]
        [SerializeField] private float deceleration = 50f;

        [Tooltip("Speed multiplier when moving in the air. 1.0 = same as ground.")]
        [SerializeField] private float airControlMultiplier = 0.85f;

        #endregion

        #region Serialized Fields — Jumping

        [Header("Jump Settings")]
        [Tooltip("The upward force applied when the player initiates a jump.")]
        [SerializeField] private float jumpForce = 14f;

        [Tooltip("Multiplier applied to gravity when falling (makes jumps feel snappier).")]
        [SerializeField] private float fallMultiplier = 2.5f;

        [Tooltip("Multiplier applied to gravity when jump button is released early (enables variable jump height).")]
        [SerializeField] private float lowJumpMultiplier = 2f;

        [Tooltip("Duration in seconds after leaving a platform where a jump is still allowed (coyote time).")]
        [SerializeField] private float coyoteTime = 0.12f;

        [Tooltip("Duration in seconds before landing where a jump input is remembered (jump buffer).")]
        [SerializeField] private float jumpBufferTime = 0.1f;

        [Tooltip("Maximum number of jumps allowed (1 = no double jump, 2 = double jump).")]
        [SerializeField] private int maxJumps = 1;

        #endregion

        #region Serialized Fields — Ground Check

        [Header("Ground Detection")]
        [Tooltip("Length of the raycast used to detect ground below the player.")]
        [SerializeField] private float groundCheckDistance = 0.1f;

        [Tooltip("Layer mask defining which layers count as 'ground'.")]
        [SerializeField] private LayerMask groundLayer;

        [Tooltip("Offset points from the player center for ground check raycasts (left and right).")]
        [SerializeField] private float groundCheckWidth = 0.4f;

        #endregion

        #region Serialized Fields — Wall Mechanics

        [Header("Wall Slide / Jump")]
        [Tooltip("Enable or disable wall sliding and wall jumping.")]
        [SerializeField] private bool enableWallMechanics = true;

        [Tooltip("Speed at which the player slides down a wall.")]
        [SerializeField] private float wallSlideSpeed = 2f;

        [Tooltip("Horizontal force applied when wall jumping.")]
        [SerializeField] private float wallJumpHorizontalForce = 10f;

        [Tooltip("Vertical force applied when wall jumping.")]
        [SerializeField] private float wallJumpVerticalForce = 14f;

        [Tooltip("Duration in seconds after a wall jump during which horizontal input is reduced.")]
        [SerializeField] private float wallJumpControlDelay = 0.15f;

        [Tooltip("Distance of raycast for wall detection.")]
        [SerializeField] private float wallCheckDistance = 0.3f;

        #endregion

        #region Private Fields

        // Component references
        private Rigidbody2D _rb;
        private BoxCollider2D _collider;

        // Input
        private float _horizontalInput;
        private bool _jumpPressed;
        private bool _jumpHeld;

        // State tracking
        private PlayerState _currentState = PlayerState.Idle;
        private bool _isGrounded;
        private bool _isTouchingWall;
        private int _wallDirection; // -1 for left wall, 1 for right wall, 0 for none
        private int _facingDirection = 1; // 1 = right, -1 = left
        private int _jumpsRemaining;

        // Timers
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _wallJumpTimer;

        // Velocity tracking for external use (e.g., animations, particles)
        private Vector2 _previousVelocity;

        #endregion

        #region Properties

        /// <summary>
        /// The current state of the player (Idle, Running, Jumping, Falling, WallSliding).
        /// </summary>
        public PlayerState CurrentState => _currentState;

        /// <summary>
        /// Whether the player is currently on the ground.
        /// </summary>
        public bool IsGrounded => _isGrounded;

        /// <summary>
        /// The direction the player is facing. 1 = right, -1 = left.
        /// </summary>
        public int FacingDirection => _facingDirection;

        /// <summary>
        /// Current velocity of the player's Rigidbody2D.
        /// </summary>
        public Vector2 Velocity => _rb != null ? _rb.velocity : Vector2.zero;

        #endregion

        #region Unity Lifecycle

        /// <summary>
        /// Initialize component references and set default values.
        /// </summary>
        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _collider = GetComponent<BoxCollider2D>();

            // Configure rigidbody for 2D platformer
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        /// <summary>
        /// Set initial state when the player is enabled.
        /// </summary>
        private void OnEnable()
        {
            _jumpsRemaining = maxJumps;
        }

        /// <summary>
        /// Gather input every frame. Input should be read in Update,
        /// not FixedUpdate, to avoid missing button presses.
        /// </summary>
        private void Update()
        {
            // Read input
            _horizontalInput = Input.GetAxisRaw("Horizontal");

            // Jump input — detect the frame the button is pressed
            if (Input.GetButtonDown("Jump"))
            {
                _jumpPressed = true;
                _jumpBufferTimer = jumpBufferTime;
            }
            _jumpHeld = Input.GetButton("Jump");

            // Tick down the jump buffer timer
            if (_jumpBufferTimer > 0f)
            {
                _jumpBufferTimer -= Time.deltaTime;
            }
            else
            {
                _jumpPressed = false;
            }

            // Update facing direction based on horizontal input
            if (_horizontalInput > 0.01f)
            {
                _facingDirection = 1;
            }
            else if (_horizontalInput < -0.01f)
            {
                _facingDirection = -1;
            }

            // Flip the sprite to match facing direction
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * _facingDirection;
            transform.localScale = scale;

            // Update the player state machine
            UpdateState();
        }

        /// <summary>
        /// Apply physics-based movement in FixedUpdate for consistent behavior
        /// regardless of frame rate.
        /// </summary>
        private void FixedUpdate()
        {
            // Perform ground and wall checks
            CheckGrounded();
            if (enableWallMechanics)
            {
                CheckWall();
            }

            // Apply horizontal movement
            ApplyMovement();

            // Handle jumping (including coyote time and jump buffer)
            HandleJump();

            // Apply enhanced gravity for better jump feel
            ApplyGravityModifiers();

            // Handle wall sliding
            if (enableWallMechanics)
            {
                HandleWallSlide();
            }

            // Store velocity for next frame comparison
            _previousVelocity = _rb.velocity;
        }

        #endregion

        #region Ground and Wall Detection

        /// <summary>
        /// Cast rays downward from the player's feet to detect ground.
        /// Uses two raycasts (left and right edge) for more reliable detection.
        /// </summary>
        private void CheckGrounded()
        {
            bool wasGrounded = _isGrounded;

            // Cast from the bottom center and two edges of the collider
            Vector2 origin = (Vector2)transform.position + _collider.offset;
            float halfHeight = _collider.size.y * 0.5f * transform.localScale.y;
            Vector2 feetPosition = origin - new Vector2(0, halfHeight);

            // Three raycasts: center, left edge, right edge
            bool centerHit = Physics2D.Raycast(feetPosition, Vector2.down, groundCheckDistance, groundLayer);
            bool leftHit = Physics2D.Raycast(feetPosition + Vector2.left * groundCheckWidth, Vector2.down, groundCheckDistance, groundLayer);
            bool rightHit = Physics2D.Raycast(feetPosition + Vector2.right * groundCheckWidth, Vector2.down, groundCheckDistance, groundLayer);

            _isGrounded = centerHit || leftHit || rightHit;

            // Reset jumps when landing
            if (_isGrounded && !wasGrounded)
            {
                _jumpsRemaining = maxJumps;
            }

            // Coyote time: start the timer when leaving the ground (but not from jumping)
            if (wasGrounded && !_isGrounded && _rb.velocity.y <= 0.01f)
            {
                _coyoteTimer = coyoteTime;
            }
            else if (_isGrounded)
            {
                _coyoteTimer = coyoteTime;
            }
            else
            {
                _coyoteTimer -= Time.fixedDeltaTime;
            }

            // Debug visualization
            Debug.DrawRay(feetPosition, Vector2.down * groundCheckDistance, _isGrounded ? Color.green : Color.red);
            Debug.DrawRay(feetPosition + Vector2.left * groundCheckWidth, Vector2.down * groundCheckDistance, Color.yellow);
            Debug.DrawRay(feetPosition + Vector2.right * groundCheckWidth, Vector2.down * groundCheckDistance, Color.yellow);
        }

        /// <summary>
        /// Cast a ray in the facing direction to detect walls for wall slide/jump mechanics.
        /// </summary>
        private void CheckWall()
        {
            Vector2 origin = (Vector2)transform.position + _collider.offset;

            // Check both directions
            bool leftWall = Physics2D.Raycast(origin, Vector2.left, wallCheckDistance, groundLayer);
            bool rightWall = Physics2D.Raycast(origin, Vector2.right, wallCheckDistance, groundLayer);

            if (leftWall && !_isGrounded)
            {
                _isTouchingWall = true;
                _wallDirection = -1;
            }
            else if (rightWall && !_isGrounded)
            {
                _isTouchingWall = true;
                _wallDirection = 1;
            }
            else
            {
                _isTouchingWall = false;
                _wallDirection = 0;
            }

            Debug.DrawRay(origin, Vector2.left * wallCheckDistance, leftWall ? Color.blue : Color.gray);
            Debug.DrawRay(origin, Vector2.right * wallCheckDistance, rightWall ? Color.blue : Color.gray);
        }

        #endregion

        #region Movement

        /// <summary>
        /// Apply horizontal movement using acceleration/deceleration for smooth feel.
        /// Reduces air control slightly for more realistic aerial movement.
        /// </summary>
        private void ApplyMovement()
        {
            // Reduce control during wall jump
            float controlMultiplier = 1f;
            if (_wallJumpTimer > 0f)
            {
                _wallJumpTimer -= Time.fixedDeltaTime;
                controlMultiplier = 0.3f;
            }

            float targetSpeed = _horizontalInput * moveSpeed;

            // Apply air control reduction when airborne
            if (!_isGrounded)
            {
                targetSpeed *= airControlMultiplier;
            }

            targetSpeed *= controlMultiplier;

            // Calculate the speed difference between current and target
            float speedDifference = targetSpeed - _rb.velocity.x;

            // Choose acceleration or deceleration rate
            float accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? acceleration : deceleration;

            // Apply force to reach target speed
            float movement = speedDifference * accelRate * Time.fixedDeltaTime;

            _rb.velocity = new Vector2(_rb.velocity.x + movement, _rb.velocity.y);
        }

        #endregion

        #region Jumping

        /// <summary>
        /// Handle jump logic including coyote time, jump buffer, and wall jumps.
        /// This method is called in FixedUpdate for consistent physics.
        /// </summary>
        private void HandleJump()
        {
            // Check if we should execute a jump (jump buffer + coyote time)
            bool canJump = _coyoteTimer > 0f || _jumpsRemaining > 0;
            bool shouldJump = _jumpBufferTimer > 0f && canJump;

            // Wall jump takes priority if touching a wall
            if (shouldJump && _isTouchingWall && enableWallMechanics && !_isGrounded)
            {
                ExecuteWallJump();
                return;
            }

            if (shouldJump)
            {
                ExecuteJump();
            }
        }

        /// <summary>
        /// Execute a standard jump by applying upward velocity.
        /// Resets coyote timer and jump buffer to prevent double-triggering.
        /// </summary>
        private void ExecuteJump()
        {
            // Apply jump velocity (set, don't add, for consistent jump height)
            _rb.velocity = new Vector2(_rb.velocity.x, jumpForce);

            _jumpsRemaining--;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _jumpPressed = false;

            // Notify audio system
            Core.AudioManager audioManager = Core.AudioManager.Instance;
            if (audioManager != null)
            {
                audioManager.PlaySFX("Jump");
            }
        }

        /// <summary>
        /// Execute a wall jump: push away from the wall and upward.
        /// Temporarily reduces player control to let the wall jump arc play out.
        /// </summary>
        private void ExecuteWallJump()
        {
            // Jump away from the wall
            float horizontalPush = -_wallDirection * wallJumpHorizontalForce;
            _rb.velocity = new Vector2(horizontalPush, wallJumpVerticalForce);

            // Reset timers
            _jumpBufferTimer = 0f;
            _jumpPressed = false;
            _jumpsRemaining = Mathf.Max(_jumpsRemaining - 1, 0);

            // Temporarily reduce player control so the wall jump arc isn't cancelled
            _wallJumpTimer = wallJumpControlDelay;

            // Flip facing direction away from wall
            _facingDirection = -_wallDirection;

            Core.AudioManager audioManager = Core.AudioManager.Instance;
            if (audioManager != null)
            {
                audioManager.PlaySFX("Jump");
            }
        }

        /// <summary>
        /// Modify gravity to make jumps feel better:
        /// - Faster fall when descending (fall multiplier)
        /// - Shorter jump when button is released early (low jump multiplier)
        /// This creates the classic "variable jump height" feel.
        /// </summary>
        private void ApplyGravityModifiers()
        {
            if (_currentState == PlayerState.WallSliding)
            {
                return; // Wall sliding has its own gravity handling
            }

            if (_rb.velocity.y < 0f)
            {
                // Falling: apply extra gravity for snappier descent
                _rb.velocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime;
            }
            else if (_rb.velocity.y > 0f && !_jumpHeld)
            {
                // Rising but jump button released: cut the jump short
                _rb.velocity += Vector2.up * Physics2D.gravity.y * (lowJumpMultiplier - 1f) * Time.fixedDeltaTime;
            }
        }

        #endregion

        #region Wall Slide

        /// <summary>
        /// Handle wall sliding: when the player is against a wall and falling,
        /// clamp their fall speed to create a sliding effect.
        /// </summary>
        private void HandleWallSlide()
        {
            if (_isTouchingWall && !_isGrounded && _rb.velocity.y < 0f)
            {
                // Player is pressing toward the wall
                bool pushingIntoWall = (_wallDirection == -1 && _horizontalInput < -0.1f) ||
                                       (_wallDirection == 1 && _horizontalInput > 0.1f);

                if (pushingIntoWall)
                {
                    // Clamp downward velocity to wall slide speed
                    if (_rb.velocity.y < -wallSlideSpeed)
                    {
                        _rb.velocity = new Vector2(_rb.velocity.x, -wallSlideSpeed);
                    }
                }
            }
        }

        #endregion

        #region State Machine

        /// <summary>
        /// Update the current player state based on physics conditions.
        /// The state is used for animation selection and can be queried externally.
        /// </summary>
        private void UpdateState()
        {
            PlayerState newState;

            if (_isTouchingWall && !_isGrounded && _rb.velocity.y < 0f && enableWallMechanics)
            {
                bool pushingIntoWall = (_wallDirection == -1 && _horizontalInput < -0.1f) ||
                                       (_wallDirection == 1 && _horizontalInput > 0.1f);
                if (pushingIntoWall)
                {
                    newState = PlayerState.WallSliding;
                }
                else
                {
                    newState = PlayerState.Falling;
                }
            }
            else if (!_isGrounded && _rb.velocity.y > 0.1f)
            {
                newState = PlayerState.Jumping;
            }
            else if (!_isGrounded && _rb.velocity.y < -0.1f)
            {
                newState = PlayerState.Falling;
            }
            else if (Mathf.Abs(_horizontalInput) > 0.01f && _isGrounded)
            {
                newState = PlayerState.Running;
            }
            else
            {
                newState = PlayerState.Idle;
            }

            _currentState = newState;
        }

        #endregion

        #region Collision Callbacks

        /// <summary>
        /// Handle collision events for ground detection reinforcement
        /// and any other collision-based logic.
        /// </summary>
        private void OnCollisionEnter2D(Collision2D collision)
        {
            // Check if we landed on top of something (ground detection supplement)
            foreach (ContactPoint2D contact in collision.contacts)
            {
                // If the contact normal points upward, we landed on something
                if (contact.normal.y > 0.7f)
                {
                    _isGrounded = true;
                    _jumpsRemaining = maxJumps;
                    break;
                }
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Apply an external force to the player (e.g., from a bounce pad or explosion).
        /// </summary>
        /// <param name="force">The force vector to apply.</param>
        public void ApplyForce(Vector2 force)
        {
            _rb.velocity = Vector2.zero;
            _rb.AddForce(force, ForceMode2D.Impulse);
        }

        /// <summary>
        /// Teleport the player to a specific position.
        /// Resets velocity to prevent carrying momentum through teleportation.
        /// </summary>
        /// <param name="position">The world position to teleport to.</param>
        public void Teleport(Vector2 position)
        {
            _rb.velocity = Vector2.zero;
            transform.position = position;
        }

        /// <summary>
        /// Freeze the player in place. Useful during cutscenes or game over.
        /// </summary>
        public void Freeze()
        {
            _rb.velocity = Vector2.zero;
            _rb.isKinematic = true;
            enabled = false;
        }

        /// <summary>
        /// Unfreeze the player, restoring normal physics.
        /// </summary>
        public void Unfreeze()
        {
            _rb.isKinematic = false;
            enabled = true;
        }

        #endregion
    }
}
