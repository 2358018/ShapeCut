using System;
using UnityEngine;

// LevelSelect 양의 애니메이션을 조건에 맞게 재생합니다.
// 우선순위: 달리기 > 점프 > 호버 > 잔디 먹기 > 기본
public class SheepSelectAnim : MonoBehaviour
{
    const string Idle = "sheepmove";
    const string Graze = "sheepmove_1";
    const string Hover = "sheepmove_2";
    const string Jump = "sheepmove_3";
    const string Run = "sheepmove_4";

    [SerializeField] Animator animator;
    [SerializeField] float grazeWaitMin = 4f;
    [SerializeField] float grazeWaitMax = 10f;

    enum State { Idle, Graze, Hover, Jump, Run }

    State state = State.Idle;
    bool hovering;
    bool running;
    float grazeTimer;
    float jumpTimeout;
    Action jumpFinished;

    public bool IsJumping { get { return state == State.Jump; } }

    void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    void OnEnable()
    {
        hovering = false;
        running = false;
        jumpFinished = null;
        PlayIdle(true);
    }

    void OnDisable()
    {
        jumpFinished = null;
    }

    void Update()
    {
        if (animator == null)
            return;

        if (state == State.Run)
            return;

        if (state == State.Jump)
        {
            jumpTimeout -= Time.deltaTime;
            if (!ClipFinished(Jump) && jumpTimeout > 0f)
                return;

            Action done = jumpFinished;
            jumpFinished = null;
            done?.Invoke();

            // 팝업이 열리며 선택이 풀렸으면 기본으로, 아직 고른 상태면 호버로 돌아갑니다.
            if (hovering) PlayHover();
            else PlayIdle(true);
            return;
        }

        if (state == State.Graze && ClipFinished(Graze))
        {
            PlayIdle(true);
            return;
        }

        if (state == State.Idle)
        {
            grazeTimer -= Time.deltaTime;
            if (grazeTimer <= 0f)
                PlayGraze();
        }
    }

    public void SetHover(bool value)
    {
        hovering = value;
        if (running || state == State.Jump)
            return;

        if (hovering) PlayHover();
        else PlayIdle(true);
    }

    // 점프를 재생합니다. 끝나면 onFinished를 호출합니다.
    // 달리는 중이면 false를 돌려 주고, 점프를 시작하지 않습니다.
    public bool PlayJump(Action onFinished)
    {
        if (running)
            return false;

        if (state == State.Jump)
            return true;

        if (animator == null)
        {
            onFinished?.Invoke();
            return true;
        }

        jumpFinished = onFinished;
        jumpTimeout = 1.5f;
        state = State.Jump;
        PlayState(Jump);
        return true;
    }

    public void SetRunning(bool value)
    {
        running = value;
        if (running)
        {
            jumpFinished = null;
            state = State.Run;
            PlayState(Run);
            return;
        }

        if (hovering) PlayHover();
        else PlayIdle(true);
    }

    void PlayIdle(bool resetGrazeTimer)
    {
        state = State.Idle;
        PlayState(Idle);
        if (resetGrazeTimer)
            ResetGrazeTimer();
    }

    void PlayHover()
    {
        if (state == State.Hover)
            return;

        state = State.Hover;
        PlayState(Hover);
    }

    void PlayGraze()
    {
        state = State.Graze;
        PlayState(Graze);
    }

    void PlayState(string stateName)
    {
        if (animator == null)
            return;

        animator.Play(stateName, 0, 0f);
    }

    void ResetGrazeTimer()
    {
        grazeTimer = UnityEngine.Random.Range(grazeWaitMin, grazeWaitMax);
    }

    bool ClipFinished(string clipName)
    {
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        return info.IsName(clipName) && info.normalizedTime >= 1f && !animator.IsInTransition(0);
    }
}
