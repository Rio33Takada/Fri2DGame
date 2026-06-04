using UnityEngine;
using UnityEngine.InputSystem;
using Cysharp.Threading;
using R3;
using Cysharp.Threading.Tasks;
using System.Threading;

[RequireComponent(typeof(Rigidbody2D))]

public class PlayerController : MonoBehaviour
{
    private Rigidbody2D rb2d;

    [SerializeField] private Transform worldTransform;

    [SerializeField] private float moveSpeed;

    private float moveDirection;

    [SerializeField] private float jumpPower;

    private bool isJumpReserve;

    private bool isGround;

    [SerializeField] LayerMask groundLayer;

    private bool isReverseReserve;

    private bool isAnimating;

    private void Awake()
    {
        rb2d = GetComponent<Rigidbody2D>();

        isReverseReserve = false;
        isJumpReserve = false;
    }

    private void FixedUpdate()
    {
        Move();
        CheckGround();
        Jump();
        Reverse();
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        moveDirection = context.ReadValue<float>();

        if (context.canceled) moveDirection = 0f;
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if(context.performed) isJumpReserve = true;
    }

    public void OnReverse(InputAction.CallbackContext context)
    {
        if (context.performed) isReverseReserve = true;
    }

    private void Move()
    {
        if (!isGround) return;

        var currentVelocity = rb2d.linearVelocity;

        var newVelocity = new Vector2(moveDirection * moveSpeed * Time.deltaTime, currentVelocity.y);

        rb2d.linearVelocity = newVelocity;
    }

    private void Jump()
    {
        if (!isJumpReserve) return;
        isGround = false;
        isJumpReserve = false;

        var currentVelocity = rb2d.linearVelocity;

        var newVelocity = new Vector2(currentVelocity.x, jumpPower);

        rb2d.linearVelocity = newVelocity;
    }

    private void Reverse()
    {
        if(isAnimating || !isReverseReserve) return;
        isReverseReserve = false;
        FlipAnimation(this.GetCancellationTokenOnDestroy()).Forget();
    }

    private bool CheckGround()
    {
        RaycastHit2D hit = Physics2D.BoxCast(
            transform.position,
            transform.localScale * 0.99f,
            0f,
            Vector2.down,
            0.02f,
            groundLayer);

        isGround = hit.collider != null;

        return isGround;
    }

    private async UniTask FlipAnimation(CancellationToken token)
    {
        isAnimating = true;

        float previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        try
        {
            Vector3 startScale = worldTransform.localScale;

            Vector3 endScale = startScale;
            endScale.y *= -1f;

            const float duration = 0.5f;
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(timer / duration);

                worldTransform.localScale = Vector3.Lerp(startScale, endScale, t);

                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }

            worldTransform.localScale = endScale;
        }
        finally
        {
            isAnimating = false;
            Time.timeScale = previousTimeScale;
        }
    }
}
