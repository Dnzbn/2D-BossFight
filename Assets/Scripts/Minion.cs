using System.Collections;
using UnityEngine;

public class Minion : MonoBehaviour
{
    [Header("References")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public PlayerController player;
    public BossController boss;

    [Header("Stats")]
    public int maxHealth = 30;
    public int health = 30;
    public int damage = 8;
    public float flySpeed = 2.5f;
    public float attackRange = 1.4f;
    public float attackHitDelay = 0.45f;
    public float attackCooldown = 1.5f;

    [Header("Particle Effects")]
    public GameObject hurtEffect;
    public GameObject deathEffect;

    bool isAttacking = false;
    bool isHurt = false;
    bool isDead = false;
    float cooldownTimer = 0f;

    void Start()
    {
        health = maxHealth;
    }

    void Update()
    {
        if (isDead || player == null)
        {
            return;
        }

        // the minions die with their master
        if (boss != null && boss.IsDead())
        {
            TakeDamage(999);
            return;
        }

        cooldownTimer = cooldownTimer - Time.deltaTime;

        if (player.IsDead())
        {
            return;
        }

        // look at the player
        if (player.transform.position.x < transform.position.x)
        {
            transform.localScale = new Vector3(-1, 1, 1);
        }
        else
        {
            transform.localScale = new Vector3(1, 1, 1);
        }

        if (isAttacking || isHurt)
        {
            return;
        }

        // fly to the player's chest
        Vector3 target = player.transform.position + new Vector3(0, 1.1f, 0);
        float distance = Vector2.Distance(transform.position, target);

        if (distance > attackRange * 0.8f)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, flySpeed * Time.deltaTime);
        }

        if (distance <= attackRange && cooldownTimer <= 0f)
        {
            StartCoroutine(AttackRoutine());
        }
    }

    IEnumerator AttackRoutine()
    {
        isAttacking = true;
        cooldownTimer = attackCooldown;
        animator.SetTrigger("Attack");

        // wait for the bite frame
        yield return new WaitForSeconds(attackHitDelay);

        if (isDead == false)
        {
            Vector3 target = player.transform.position + new Vector3(0, 1.1f, 0);
            if (Vector2.Distance(transform.position, target) <= attackRange + 0.3f)
            {
                player.TakeDamage(damage, transform.position.x);
            }
        }

        yield return new WaitForSeconds(0.3f);
        isAttacking = false;
    }

    public void TakeDamage(int amount)
    {
        if (isDead)
        {
            return;
        }

        health = health - amount;

        if (health <= 0)
        {
            health = 0;
            StartCoroutine(Die());
        }
        else
        {
            animator.SetTrigger("Hurt");
            PlayEffect(hurtEffect);
            StartCoroutine(HurtRoutine());
        }
    }

    IEnumerator HurtRoutine()
    {
        isHurt = true;

        // small push away from the player
        float direction = 1f;
        if (transform.position.x < player.transform.position.x)
        {
            direction = -1f;
        }
        float timer = 0f;
        while (timer < 0.25f)
        {
            transform.position = transform.position + new Vector3(direction * 4f * Time.deltaTime, 0, 0);
            timer = timer + Time.deltaTime;
            yield return null;
        }

        isHurt = false;
    }

    IEnumerator Die()
    {
        isDead = true;
        animator.SetBool("Death", true);

        // tell the boss one minion is gone
        if (boss != null)
        {
            boss.minionCount = boss.minionCount - 1;
        }
        GetComponent<Collider2D>().enabled = false;

        // fall to the ground
        float timer = 0f;
        while (timer < 0.6f)
        {
            transform.position = transform.position + new Vector3(0, -4f * Time.deltaTime, 0);
            timer = timer + Time.deltaTime;
            yield return null;
        }

        if (deathEffect != null)
        {
            Instantiate(deathEffect, transform.position, Quaternion.identity);
        }
        Destroy(gameObject, 0.2f);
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
