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
            playerController.FallStart();
        }

        public void OnExit()
        {
            Debug.Log("Fall OnExit()");
        }

        public void OnFixedUpdate()
        {
            if (playerController.IsGrounded()) 
            {
                climbingStateMachine.Transition(climbingStateMachine.FreeState);
                return;
            }
            playerController.Falling();                
        }

        public void OnUpdate()
        {
            return;
        }
    }
}
