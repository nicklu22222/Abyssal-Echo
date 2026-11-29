
using UnityEngine;

namespace AbyssalEcho
{
    public class NavigationTerminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private NavigationUI ui;

        public void SetUI(NavigationUI target)
        {
            ui = target;
        }

        public bool CanInteract(PlayerInteractor player)
        {
            return ui != null && !NavigationUI.IsOpen;
        }

        public void Interact(PlayerInteractor player)
        {
            if (ui == null)
                return;
            ui.SetMotor(player.Motor);
            ui.Open();
        }
    }
}
