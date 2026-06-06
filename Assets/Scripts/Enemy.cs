using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]

public class Enemy : MonoBehaviour
{
    private Rigidbody2D rb2d;

    [SerializeField] private float moveSpeed;
    [SerializeField] private float moveDuration;

    private void Awake()
    {
        rb2d = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        MoveLoop(this.GetCancellationTokenOnDestroy()).Forget();
    }

    private async UniTask MoveLoop(CancellationToken token)
    {
        float moveDirection = 1;

        while (!token.IsCancellationRequested)
        {
            float timer = 0;

            moveDirection *= -1f;

            var currentScale = transform.localScale;
            currentScale.x *= -1f;

            transform.localScale = currentScale;

            while (timer < moveDuration)
            {
                if (token.IsCancellationRequested) return;

                timer += Time.deltaTime;

                var currentVelocity = rb2d.linearVelocity;

                var newVelocity = new Vector2(moveDirection * moveSpeed, currentVelocity.y);

                rb2d.linearVelocity = newVelocity;

                Vector3 scale = transform.localScale;

                scale.y = Mathf.Sign(transform.parent.lossyScale.y);

                transform.localScale = new Vector3(
                    transform.localScale.x,
                    scale.y,
                    transform.localScale.z);
            

                            await UniTask.Yield(PlayerLoopTiming.Update, token);
            }
        }
    }
}
