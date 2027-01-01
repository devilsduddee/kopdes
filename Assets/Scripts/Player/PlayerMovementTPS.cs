using UnityEngine;

namespace Apocalypse62.Player
{
    /// <summary>
    /// Mengendalikan pergerakan Third-Person Shooter (TPS) Player dengan Rigidbody (termasuk Jump),
    /// input Legacy Keyboard/Mouse, rotasi aim, serta kamera TPS anti-tembus dinding.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerMovementTPS : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6.2f;
        [SerializeField] private float rotationSmooth = 14f;

        [Header("Jump")]
        [SerializeField] private float jumpForce = 6.8f;
        [SerializeField] private float groundCheckDistance = 0.22f;
        [SerializeField] private float groundCheckRadius = 0.28f;
        [SerializeField] private LayerMask groundMask = ~0;

        [Header("Third-Person Camera")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float mouseSensitivity = 2.4f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 55f;
        [SerializeField] private Vector3 cameraOffset = new Vector3(0.7f, 1.75f, -3.6f);
        [SerializeField] private float cameraCollisionRadius = 0.25f;
        [SerializeField] private LayerMask cameraCollisionMask = ~0;

        [Header("Camera Zoom (Scroll Wheel)")]
        [SerializeField] private float minZoomDistance = 1.8f;
        [SerializeField] private float maxZoomDistance = 7.0f;
        [SerializeField] private float zoomSpeed = 4.5f;
        [SerializeField] private float zoomSmooth = 10f;

        [Header("Animation")]
        [SerializeField] private Animator animator;

        [Header("Audio Lompat & Langkah")]
        [SerializeField] private AudioSource jumpAudioSource;
        [SerializeField] private AudioClip jumpSfxClip;
        [SerializeField, Range(0f, 1f)] private float jumpSfxVolume = 0.85f;
        [SerializeField] private AudioClip footstepSfxClip;
        [SerializeField] private float footstepInterval = 0.42f;
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.45f;

        private Rigidbody _rb;
        private Vector2 _moveInput;
        private float _yaw;
        private float _pitch = 10f;
        private bool _canMove = true;
        private bool _isGrounded = true;
        private bool _jumpRequested;
        private float _jumpGraceTimer;
        private float _footstepTimer;
        private float _targetZoomDistance;
        private float _currentZoomDistance;

        private static readonly int IsMovingHash = Animator.StringToHash("isMoving");
        private static readonly int IsGroundedHash = Animator.StringToHash("isGrounded");
        private static readonly int JumpHash = Animator.StringToHash("Jump");

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            _yaw = transform.eulerAngles.y;
            _targetZoomDistance = Mathf.Clamp(Mathf.Abs(cameraOffset.z), minZoomDistance, maxZoomDistance);
            _currentZoomDistance = _targetZoomDistance;
            LockCursor();
        }

        private void Update()
        {
            if (!_canMove || Time.timeScale <= 0f) return;

            HandleCursorRelock();

            _moveInput = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical")
            );
            if (_moveInput.sqrMagnitude > 1f) _moveInput.Normalize();

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                _yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
                _pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.0001f)
            {
                _targetZoomDistance = Mathf.Clamp(_targetZoomDistance - scroll * zoomSpeed, minZoomDistance, maxZoomDistance);
            }

            if (_jumpGraceTimer > 0f) _jumpGraceTimer -= Time.deltaTime;
            _isGrounded = _jumpGraceTimer <= 0f && CheckGrounded();

            if (_isGrounded && Input.GetKeyDown(KeyCode.Space))
            {
                TriggerJump();
            }

            if (animator != null)
            {
                animator.SetBool(IsMovingHash, _moveInput.sqrMagnitude > 0.01f);
                animator.SetBool(IsGroundedHash, _isGrounded);
            }

            UpdateFootstepAudio();
        }

        private void UpdateFootstepAudio()
        {
            if (jumpAudioSource == null || footstepSfxClip == null) return;
            if (!_isGrounded || _moveInput.sqrMagnitude < 0.05f)
            {
                _footstepTimer = 0.08f;
                return;
            }

            _footstepTimer -= Time.deltaTime;
            if (_footstepTimer > 0f) return;

            _footstepTimer = footstepInterval;
            jumpAudioSource.pitch = Random.Range(0.92f, 1.08f);
            jumpAudioSource.PlayOneShot(footstepSfxClip, footstepVolume);
        }

        /// <summary>
        /// Memicu lompatan Player beserta animasi dan suara lompat.
        /// </summary>
        public void TriggerJump()
        {
            if (!_canMove || Time.timeScale <= 0f) return;
            _jumpRequested = true;
            _jumpGraceTimer = 0.22f;
            _isGrounded = false;

            if (jumpAudioSource != null && jumpSfxClip != null)
            {
                jumpAudioSource.pitch = 1f;
                jumpAudioSource.PlayOneShot(jumpSfxClip, jumpSfxVolume);
            }

            if (animator != null)
            {
                animator.SetBool(IsGroundedHash, false);
                animator.SetTrigger(JumpHash);
            }
        }

        private void FixedUpdate()
        {
            if (!_canMove)
            {
                _rb.velocity = new Vector3(0f, _rb.velocity.y, 0f);
                return;
            }

            Quaternion yawRot = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 forward = yawRot * Vector3.forward;
            Vector3 right = yawRot * Vector3.right;
            Vector3 moveDir = forward * _moveInput.y + right * _moveInput.x;

            float verticalVel = _rb.velocity.y;
            if (_jumpRequested)
            {
                _jumpRequested = false;
                verticalVel = jumpForce;
            }

            _rb.velocity = new Vector3(moveDir.x * moveSpeed, verticalVel, moveDir.z * moveSpeed);
            _rb.angularVelocity = Vector3.zero;

            Quaternion targetRot = Quaternion.Slerp(_rb.rotation, yawRot, rotationSmooth * Time.fixedDeltaTime);
            _rb.MoveRotation(targetRot);
        }

        private void LateUpdate()
        {
            if (cameraTransform == null) return;
            UpdateCameraTransform();
        }

        public void SetControlEnabled(bool enabledState)
        {
            _canMove = enabledState;
            _jumpRequested = false;
            if (!enabledState)
            {
                _moveInput = Vector2.zero;
                if (animator != null) animator.SetBool(IsMovingHash, false);
            }
        }

        private bool CheckGrounded()
        {
            Vector3 origin = transform.position + Vector3.up * (groundCheckRadius + 0.08f);
            RaycastHit[] hits = Physics.SphereCastAll(
                origin,
                groundCheckRadius,
                Vector3.down,
                groundCheckDistance,
                groundMask,
                QueryTriggerInteraction.Ignore);

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.collider.transform.IsChildOf(transform) || hit.collider.transform == transform) continue;
                return true;
            }
            return false;
        }

        private void UpdateCameraTransform()
        {
            _currentZoomDistance = Mathf.Lerp(_currentZoomDistance, _targetZoomDistance, zoomSmooth * Time.deltaTime);

            Quaternion camRot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 shoulderOrigin = transform.position
                + Vector3.up * cameraOffset.y
                + (Quaternion.Euler(0f, _yaw, 0f) * Vector3.right) * cameraOffset.x;

            float desiredDist = _currentZoomDistance;
            Vector3 backwardDir = camRot * Vector3.back;
            float actualDist = desiredDist;

            RaycastHit[] hits = Physics.SphereCastAll(
                shoulderOrigin,
                cameraCollisionRadius,
                backwardDir,
                desiredDist,
                cameraCollisionMask,
                QueryTriggerInteraction.Ignore);

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.collider.transform.IsChildOf(transform) || hit.collider.transform == transform) continue;
                if (hit.distance < actualDist) actualDist = Mathf.Max(0.45f, hit.distance - 0.1f);
            }

            cameraTransform.position = shoulderOrigin + backwardDir * actualDist;
            cameraTransform.rotation = camRot;
        }

        private static void HandleCursorRelock()
        {
            // Tombol Escape sekarang dikelola oleh Pause Menu di HUDController.
            if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            {
                LockCursor();
            }
        }

        private static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
