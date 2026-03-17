using UnityEngine;

namespace PixelRunner.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private ParticleSystem dustParticles;
        [SerializeField] private ParticleSystem landParticles;

        private PlayerController _controller;
        private PlayerController.PlayerState _previousState;
        private bool _wasGrounded;

        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimIsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int AnimVerticalVelocity = Animator.StringToHash("VerticalVelocity");
        private static readonly int AnimIsWallSliding = Animator.StringToHash("IsWallSliding");
        private static readonly int AnimJumpTrigger = Animator.StringToHash("Jump");

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }
        }

        private void Update()
        {
            if (animator == null) return;

            UpdateAnimatorParameters();
            HandleParticleEffects();

            _previousState = _controller.CurrentState;
            _wasGrounded = _controller.IsGrounded;
        }

        private void UpdateAnimatorParameters()
        {
            animator.SetFloat(AnimSpeed, Mathf.Abs(_controller.Velocity.x));
            animator.SetBool(AnimIsGrounded, _controller.IsGrounded);
            animator.SetFloat(AnimVerticalVelocity, _controller.Velocity.y);
            animator.SetBool(AnimIsWallSliding, _controller.CurrentState == PlayerController.PlayerState.WallSliding);

            if (_controller.CurrentState == PlayerController.PlayerState.Jumping &&
                _previousState != PlayerController.PlayerState.Jumping)
            {
                animator.SetTrigger(AnimJumpTrigger);
            }
        }

        private void HandleParticleEffects()
        {
            // Spawn dust when running on ground
            if (_controller.CurrentState == PlayerController.PlayerState.Running && dustParticles != null)
            {
                if (!dustParticles.isPlaying)
                {
                    dustParticles.Play();
                }
            }
            else if (dustParticles != null && dustParticles.isPlaying)
            {
                dustParticles.Stop();
            }

            // Spawn landing particles
            if (_controller.IsGrounded && !_wasGrounded && landParticles != null)
            {
                landParticles.Play();
            }
        }
    }
}
