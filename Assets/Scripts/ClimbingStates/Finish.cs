using UnityEngine;

namespace ClimbingStates
{
    public class Finish : IClimbingState
    {

        ClimbingStateMachine climbingStateMachine;
        PlayerController playerController;

        float transitionDeltaTime;

        public Finish(ClimbingStateMachine stateMachine)
        {
            climbingStateMachine = stateMachine;
            playerController = stateMachine.PlayerController;
        }

        public void OnEnter()
        {
            Debug.Log("Finish State OnEnter");
            transitionDeltaTime = 0f;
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
            transitionDeltaTime += Time.deltaTime;
            if (transitionDeltaTime >= playerController.finishTransitionTime) // Example duration, adjust as needed
            {
                climbingStateMachine.Transition(climbingStateMachine.FreeState);
            }
        }
    }
}
