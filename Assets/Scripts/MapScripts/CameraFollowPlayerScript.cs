using UnityEngine;

public class CameraFollowPlayer : MonoBehaviour
{
    public Transform playerTarget; // Assign your PlayerTarget here
    public Vector3 offset = new Vector3(0, 10, -10); // Camera height & distance

    void LateUpdate()
    {
        if (playerTarget != null)
        {
            // Keep camera at player position + offset
            transform.position = playerTarget.position + offset;

            // Optional: make camera look at the player
            transform.LookAt(playerTarget);
        }
    }
}