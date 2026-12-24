using UnityEngine;

public class Projectile : MonoBehaviour
{
    public Rigidbody2D rb;
    public Vector2 direction = Vector2.left;
    public float speed = 7f;
    public int damage = 12;
    public float lifeTime = 5f;
    public GameObject impactEffect;

    void Start()
    {
        rb.linearVelocity = direction * speed;

        // flip the orb when it flies to the left
        if (direction.x < 0)
        {
            transform.localScale = new Vector3(-transform.localScale.x, transform.localScale.y, 1);
        }

        // clean up if it never hits anything
        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null)
        {
            player.TakeDamage(damage, transform.position.x);
            Explode();
        }
        else if (other.gameObject.name == "Ground" || other.gameObject.name == "Wall")
        {
            Explode();
        }
    }

    void Explode()
    {
        if (impactEffect != null)
        {
            Instantiate(impactEffect, transform.position, Quaternion.identity);
        }
        Destroy(gameObject);
    }
}
