
using UnityEngine.InputSystem;

namespace AbyssalEcho
{
    public static class InteractionCancel
    {
        public static bool Triggered
        {
            get
            {
                Mouse mouse = Mouse.current;
                Keyboard keyboard = Keyboard.current;
                bool rightClick = mouse != null
                    && mouse.rightButton.wasPressedThisFrame;
                bool escape = keyboard != null
                    && keyboard.escapeKey.wasPressedThisFrame;
                return rightClick || escape;
            }
        }
    }
}
