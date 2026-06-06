using UnityEngine;

namespace ClimbingStates
{
    public class Swing : IClimbingState
    {
        ClimbingStateMachine climbingStateMachine;
        PlayerController playerController;

        public Swing(ClimbingStateMachine stateMachine)
        {
            climbingStateMachine = stateMachine;
            playerController = stateMachine.PlayerController;
        }

        public void OnEnter()
        {
            playerController.InitializeSwingHold();
        }

        public void OnExit()
        {
            playerController.ClearSwingHold();
            playerController.BoostSwingExit();
        }

        public void OnFixedUpdate()
        {
            playerController.AssignNearbyHolds();
        }

        public void OnUpdate()
        {
            playerController.SwingMovement();
            if (Input.GetKeyDown(KeyCode.LeftShift))
            {
                climbingStateMachine.Transition(climbingStateMachine.FallingState);
            }
        }
    }
}
