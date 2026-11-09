using System;
using UnityEngine;

/// <summary>
/// 현재 게임 상태(낮/밤/결과)와 N일차를 가진다.
/// 다른 시스템은 Instance로 읽고, StateChanged로 전환 알림을 받는다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    public GameState CurrentState { get; private set; } = GameState.Day;
    public int Day { get; private set; } = 1;

    /// <summary>(이전 상태, 새 상태)</summary>
    public event Action<GameState, GameState> StateChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("GameStateManager가 씬에 2개 이상 있습니다. 중복을 제거합니다.", this);
            Destroy(this);
            return;
        }

        Instance = this;
        CurrentState = GameState.Day;
        Day = 1;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void SetState(GameState next)
    {
        if (next == CurrentState) return;

        GameState prev = CurrentState;
        CurrentState = next;
        StateChanged?.Invoke(prev, next);
    }

    /// <summary>다음 차수로 (2-5 급습 성공 후).</summary>
    public void AdvanceDay()
    {
        Day++;
    }
}
