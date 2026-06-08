using UnityEngine;

namespace ClimbingStates
{
    public class Fall : IClimbingState
    {
        ClimbingStateMachine climbingStateMachine;
        PlayerController playerController;

        public Fall(ClimbingStateMachine stateMachine)
        {
            climbingStateMachine = stateMachine;
            playerController = stateMachine.PlayerController;
        }

        public void OnEnter()
        {
            Debug.Log("Fall OnEnter()");
            playerController.OnEnterFall();
        }

        public void OnExit()
        {
            playerController.FallingExit();
        }

        public void OnFixedUpdate()
        {
            playerController.AssignNearbyHolds();
            if (playerController.IsGrounded()) 
            {
                climbingStateMachine.Transition(climbingStateMachine.FreeState);
                return;
            }
            playerController.Falling();                
        }

        public void OnUpdate()
        {
            if (Input.GetKeyDown(KeyCode.Space) && playerController.CanGrabHold())
            {
                climbingStateMachine.Transition(climbingStateMachine.ClimbingState);
            }
        }
    }
}
