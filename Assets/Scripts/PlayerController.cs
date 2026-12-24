using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("References")]
    public Animator animator;
    public Rigidbody2D rb;
    public SpriteRenderer spriteRenderer;
    public GameManager gameManager;

    [Header("Health")]
    public int maxHealth = 100;
    public int health = 100;

    [Header("Movement")]
    public float moveSpeed = 6f;
    public float jumpForce = 13f;
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;

    [Header("Attack")]
    public Transform attackPoint;
    public float attackRange = 1.3f;
    public int attack1Damage = 10;
    public int attack2Damage = 18;
    public float attack1HitDelay = 0.28f;
    public float attack2HitDelay = 0.15f;
    public float attack1Cooldown = 0.45f;
    public float attack2Cooldown = 0.75f;

    [Header("Hurt")]
    public float hurtTime = 0.4f;
    public float knockback = 5f;

    [Header("Particle Effects")]
    public GameObject attack1Effect;
    public GameObject attack2Effect;
    public GameObject hurtEffect;
    public GameObject blockEffect;
    public GameObject deathEffect;

    float moveInput = 0f;
    bool isGrounded = false;
    bool isAttacking = false;
    bool isBlocking = false;
    bool isHurt = false;
    bool isDead = false;
    int facing = 1;

    void Start()
    {
        health = maxHealth;
    }

    void Update()
    {
        if (isDead)
        {
            return;
        }

        if (Keyboard.current == null)
        {
            return;
        }

        // ground check with a small circle under the feet
        // (not while still going up, or the jump would count as grounded)
        isGrounded = false;
        if (rb.linearVelocity.y <= 0.1f)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(groundCheck.position, groundCheckRadius);
            foreach (Collider2D hit in hits)
            {
                if (hit.gameObject.name == "Ground")
                {
                    isGrounded = true;
                }
            }
        }

        // left and right
        moveInput = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
        {
            moveInput = -1f;
        }
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
        {
            moveInput = 1f;
        }

        // block (hold L or Left Shift), only on the ground
        bool blockKey = Keyboard.current.lKey.isPressed || Keyboard.current.leftShiftKey.isPressed;
        if (blockKey && isGrounded && isAttacking == false && isHurt == false)
        {
            isBlocking = true;
        }
        else
        {
            isBlocking = false;
        }

        // can't move while attacking, blocking or getting hit
        if (isAttacking || isBlocking || isHurt)
        {
            moveInput = 0f;
        }

        // turn around
        if (moveInput > 0)
        {
            facing = 1;
        }
        else if (moveInput < 0)
        {
            facing = -1;
        }
        transform.localScale = new Vector3(facing, 1, 1);

        // jump
        bool jumpKey = Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame;
        if (jumpKey && isGrounded && isAttacking == false && isBlocking == false && isHurt == false)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            isGrounded = false;
        }

        // attacks: J / left mouse = quick slash, K / right mouse = heavy slash
        bool attack1Key = Keyboard.current.jKey.wasPressedThisFrame;
        bool attack2Key = Keyboard.current.kKey.wasPressedThisFrame;
        if (Mouse.current != null)
        {
            attack1Key = attack1Key || Mouse.current.leftButton.wasPressedThisFrame;
            attack2Key = attack2Key || Mouse.current.rightButton.wasPressedThisFrame;
        }

        if (attack1Key)
        {
            Attack1();
        }
        else if (attack2Key)
        {
            Attack2();
        }

        // send values to the animator
        animator.SetFloat("Speed", Mathf.Abs(moveInput));
        animator.SetFloat("AirSpeedY", rb.linearVelocity.y);
        animator.SetBool("Grounded", isGrounded);
        animator.SetBool("Block", isBlocking);
    }

    void FixedUpdate()
    {
        if (isDead || isHurt)
        {
            return;
        }

        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);
    }

    // ----- Attacks -----

    public void Attack1()
    {
        if (isAttacking == false && isBlocking == false && isHurt == false && isDead == false)
        {
            StartCoroutine(AttackRoutine("Attack1", attack1Damage, attack1HitDelay, attack1Cooldown, attack1Effect));
        }
    }

    public void Attack2()
    {
        if (isAttacking == false && isBlocking == false && isHurt == false && isDead == false)
        {
            StartCoroutine(AttackRoutine("Attack2", attack2Damage, attack2HitDelay, attack2Cooldown, attack2Effect));
        }
    }

    IEnumerator AttackRoutine(string attackName, int damage, float hitDelay, float cooldown, GameObject effect)
    {
        isAttacking = true;
        animator.SetTrigger(attackName);

        // wait for the frame where the sword swings
        yield return new WaitForSeconds(hitDelay);

        if (isDead == false)
        {
            PlayEffect(effect);
            HitEnemies(damage);
        }

        yield return new WaitForSeconds(cooldown - hitDelay);
        isAttacking = false;
    }

    void HitEnemies(int damage)
    {
        // everything inside the sword circle gets hit
        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, attackRange);
        foreach (Collider2D hit in hits)
        {
            BossController boss = hit.GetComponent<BossController>();
            if (boss != null)
            {
                boss.TakeDamage(damage);
            }

            Minion minion = hit.GetComponent<Minion>();
            if (minion != null)
            {
                minion.TakeDamage(damage);
            }
        }
    }

    // ----- Damage -----

    // fromX is where the hit came from, so blocking only works if we face it
    public void TakeDamage(int damage, float fromX)
    {
        if (isDead || isHurt)
        {
            return;
        }

        if (isBlocking)
        {
            // the hit is in front if it comes from the side we are looking at
            bool hitFromFront = false;
            if (fromX > transform.position.x && facing == 1)
            {
                hitFromFront = true;
            }
            if (fromX < transform.position.x && facing == -1)
            {
                hitFromFront = true;
            }

            if (hitFromFront)
            {
                animator.SetTrigger("BlockHit");
                PlayEffect(blockEffect);
                return;
            }
        }

        health = health - damage;

        if (health <= 0)
        {
            health = 0;
            Die();
        }
        else
        {
            animator.SetTrigger("Hurt");
            PlayEffect(hurtEffect);
            StartCoroutine(HurtRoutine(fromX));
        }

        gameManager.UpdateHealthUI();
    }

    IEnumerator HurtRoutine(float fromX)
    {
        isHurt = true;

        // push the player away from the hit
        float direction = 1f;
        if (fromX > transform.position.x)
        {
            direction = -1f;
        }
        rb.linearVelocity = new Vector2(direction * knockback, 3f);

        // red flash
        spriteRenderer.color = new Color(1f, 0.5f, 0.5f);
        yield return new WaitForSeconds(hurtTime);
        spriteRenderer.color = Color.white;

        isHurt = false;
    }

    void Die()
    {
        isDead = true;
        moveInput = 0f;
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        animator.SetBool("Death", true);
        PlayEffect(deathEffect);
        gameManager.GameOver(false);
    }

    public bool IsDead()
    {
        return isDead;
    }

    public void PlayEffect(GameObject effect)
    {
        if (effect != null)
        {
            // turning it off and on again restarts the effect
            effect.SetActive(false);
            effect.SetActive(true);
        }
    }
}
