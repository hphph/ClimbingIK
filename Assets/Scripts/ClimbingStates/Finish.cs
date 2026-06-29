using UnityEngine;

namespace ClimbingStates
{
    public class Finish : IClimbingState
    {

        ClimbingStateMachine climbingStateMachine;
        PlayerController playerController;

        public Finish(ClimbingStateMachine stateMachine)
        {
            climbingStateMachine = stateMachine;
            playerController = stateMachine.PlayerController;
        }

        public void OnEnter()
        {
            Debug.Log("Finish State OnEnter");
            playerController.OnEnterFinish();
        }

        public void OnExit()
        {
            Debug.Log("Finish State OnExit");
            playerController.OnExitFinish();
        }

        public void OnFixedUpdate()
        {

        }

        public void OnUpdate()
        {
            if (playerController.HasFinishTransitionEnded()) climbingStateMachine.Transition(climbingStateMachine.FreeState);
        }
    }
}
