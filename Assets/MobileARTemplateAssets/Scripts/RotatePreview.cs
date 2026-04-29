using UnityEngine;

public class RotatePreview : MonoBehaviour
{
    public float rotationSpeed = 0.2f;

    private float lastTouchX;

    void Update()
    {
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                lastTouchX = touch.position.x;
            }
            else if (touch.phase == TouchPhase.Moved)
            {
                float deltaX = touch.position.x - lastTouchX;

                // Rotate around Y axis
                transform.Rotate(0, -deltaX * rotationSpeed, 0);

                lastTouchX = touch.position.x;
            }
        }
    }
}
