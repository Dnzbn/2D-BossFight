using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothSpeed = 4f;
    public float minX = -5f;
    public float maxX = 5f;

    void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        // only follow left and right, and stay inside the arena
        float x = Mathf.Clamp(target.position.x, minX, maxX);
        Vector3 wanted = new Vector3(x, transform.position.y, transform.position.z);
        transform.position = Vector3.Lerp(transform.position, wanted, smoothSpeed * Time.deltaTime);
    }
}
