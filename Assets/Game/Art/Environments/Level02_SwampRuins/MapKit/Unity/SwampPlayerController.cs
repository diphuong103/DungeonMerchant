using UnityEngine;

// Di chuyen top-down don gian. Collider cua player chi la hop nho o chan -> di sau tan cay duoc, nhung khong xuyen than cay/da/tuong.
[RequireComponent(typeof(Rigidbody2D))]
public class SwampPlayerController : MonoBehaviour
{
    public float speed = 3.5f;       // don vi/giay (1 don vi = 1 o = 48px)
    Rigidbody2D rb; Vector2 input;

    void Awake() { rb = GetComponent<Rigidbody2D>(); rb.gravityScale = 0f; rb.freezeRotation = true; }
    void Update() { input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized; }
    void FixedUpdate() { rb.MovePosition(rb.position + input * speed * Time.fixedDeltaTime); }
}
