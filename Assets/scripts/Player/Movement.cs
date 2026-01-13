using UnityEngine;
using UnityEngine.UI;

public enum InputDeviceType
{
    KeyboardMouse,
    XInputController
}

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    // ── INPUT ───────────────────────────────────────────────────────────────
    [Header("Input Device")]
    public InputDeviceType inputDevice = InputDeviceType.KeyboardMouse;

    [Header("Keyboard Bindings")]
    public KeyCode moveForward = KeyCode.W;
    public KeyCode moveBackward = KeyCode.S;
    public KeyCode moveLeft = KeyCode.A;
    public KeyCode moveRight = KeyCode.D;
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode sprintKey = KeyCode.LeftShift;
    public KeyCode slideKey = KeyCode.C;
    public KeyCode dashKey = KeyCode.LeftControl;

    [Header("Controller Bindings")]
    public string horizontalAxis = "Horizontal";
    public string verticalAxis = "Vertical";
    public string jumpButton = "Jump";

    // ── MOUSE LOOK (SMOOTH & RESPONSIVE) ────────────────────────────────────
    [Header("Mouse Look - Camera")]
    [Tooltip("Base sensitivity. Try 1.8–3.5 depending on DPI")]
    public float mouseSensitivity = 2.2f;

    [Tooltip("Smoothing amount (0 = instant, 8–18 = very smooth)")]
    [Range(0f, 20f)] public float mouseSmooth = 12f;

    public Transform cameraPivot;

    private Vector2 mouseDelta;
    private Vector2 currentRotationVelocity;
    private float xRotation = 0f;

    // ── MOVEMENT ────────────────────────────────────────────────────────────
    [Header("Movement")]
    public float moveSpeed = 10f;
    public float sprintMultiplier = 1.8f;
    public float crouchMultiplier = 0.5f;
    public float jumpForce = 8f;
    public float airControlMultiplier = 0.8f;
    public float groundSpeedCap = 15f;
    public float airSpeedCap = 35f;
    public float acceleration = 20f;
    public float deceleration = 15f;

    // ── GROUND CHECK ────────────────────────────────────────────────────────
    [Header("Ground Check")]
    public LayerMask groundLayer = 1;
    public float groundCheckRadius = 0.45f;
    public float groundCheckExtraDown = 0.1f;

    // ── FOV ─────────────────────────────────────────────────────────────────
    [Header("FOV Settings")]
    public float baseFOV = 60f;
    public float maxFOV = 80f;
    public float minSpeedForFOV = 10f;
    public float maxSpeedForFOV = 30f;
    public float fovLerpSpeed = 5f;

    // ── SLIDING / CROUCH / DASH / STAMINA ──────────────────────────────────
    [Header("Sliding")]
    public float slideForce = 15f;
    public float slideDuration = 1f;
    public float slideCooldown = 1f;
    public float slideHeight = 0.5f;
    public float slideDeceleration = 5f;
    public float normalHeight = 2f;
    public float crouchSpeed = 10f;

    [Header("Dash")]
    public float dashForce = 20f;
    public float dashCooldown = 2f;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float sprintStaminaDrain = 10f;
    public float slideStaminaCost = 20f;
    public float dashStaminaCost = 30f;
    public float staminaRegenRate = 20f;
    public float staminaRegenDelay = 1f;

    [Header("UI")]
    public Slider staminaSlider;

    [Header("Particles")]
    public ParticleSystem slideParticles;

    [Header("Animations")]
    public Animator animator;

    [Header("Audio")]
    public AudioClip landClip;

    // ── INTERNAL VARIABLES ──────────────────────────────────────────────────
    private Camera playerCamera;
    private Rigidbody rb;
    private CapsuleCollider capsule;
    private AudioSource audioSource;
    private Vector3 moveInput;
    private bool isGrounded;
    private bool isSprinting;
    private bool hasJumped;
    private Vector3 groundSpherePos;
    private float currentFOV;
    private bool isSliding;
    private float slideTimer;
    private float slideCooldownTimer;
    private Vector3 slideDirection;
    private float dashTimer;
    private bool isCrouching;
    private float currentStamina;
    private float staminaRegenTimer;
    private float targetHeight;
    private float currentSlideSpeed;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        playerCamera = Camera.main;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        rb.freezeRotation = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Start()
    {
        currentFOV = baseFOV;
        if (playerCamera != null)
            playerCamera.fieldOfView = baseFOV;

        currentStamina = maxStamina;
        targetHeight = normalHeight;
    }

    void Update()
    {
        ReadInput();
        CheckGround();
        HandleCrouch();
        UpdateSprint();
        SmoothMouseLook();
        UpdateFOV();
        HandleSlideInput();
        HandleDash();
        HandleJump();
        ManageStamina();
        UpdateHeight();
        UpdateUI();
        UpdateAnimations();
    }

    void FixedUpdate()
    {
        if (isSliding)
            HandleSlidePhysics();
        else
            HandleMovement();

        ApplySpeedCaps();
    }

    // ── IMPROVED SMOOTH MOUSE LOOK ──────────────────────────────────────────
    private void SmoothMouseLook()
    {
        float mouseX = Input.GetAxisRaw("Mouse X");
        float mouseY = Input.GetAxisRaw("Mouse Y");

        Vector2 rawDelta = new Vector2(mouseX, mouseY) * mouseSensitivity;

        // Very smooth interpolation
        mouseDelta = Vector2.SmoothDamp(mouseDelta, rawDelta, ref currentRotationVelocity, 0.08f);

        // Vertical
        xRotation -= mouseDelta.y * Time.unscaledDeltaTime * 60f;
        xRotation = Mathf.Clamp(xRotation, -85f, 85f);
        cameraPivot.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        // Horizontal - rotate player body
        transform.Rotate(Vector3.up * mouseDelta.x * Time.unscaledDeltaTime * 60f);
    }

    void ReadInput()
    {
        float x = 0f, z = 0f;
        if (inputDevice == InputDeviceType.KeyboardMouse)
        {
            if (Input.GetKey(moveForward)) z += 1f;
            if (Input.GetKey(moveBackward)) z -= 1f;
            if (Input.GetKey(moveRight)) x += 1f;
            if (Input.GetKey(moveLeft)) x -= 1f;
        }
        else
        {
            x = Input.GetAxis(horizontalAxis);
            z = Input.GetAxis(verticalAxis);
        }
        moveInput = (transform.right * x + transform.forward * z).normalized;
    }

    void CheckGround()
    {
        bool wasGrounded = isGrounded;
        float bottomY = transform.position.y - (capsule ? capsule.height / 2f : 1f);
        Vector3 checkCenter = new Vector3(transform.position.x, bottomY - groundCheckExtraDown, transform.position.z);
        isGrounded = Physics.CheckSphere(checkCenter, groundCheckRadius, groundLayer);
        groundSpherePos = checkCenter;
        if (isGrounded && !wasGrounded)
        {
            if (landClip != null)
                audioSource.PlayOneShot(landClip);
            hasJumped = false;
        }
    }

    void HandleCrouch()
    {
        if (Input.GetKey(slideKey) && !isSliding)
            isCrouching = true;
        else
            isCrouching = false;
    }

    void UpdateSprint()
    {
        isSprinting = isGrounded && Input.GetKey(sprintKey) && moveInput.magnitude > 0.1f 
            && !isSliding && !isCrouching && currentStamina > 0;
    }

    void HandleMovement()
    {
        float control = isGrounded ? 1f : airControlMultiplier;
        float speed = moveSpeed;
        if (isSprinting) speed *= sprintMultiplier;
        if (isCrouching) speed *= crouchMultiplier;

        Vector3 targetVelocity = moveInput * speed * control;
        Vector3 horizVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        float accelRate = (moveInput.magnitude > 0.01f) ? acceleration : deceleration;
        Vector3 velocityChange = targetVelocity - horizVel;
        velocityChange = Vector3.ClampMagnitude(velocityChange, accelRate * Time.fixedDeltaTime);

        rb.AddForce(velocityChange, ForceMode.VelocityChange);
    }

    void HandleJump()
    {
        bool jumpPressed = inputDevice == InputDeviceType.KeyboardMouse 
            ? Input.GetKeyDown(jumpKey) 
            : Input.GetButtonDown(jumpButton);

        if (!jumpPressed || hasJumped) return;
        if (isGrounded)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            hasJumped = true;
            if (isSliding) EndSlide();
            if (isCrouching) isCrouching = false;
        }
    }

    void HandleSlideInput()
    {
        if (slideCooldownTimer > 0) slideCooldownTimer -= Time.deltaTime;
        if (isSliding)
        {
            slideTimer -= Time.deltaTime;
            if (slideTimer <= 0 || !isGrounded)
            {
                EndSlide();
            }
            return;
        }

        bool slidePressed = Input.GetKeyDown(slideKey);
        if (slidePressed && isGrounded && slideCooldownTimer <= 0 && isSprinting && currentStamina >= slideStaminaCost)
        {
            StartSlide();
        }
    }

    void StartSlide()
    {
        isSliding = true;
        slideTimer = slideDuration;
        slideCooldownTimer = slideCooldown;
        slideDirection = moveInput.normalized;
        currentSlideSpeed = rb.linearVelocity.magnitude + slideForce;
        currentStamina -= slideStaminaCost;
        if (slideParticles != null) slideParticles.Play();
    }

    void EndSlide()
    {
        isSliding = false;
        if (slideParticles != null) slideParticles.Stop();
    }

    void HandleSlidePhysics()
    {
        Vector3 slideVel = slideDirection * currentSlideSpeed;
        rb.linearVelocity = new Vector3(slideVel.x, rb.linearVelocity.y, slideVel.z);
        currentSlideSpeed -= slideDeceleration * Time.fixedDeltaTime;
        currentSlideSpeed = Mathf.Max(currentSlideSpeed, 0f);
    }

    void UpdateHeight()
    {
        targetHeight = (isCrouching || isSliding) ? slideHeight : normalHeight;
        capsule.height = Mathf.Lerp(capsule.height, targetHeight, Time.deltaTime * crouchSpeed);
    }

    void HandleDash()
    {
        if (dashTimer > 0) dashTimer -= Time.deltaTime;
        if (Input.GetKeyDown(dashKey) && dashTimer <= 0 && currentStamina >= dashStaminaCost)
        {
            rb.AddForce(transform.forward * dashForce, ForceMode.Impulse);
            currentStamina -= dashStaminaCost;
            dashTimer = dashCooldown;
        }
    }

    void ManageStamina()
    {
        bool usingStamina = isSprinting || isSliding;
        if (usingStamina)
        {
            if (isSprinting)
                currentStamina -= sprintStaminaDrain * Time.deltaTime;
            currentStamina = Mathf.Max(currentStamina, 0f);
            staminaRegenTimer = staminaRegenDelay;
        }
        else
        {
            if (staminaRegenTimer > 0)
                staminaRegenTimer -= Time.deltaTime;
            else
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
                currentStamina = Mathf.Min(currentStamina, maxStamina);
            }
        }
    }

    void UpdateFOV()
    {
        if (playerCamera == null) return;
        float speed = rb.linearVelocity.magnitude;
        float fovMultiplier = Mathf.Clamp((speed - minSpeedForFOV) / (maxSpeedForFOV - minSpeedForFOV), 0f, 1f);
        float targetFOV = baseFOV + fovMultiplier * (maxFOV - baseFOV);
        currentFOV = Mathf.Lerp(currentFOV, targetFOV, Time.deltaTime * fovLerpSpeed);
        playerCamera.fieldOfView = currentFOV;
    }

    void UpdateUI()
    {
        if (staminaSlider != null)
            staminaSlider.value = currentStamina / maxStamina;
    }

    void UpdateAnimations()
    {
        if (animator == null) return;
        animator.SetBool("IsGrounded", isGrounded);
        animator.SetBool("IsSprinting", isSprinting);
        animator.SetBool("IsSliding", isSliding);
        animator.SetBool("IsCrouching", isCrouching);
        animator.SetFloat("MoveSpeed", moveInput.magnitude);
        animator.SetFloat("VelocityY", rb.linearVelocity.y);
    }

    void ApplySpeedCaps()
    {
        Vector3 horizVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        float cap = isGrounded ? groundSpeedCap : airSpeedCap;
        if (horizVel.magnitude > cap)
        {
            horizVel = horizVel.normalized * cap;
            rb.linearVelocity = new Vector3(horizVel.x, rb.linearVelocity.y, horizVel.z);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(groundSpherePos, groundCheckRadius);
        if (isSprinting)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position, moveInput * 2f);
        }
    }
}