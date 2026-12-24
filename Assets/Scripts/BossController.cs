using System.Collections;
using UnityEngine;

public class BossController : MonoBehaviour
{
    [Header("References")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public Transform player;
    public GameManager gameManager;

    [Header("Health")]
    public int maxHealth = 200;
    public int health = 200;
    public int phase = 1;

    [Header("Projectile")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    public float projectileSpeed = 7f;
    public int projectileDamage = 12;

    [Header("Timing")]
    public float startDelay = 2f;
    public float castDelay = 0.35f;
    public float attackDelay = 2.5f;
    public float phase2AttackDelay = 1.4f;

    [Header("Phase 2")]
    public Color angryColor = new Color(1f, 0.45f, 0.45f);
    public float phase2MoveSpeed = 2.5f;
    public float walkTime = 1.2f;

    [Header("Minions")]
    public GameObject minionPrefab;
    public Transform[] minionSpawnPoints;
    public int maxMinions = 3;
    public int minionCount = 0;
    public float summonDelay = 10f;

    [Header("Particle Effects")]
    public GameObject castEffect;
    public GameObject hurtEffect;
    public GameObject phase2Effect;
    public GameObject rageAura;
    public GameObject deathEffect;
    public GameObject summonEffect;

    bool isAttacking = false;
    bool isWalking = false;
    bool isChangingPhase = false;
    bool isDead = false;
    bool summonedHalfHealth = false;
    float summonTimer = 0f;

    void Start()
    {
        health = maxHealth;
        rageAura.SetActive(false);
        StartCoroutine(BossLoop());
    }

    void Update()
    {
        if (isDead)
        {
            return;
        }

        // in phase 2 the wizard walks towards the player
        if (isWalking)
        {
            float distance = player.position.x - transform.position.x;

            if (distance > 3f)
            {
                transform.position = transform.position + new Vector3(phase2MoveSpeed * Time.deltaTime, 0, 0);
            }
            else if (distance < -3f)
            {
                transform.position = transform.position - new Vector3(phase2MoveSpeed * Time.deltaTime, 0, 0);
            }

            FacePlayer();
        }

        // in phase 2 the wizard calls new minions every few seconds
        if (phase == 2 && isChangingPhase == false)
        {
            summonTimer = summonTimer + Time.deltaTime;
            if (summonTimer >= summonDelay)
            {
                summonTimer = 0f;
                SummonMinions(1);
            }
        }
    }

    // ----- Attack Loop -----

    IEnumerator BossLoop()
    {
        yield return new WaitForSeconds(startDelay);

        // attack again and again until someone dies
        while (isDead == false && gameManager.isGameOver == false)
        {
            if (isChangingPhase)
            {
                yield return null;
            }
            else
            {
                // angry wizard walks for a bit before attacking
                if (phase == 2)
                {
                    isWalking = true;
                    animator.SetFloat("Speed", 1f);
                    yield return new WaitForSeconds(walkTime);
                    isWalking = false;
                    animator.SetFloat("Speed", 0f);
                }

                // phase 2 also uses the second attack animation
                string attackName = "Attack1";
                if (phase == 2 && Random.value < 0.5f)
                {
                    attackName = "Attack2";
                }

                isAttacking = true;
                FacePlayer();
                animator.SetTrigger(attackName);

                // wait for the frame where the spell comes out
                yield return new WaitForSeconds(castDelay);

                if (isDead == false && isChangingPhase == false && gameManager.isGameOver == false)
                {
                    PlayEffect(castEffect);

                    if (phase == 1)
                    {
                        ShootProjectiles(1);
                    }
                    else
                    {
                        ShootProjectiles(3);
                    }
                }

                yield return new WaitForSeconds(0.4f);
                isAttacking = false;

                if (phase == 1)
                {
                    yield return new WaitForSeconds(attackDelay);
                }
                else
                {
                    yield return new WaitForSeconds(phase2AttackDelay);
                }
            }
        }
    }

    void ShootProjectiles(int count)
    {
        // aim at the middle of the player
        Vector3 target = player.position + new Vector3(0, 1f, 0);
        Vector3 direction = (target - firePoint.position).normalized;

        SpawnOrb(direction);

        // two more orbs, one a bit higher and one a bit lower
        if (count == 3)
        {
            SpawnOrb(direction + new Vector3(0, 0.3f, 0));
            SpawnOrb(direction + new Vector3(0, -0.3f, 0));
        }
    }

    void SpawnOrb(Vector3 direction)
    {
        GameObject orb = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
        Projectile projectile = orb.GetComponent<Projectile>();
        projectile.direction = direction.normalized;
        projectile.speed = projectileSpeed;
        projectile.damage = projectileDamage;
    }

    void FacePlayer()
    {
        if (player.position.x < transform.position.x)
        {
            transform.localScale = new Vector3(-1, 1, 1);
        }
        else
        {
            transform.localScale = new Vector3(1, 1, 1);
        }
    }

    // ----- Damage -----

    public void TakeDamage(int damage)
    {
        if (isDead || isChangingPhase)
        {
            return;
        }

        health = health - damage;
        PlayEffect(hurtEffect);

        if (health <= 0)
        {
            health = 0;

            if (phase == 1)
            {
                StartCoroutine(PhaseTwo());
            }
            else
            {
                Die();
            }
        }
        else
        {
            // only play hurt when not casting, so the spell isn't cut in half
            if (isAttacking == false)
            {
                animator.SetTrigger("Hurt");
            }
            StartCoroutine(HitFlash());

            // at half health the wizard calls his first minion
            if (phase == 1 && summonedHalfHealth == false && health <= maxHealth / 2)
            {
                summonedHalfHealth = true;
                SummonMinions(1);
            }
        }

        gameManager.UpdateHealthUI();
    }

    IEnumerator HitFlash()
    {
        spriteRenderer.color = Color.white * 2f;
        yield return new WaitForSeconds(0.1f);

        if (phase == 2)
        {
            spriteRenderer.color = angryColor;
        }
        else
        {
            spriteRenderer.color = Color.white;
        }
    }

    IEnumerator PhaseTwo()
    {
        isChangingPhase = true;
        isWalking = false;
        animator.SetFloat("Speed", 0f);
        animator.SetTrigger("Hurt");
        gameManager.ShowPhaseText();

        yield return new WaitForSeconds(0.6f);

        // he gets angry
        PlayEffect(phase2Effect);
        rageAura.SetActive(true);
        spriteRenderer.color = angryColor;
        animator.SetTrigger("Attack2");

        // fill the health bar back up
        while (health < maxHealth)
        {
            health = health + 4;
            if (health > maxHealth)
            {
                health = maxHealth;
            }
            gameManager.UpdateHealthUI();
            yield return new WaitForSeconds(0.02f);
        }

        phase = 2;
        projectileDamage = projectileDamage + 3;
        animator.speed = 1.2f;
        SummonMinions(2);

        yield return new WaitForSeconds(0.5f);
        isChangingPhase = false;
    }

    void Die()
    {
        isDead = true;
        isWalking = false;
        StopAllCoroutines();
        animator.speed = 1f;
        animator.SetFloat("Speed", 0f);
        animator.SetBool("Death", true);
        spriteRenderer.color = Color.white;
        rageAura.SetActive(false);
        PlayEffect(deathEffect);

        // the minions see this and die too (see Minion.cs)
        gameManager.GameOver(true);
    }

    // ----- Minions -----

    void SummonMinions(int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            if (minionCount >= maxMinions)
            {
                return;
            }

            // pick a random spawn point, and move each minion a bit so they don't overlap
            Transform spawnPoint = minionSpawnPoints[Random.Range(0, minionSpawnPoints.Length)];
            Vector3 spawnPosition = spawnPoint.position + new Vector3(i * 1.5f, 0, 0);

            GameObject minion = Instantiate(minionPrefab, spawnPosition, Quaternion.identity);
            minion.GetComponent<Minion>().player = player.GetComponent<PlayerController>();
            minion.GetComponent<Minion>().boss = this;
            Instantiate(summonEffect, spawnPosition, Quaternion.identity);

            minionCount = minionCount + 1;
        }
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
