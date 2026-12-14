using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private Animator animator;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] private float jumpSpeed = 8f;

    [Header("Ground Detection")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckRadius = 0.12f;

    private float horizontalInput;
    private bool isRunning;
    private bool jumpRequested;
    private bool isGrounded;
    private bool jumpInProgress;
    private bool hasLeftGround;
    private bool isDead;
    public const int MaxHealth = 5;
    public float Health { get; private set; } = MaxHealth;
    public int Armor { get; private set; }
    public const float MaxStamina = 100f;
    public float Stamina { get; private set; } = MaxStamina;
    private const float JumpCost = 25f;
    public bool CanAffordJump => Stamina >= JumpCost;
    private const float SprintCostPerSecond = 18f;
    private float recoveryDelay;
    private bool exhausted;
    private float protectedUntil;

    public void TakeDamage(float hearts)
    {
        if (isDead || Time.time < protectedUntil)
            return;

        protectedUntil = Time.time + 1f;
        if (Armor > 0)
            Armor--;
        else
            LoseHealth(hearts);
    }

    private void LoseHealth(float hearts)
    {
        if (hearts <= 0f) return;
        Health = Mathf.Max(0f, Health - hearts);
        HealthLost?.Invoke();
        if (Health == 0f)
            Die();
    }

    public bool CollectSupply(bool isArmor)
    {
        if (isDead)
            return false;
        if (isArmor)
            Armor++;
        else if (Health < MaxHealth)
            Health = Mathf.Min(MaxHealth, Health + 1f);
        else
            return false;
        return true;
    }

    public bool IsDead => isDead;
    public bool IsStanding => isGrounded;
    public event System.Action Attacked;
    public event System.Action HealthLost;
    public event System.Action Died;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (isDead)
            return;

        horizontalInput = 0f;
        isRunning = false;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.aKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed)
        {
            horizontalInput -= 1f;
        }

        if (Keyboard.current.dKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed)
        {
            horizontalInput += 1f;
        }

        if (Keyboard.current.shiftKey.isPressed &&
            horizontalInput != 0f)
        {
            isRunning = true;
        }

        if (spriteRenderer != null)
        {
            if (horizontalInput > 0)
            {
                spriteRenderer.flipX = false;
            } 
            else if (horizontalInput < 0)
            {
                spriteRenderer.flipX = true;
            }
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpRequested = true;
        }

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame &&
            !(EventSystem.current && EventSystem.current.IsPointerOverGameObject()))
        {
            if (animator != null)
                animator.SetTrigger("Attack");
            Attacked?.Invoke();
        }

        if (Keyboard.current.kKey.wasPressedThisFrame)
        {
            Die();
        }
    }

    private void FixedUpdate()
    {
        var ground = groundCheck ? Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer) : null;
        bool touchingGround = ground != null;

        if (jumpInProgress)
        {
            if (!touchingGround)
                hasLeftGround = true;

            if (hasLeftGround && touchingGround && body.linearVelocity.y <= 0f)
            {
                jumpInProgress = false;
            }
        }

        isGrounded = touchingGround && !jumpInProgress;

        float stride = 0f;
        if (!isDead)
        {
            bool jump = jumpRequested && isGrounded && CanAffordJump;
            if (jump) Stamina -= JumpCost;
            float sprintCost = SprintCostPerSecond * Time.fixedDeltaTime;
            bool sprint = isRunning && horizontalInput != 0f && !exhausted && Stamina >= sprintCost;
            if (sprint) Stamina -= sprintCost;
            if (Stamina < sprintCost) exhausted = true;

            if (jump || sprint)
                recoveryDelay = 1.3f;
            else if (recoveryDelay > 0f)
                recoveryDelay -= Time.fixedDeltaTime;
            else if (isGrounded)
            {
                Stamina = Mathf.Min(MaxStamina, Stamina + 22f * Time.fixedDeltaTime);
                if (Stamina >= JumpCost) exhausted = false;
            }

            float currentSpeed = sprint ? runSpeed : moveSpeed;

            stride = horizontalInput * currentSpeed;
            var support = isGrounded ? ground.attachedRigidbody : null;
            float deckSpeed = support && support.bodyType == RigidbodyType2D.Kinematic
                ? support.linearVelocity.x : 0f;
            body.linearVelocity = new Vector2(
                stride + deckSpeed,
                body.linearVelocity.y
            );

            if (jump)
            {
                body.linearVelocity = new Vector2(
                    body.linearVelocity.x,
                    jumpSpeed
                );

                jumpInProgress = true;
                hasLeftGround = false;
                isGrounded = false;

                if (animator != null)
                    animator.SetTrigger("Jump");
            }
        }
        else
        {
            body.linearVelocity = new Vector2(
                0f,
                body.linearVelocity.y
            );
        }

        jumpRequested = false;

        if (animator != null)
        {
            animator.SetFloat(
                "Speed",
                Mathf.Abs(stride)
            );

            animator.SetBool("IsGrounded", isGrounded);
        }
    }

    public bool TryRecoverFromFall(Vector2 position)
    {
        // Read and teleport the same physics body. Its rendered Transform can lag a tick.
        if (isDead || body.position.y >= -5f)
            return false;

        LoseHealth(1f);
        if (!isDead)
            ReturnToSafety(position);
        return true;
    }

    private void ReturnToSafety(Vector2 position)
    {
        protectedUntil = Time.time + 1f;
        body.position = position;
        body.linearVelocity = Vector2.zero;
        horizontalInput = 0f;
        jumpRequested = false;
        jumpInProgress = false;
        hasLeftGround = false;
        isDead = false;
        if (animator != null)
            animator.SetBool("IsDead", false);
    }

    public void Die()
    {
        if (isDead)
            return;

        isDead = true;
        Health = 0f;
        horizontalInput = 0f;
        jumpRequested = false;

        if (animator != null)
        {
            animator.ResetTrigger("Jump");
            animator.ResetTrigger("Attack");
            animator.SetBool("IsDead", true);
        }
        Died?.Invoke();
    }
}
