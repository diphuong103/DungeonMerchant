using UnityEngine;

// Di chuyen top-down don gian. Collider cua player chi la hop nho o chan -> di sau tan cay duoc, nhung khong xuyen than cay/da/tuong.
[RequireComponent(typeof(Rigidbody2D))]
public class SwampPlayerController : MonoBehaviour
{
    public float speed = 3.5f;       // don vi/giay (1 don vi = 1 o = 48px)
    Rigidbody2D rb; Vector2 input;

    void Awake() { rb = GetComponent<Rigidbody2D>(); rb.gravityScale = 0f; rb.freezeRotation = true; }
    void Update()
    {
        // Input System (the legacy Input Manager is disabled for this project).
        var k = UnityEngine.InputSystem.Keyboard.current;
        if (k == null) { input = Vector2.zero; return; }
        float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
        float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
        input = new Vector2(x, y).normalized;
    }
    void FixedUpdate() { rb.MovePosition(rb.position + input * speed * Time.fixedDeltaTime); }
}
