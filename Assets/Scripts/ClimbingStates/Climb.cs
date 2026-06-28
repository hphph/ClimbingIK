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
            playerController.OnEnterClimb();
            playerController.InitializeIKTargets();
        }

        public void OnExit()
        {
            playerController.StopAllLimbMovement();
            playerController.ClearHolds();
        }

        public void OnFixedUpdate()
        {
            playerController.AssignNearbyHolds();
        }

        public void OnUpdate()
        {
            playerController.ClimbingMovement();
            playerController.UpdateInUseHolds();
            if(playerController.CheckFaceAngle()) climbingStateMachine.Transition(climbingStateMachine.FinishingState);
            if(Input.GetKeyDown(KeyCode.Space)) climbingStateMachine.Transition(climbingStateMachine.FallingState);
            if(Input.GetKeyDown(KeyCode.LeftShift)) climbingStateMachine.Transition(climbingStateMachine.SwingState);
        }
    }
}