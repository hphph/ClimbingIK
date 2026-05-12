using UnityEngine;

namespace ClimbingStates
{
    public class Fall : IClimbingState
    {
        public void OnEnter()
        {
            Debug.Log("Fall OnEnter()");

        }

        public void OnExit()
        {
            Debug.Log("Fall OnExit()");
        }

        public void OnFixedUpdate()
        {
            return;
        }

        public void OnUpdate()
        {
            return;
        }
    }
}
