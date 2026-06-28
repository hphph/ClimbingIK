using UnityEngine;

namespace ClimbingStates
{
    public class Finish : IClimbingState
    {
        public void OnEnter()
        {
            Debug.Log("Finish State OnEnter");
        }

        public void OnExit()
        {
            throw new System.NotImplementedException();
        }

        public void OnFixedUpdate()
        {
            throw new System.NotImplementedException();
        }

        public void OnUpdate()
        {
            throw new System.NotImplementedException();
        }
    }
}
