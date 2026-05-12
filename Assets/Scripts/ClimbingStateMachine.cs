using System;

public class ClimbingStateMachine
{
    public enum StateType { Climb, Free, Fall, Finish }

    IClimbingState currentState;
    PlayerController playerController;

    ClimbingStates.Climb climbingState;
    ClimbingStates.Free freeState;
    ClimbingStates.Fall fallingState;
    ClimbingStates.Finish finishingState;


    public IClimbingState CurrentState => currentState;
    public ClimbingStates.Climb ClimbingState => climbingState;
    public ClimbingStates.Free FreeState => freeState;
    public ClimbingStates.Fall FallingState => fallingState;
    public ClimbingStates.Finish FinishingState => finishingState;

    public PlayerController PlayerController => playerController;

    public ClimbingStateMachine(PlayerController playerContorller, StateType initialState)
    {
        this.playerController = playerContorller;

        InitStates();
        currentState = initialState switch
        {
            StateType.Climb => climbingState,
            StateType.Free => freeState,
            StateType.Fall => fallingState,
            StateType.Finish => finishingState,
            _ => throw new ArgumentOutOfRangeException(nameof(initialState),  $"Not expected state value: {initialState}")
        };
        currentState.OnEnter();
    }

    void InitStates()
    {
        climbingState = new ClimbingStates.Climb(this);
        freeState = new ClimbingStates.Free(this);
        fallingState = new ClimbingStates.Fall(this);
        finishingState = new ClimbingStates.Finish();
    }

    public void Transition(IClimbingState newState)
    {
        currentState.OnExit();
        currentState = newState;
        currentState.OnEnter();
    }

}
