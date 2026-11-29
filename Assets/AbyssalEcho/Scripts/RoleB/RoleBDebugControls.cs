using UnityEngine;
using UnityEngine.InputSystem;

namespace AbyssalEcho.RoleB
{
    public class RoleBDebugControls : MonoBehaviour
    {
        public RoleBGameController Controller;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || Controller == null) return;
            if (keyboard.f6Key.wasPressedThisFrame) Controller.DebugSealAll();
            if (keyboard.f7Key.wasPressedThisFrame) Controller.ArriveAtStation(Controller.ReadSnapshot().Run);
            if (keyboard.f8Key.wasPressedThisFrame) Controller.DebugFail();
        }
#endif
    }
}
