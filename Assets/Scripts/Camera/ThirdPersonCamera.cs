using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.OnScreen;

public class ThirdPersonCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField]
    private Vector3 offset =
        new Vector3(0.85f, 0.25f, -3f);

    [SerializeField] private float sensitivity = 0.15f;
    [SerializeField] private OnScreenStick lookStick;
    [SerializeField, Min(1f)] private float mobileSensitivity = 120f;

    [Header("Тряска при получении урона")]
    [SerializeField] private bool damageShakeEnabled = true;
    [SerializeField, Min(0f)] private float shakeDuration = 0.18f;
    [SerializeField, Min(0f)] private float shakeStrength = 0.045f;
    [SerializeField, Min(1f)] private float shakeFrequency = 22f;

    private Health targetHealth;
    private float shakeRemaining;

    private const float ShoulderHeight = 0.55f;
    private const float CameraRadius = 0.2f;
    private const float WallPadding = 0.05f;

    private float yaw;
    private float pitch = 20f;

    private void OnEnable()
    {
        if (target == null)
            return;

        targetHealth = target.GetComponentInParent<Health>();

        if (targetHealth != null)
            targetHealth.Damaged += HandleDamage;
    }

    private void OnDisable()
    {
        if (targetHealth != null)
            targetHealth.Damaged -= HandleDamage;

        targetHealth = null;
        shakeRemaining = 0f;
    }

    private void HandleDamage()
    {
        if (damageShakeEnabled)
            shakeRemaining = shakeDuration;
    }

    private Vector3 GetShakeOffset()
    {
        if (!damageShakeEnabled || shakeRemaining <= 0f || shakeDuration <= 0f)
        {
            shakeRemaining = 0f;
            return Vector3.zero;
        }

        shakeRemaining = Mathf.Max(0f, shakeRemaining - Time.deltaTime);
        float fade = Mathf.Clamp01(shakeRemaining / shakeDuration);
        float phase = Time.time * shakeFrequency * Mathf.PI * 2f;

        return new Vector3(
            Mathf.Sin(phase),
            Mathf.Sin(phase * 1.17f + 1.2f),
            0f
        ) * shakeStrength * fade * fade;
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f)
            return;

        if (target == null)
        {
            return;
        }

        Vector2 delta = ReadLookDelta();

        yaw += delta.x;
        pitch = Mathf.Clamp(pitch - delta.y, -45f, 45f);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = target.position + Vector3.up * ShoulderHeight;
        Vector3 cameraOffset = rotation * (offset + GetShakeOffset());

        float distance = cameraOffset.magnitude;
        Vector3 direction = cameraOffset.normalized;

        if (Physics.SphereCast(
                pivot,
                CameraRadius,
                direction,
                out RaycastHit hit,
                distance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
        {
            distance = Mathf.Max(
                0f,
                hit.distance - WallPadding
            );
        }

        transform.SetPositionAndRotation(
            pivot + direction * distance,
            rotation
        );
    }

    private Vector2 ReadLookDelta()
    {
        if (MobileInputMode.IsActive)
        {
            if (lookStick != null &&
                lookStick.isActiveAndEnabled &&
                lookStick.control is Vector2Control stick)
            {
                return stick.ReadValue()
                    * mobileSensitivity
                    * Time.deltaTime;
            }

            return Vector2.zero;
        }

        Mouse mouse = Mouse.current;

        if (mouse != null &&
            Cursor.lockState == CursorLockMode.Locked)
        {
            return mouse.delta.ReadValue() * sensitivity;
        }

        return Vector2.zero;
    }
}