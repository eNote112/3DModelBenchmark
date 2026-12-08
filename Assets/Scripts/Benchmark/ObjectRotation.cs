using UnityEngine;

public class ObjectRotation : MonoBehaviour
{
    private Vector3 rotationAxis;
    private float rotationSpeed;

    public void Initialize(Vector3 axis, float speed)
    {
        rotationAxis = axis.normalized;
        rotationSpeed = speed;
    }

    private void Update()
    {
        transform.Rotate(
            rotationAxis,
            rotationSpeed * Time.unscaledDeltaTime,
            Space.Self);
    }
}