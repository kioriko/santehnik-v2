using UnityEngine;
using UnityEngine.InputSystem;

// Игрок от первого лица: WASD, мышь, Shift — бег, Пробел — прыжок, F — фонарь.
public class PlayerController : MonoBehaviour
{
    public Camera cam;
    public Light flashlight;
    public bool frozen = false;
    public float walkSpeed = 3.2f;
    public float sprintSpeed = 5.4f;
    public float gravity = -20f;

    CharacterController cc;
    public float pitch = 0f;
    public float recoilOffset = 0f; // внешняя отдача камеры (положительная — вверх по этой системе)
    float vy = 0f;
    int readyFrame = 0;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
    }

    void Start()
    {
        // первые кадры после захвата курсора пропускаем: мышь даёт ложный скачок delta
        readyFrame = Time.frameCount + 3;
    }

    public void ApplySettings()
    {
        if (cam != null) cam.fieldOfView = GameSettings.Fov;
    }

    public float GetPitch() { return pitch; }

    public void SetPitch(float p)
    {
        pitch = Mathf.Clamp(p, -80f, 80f);
        if (cam != null) cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void Update()
    {
        if (frozen) return;

        var kb = Keyboard.current;
        var mouse = Mouse.current;

        Vector3 move = Vector3.zero;
        float speed = walkSpeed;

        if (kb != null)
        {
            Vector2 inp = Vector2.zero;
            if (kb.wKey.isPressed) inp.y += 1f;
            if (kb.sKey.isPressed) inp.y -= 1f;
            if (kb.aKey.isPressed) inp.x -= 1f;
            if (kb.dKey.isPressed) inp.x += 1f;

            Vector3 dir = transform.right * inp.x + transform.forward * inp.y;
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            if (kb.leftShiftKey.isPressed) speed = sprintSpeed;
            move = dir * speed;

            if (kb.spaceKey.wasPressedThisFrame && cc.isGrounded) vy = 5.2f;

            if (kb.fKey.wasPressedThisFrame && flashlight != null)
                flashlight.enabled = !flashlight.enabled;
        }

        if (mouse != null && Time.frameCount > readyFrame)
        {
            Vector2 d = mouse.delta.ReadValue();
            float sens = 0.075f * GameSettings.Sensitivity;
            transform.Rotate(0f, d.x * sens, 0f, Space.World);
            pitch = Mathf.Clamp(pitch - d.y * sens, -80f, 80f);
        }
        if (cam != null) cam.transform.localRotation = Quaternion.Euler(pitch + recoilOffset, 0f, 0f);

        if (cc.isGrounded && vy < 0f) vy = -2f;
        vy += gravity * Time.deltaTime;

        cc.Move((move + Vector3.up * vy) * Time.deltaTime);
    }
}
