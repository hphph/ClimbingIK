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
            Debug.Log("Free OnEnter()");
        }

        public void OnExit()
        {
            Debug.Log("Free OnExit()");
        }

        public void OnFixedUpdate()
        {
            playerController.FreeMovement();
        }

        public void OnUpdate()
        {
            playerController.AssignNearbyHolds();
            if (Input.GetKeyDown(KeyCode.Space) && playerController.CanGrabHold())
            {
                climbingStateMachine.Transition(climbingStateMachine.ClimbingState);
            }
        }
    }

}
