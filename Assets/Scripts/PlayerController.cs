using UnityEngine;
using UnityEngine.InputSystem;
using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine.UI;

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

    [SerializeField] private Text gameoverText;
    [SerializeField] private Text gameclearText;

    [SerializeField] private Image spaceDark;
    [SerializeField] private Image spaceLight;

    [SerializeField] private InputActionReference holdAction;

    [SerializeField] private Image aDark;
    [SerializeField] private Image aLight;

    [SerializeField] private Image dDark;
    [SerializeField] private Image dLight;

    private bool canMove;

    private void Awake()
    {
        rb2d = GetComponent<Rigidbody2D>();

        isReverseReserve = false;
        isJumpReserve = false;

        gameoverText.gameObject.SetActive(false);
        gameclearText.gameObject.SetActive(false);

        canMove = true;
    }

    private void Update()
    {
        float progress = holdAction.action.GetTimeoutCompletionPercentage();
        UpdateGauge(progress);

        if (moveDirection < 0)
        {
            aDark.fillAmount = 0;
            aLight.fillAmount = 1;
        }
        else if (moveDirection > 0)
        {
            dDark.fillAmount = 0;
            dLight.fillAmount = 1;
        }
        else
        {
            aDark.fillAmount = 1;
            aLight.fillAmount = 0;
            dDark.fillAmount = 1;
            dLight.fillAmount = 0;
        }
    }

    private void FixedUpdate()
    {
        if (!canMove) return;
        CheckGround();
        Move();
        UpdateView();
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

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Enemy"))
        {
            GameOver();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Goal"))
        {
            GameClear();
        }
    }

    private void UpdateGauge(float progress)
    {
        spaceDark.fillAmount = 1f - progress;
        spaceLight.fillAmount = progress;
    }

    private void GameClear()
    {
        gameclearText.gameObject.SetActive(true);
        canMove = false;
    }

    private void GameOver()
    {
        gameoverText.gameObject.SetActive(true);
        canMove = false;
    }

    private void Move()
    {
        if (!isGround) return;

        var currentVelocity = rb2d.linearVelocity;

        var newVelocity = new Vector2(moveDirection * moveSpeed, currentVelocity.y);

        rb2d.linearVelocity = newVelocity;
    }

    private void Jump()
    {
        if (!isJumpReserve || !CheckGround()) return;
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

    private void UpdateView()
    {
        if (moveDirection == 0) return;

        var absScaleX = Mathf.Abs(transform.localScale.x);

        var newScale = transform.localScale;
        newScale.x = absScaleX * moveDirection;

        transform.localScale = newScale;
    }

    private bool CheckGround()
    {
        var box = new Vector2(
            Mathf.Abs(transform.localScale.x) * 0.75f,
            Mathf.Abs(transform.localScale.y) * 0.5f
        );

        var origin = transform.position;
        origin.y -= box.y * 0.5f;

        RaycastHit2D hit = Physics2D.BoxCast(
            origin,
            box,
            0f,
            Vector2.down,
            0.1f,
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
            // 親の生成.
            var flipParent = new GameObject("FlipParent");
            var parentTransform = flipParent.transform;

            parentTransform.position = transform.position;

            worldTransform.SetParent(parentTransform, true);

            // アニメーションの設定.
            Vector3 startScale = parentTransform.localScale;

            Vector3 endScale = startScale;
            endScale.y *= -1f;

            const float duration = 0.5f;
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(timer / duration);

                parentTransform.localScale = Vector3.Lerp(startScale, endScale, t);

                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }

            parentTransform.localScale = endScale;

            worldTransform.SetParent(null, true);

            Destroy(flipParent);
        }
        finally
        {
            isAnimating = false;
            Time.timeScale = previousTimeScale;
        }
    }
}
