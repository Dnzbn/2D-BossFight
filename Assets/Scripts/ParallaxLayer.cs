using UnityEngine;

// moves a background layer slower than the camera (far away)
// or faster than the camera (foreground), like Hollow Knight
public class ParallaxLayer : MonoBehaviour
{
    public Transform cam;

    // 0 = moves with the world, 1 = stuck to the camera, below 0 = foreground
    public float parallaxEffect = 0.5f;

    Vector3 lastCamPosition;

    void Start()
    {
        lastCamPosition = cam.position;
    }

    void LateUpdate()
    {
        // move the layer by a part of how much the camera moved
        Vector3 camMove = cam.position - lastCamPosition;
        transform.position = transform.position + new Vector3(camMove.x * parallaxEffect, 0, 0);
        lastCamPosition = cam.position;
    }
}
