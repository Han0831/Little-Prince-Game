using UnityEngine;

public class IdleAnimation : StateMachineBehaviour
{
    [SerializeField] private float timeUntilIdle = 5f;
    [SerializeField] private int numberIdle = 3;

    private float waitTime;
    private bool isIdle;
    private int lastLoop;

    public override void OnStateEnter(
        Animator animator,
        AnimatorStateInfo stateInfo,
        int layerIndex)
    {
        waitTime = 0f;
        isIdle = false;
        lastLoop = Mathf.FloorToInt(stateInfo.normalizedTime);

        animator.SetFloat("IdleAnimation", 0f);
    }

    public override void OnStateUpdate(
        Animator animator,
        AnimatorStateInfo stateInfo,
        int layerIndex)
    {
        int currentLoop = Mathf.FloorToInt(stateInfo.normalizedTime);

        // Wait before choosing a special idle
        if (!isIdle)
        {
            waitTime += Time.deltaTime;

            if (waitTime >= timeUntilIdle)
            {
                isIdle = true;

                // Random value: 1, 3, or 5
                int idleAnimation =
                    Random.Range(1, numberIdle + 1) * 2 - 1;

                animator.SetFloat(
                    "IdleAnimation",
                    idleAnimation
                );

                lastLoop = currentLoop;
            }
        }

        // Special idle completed
        if (isIdle && currentLoop > lastLoop)
        {
            isIdle = false;
            waitTime = 0f;

            animator.SetFloat("IdleAnimation", 0f);

            lastLoop = currentLoop;
        }
    }
}