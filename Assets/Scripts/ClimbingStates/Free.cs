using UnityEngine;

namespace ClimbingStates
{
    public class Free : IClimbingState
    {
        ClimbingStateMachine climbingStateMachine;
        PlayerController playerController;

        public Free(ClimbingStateMachine stateMachine)
        {
            climbingStateMachine = stateMachine;
            playerController = stateMachine.PlayerController;
        }

        public void OnEnter()
        {
            playerController.OnEnterFree();
        }

        public void OnExit()
        {
            Debug.Log("Free OnExit()");
        }

        public void OnFixedUpdate()
        {
            playerController.AssignNearbyHolds();
            if(!playerController.IsGrounded())
            {
                climbingStateMachine.Transition(climbingStateMachine.FallingState);
            }
        }

        public void OnUpdate()
        {
            playerController.FreeMovement();
            if (Input.GetKeyDown(KeyCode.Space) && playerController.CanGrabHold())
            {
                climbingStateMachine.Transition(climbingStateMachine.ClimbingState);
            }
        }
    }

}
