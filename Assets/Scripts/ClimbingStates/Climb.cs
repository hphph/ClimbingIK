using UnityEngine;

namespace ClimbingStates
{
    public class Climb : IClimbingState
    {
        ClimbingStateMachine climbingStateMachine;
        PlayerController playerController;

        public Climb(ClimbingStateMachine stateMachine)
        {
            climbingStateMachine = stateMachine;
            playerController = stateMachine.PlayerController;
        }

        public void OnEnter()
        {
            Debug.Log("Climb OnEnter()");
        }

        public void OnExit()
        {
            Debug.Log("Climb OnExit()");

        }

        public void OnFixedUpdate()
        {
            playerController.AssignNearbyHolds();
        }

        public void OnUpdate()
        {
            playerController.ClimbingMovement();
            playerController.UpdateInUseHolds();
            if(Input.GetKeyDown(KeyCode.Space)) climbingStateMachine.Transition(climbingStateMachine.FallingState);
        }
    }
}