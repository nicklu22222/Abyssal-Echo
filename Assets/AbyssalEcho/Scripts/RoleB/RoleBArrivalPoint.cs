using AbyssalEcho;
using UnityEngine;

namespace AbyssalEcho.RoleB
{
    [RequireComponent(typeof(BoxCollider))]
    public class RoleBArrivalPoint : MonoBehaviour, IInteractable
    {
        public RoleBGameController Controller;
        private void Reset() { GetComponent<BoxCollider>().isTrigger = true; }
        public bool CanInteract(PlayerInteractor interactor) => Controller != null && Controller.CanRepair &&
            Controller.IsInTransitTargetZone &&
            interactor != null && interactor.Motor != null && !interactor.Motor.IsControlLocked;
        public void Interact(PlayerInteractor interactor)
        {
            if (CanInteract(interactor)) Controller.ArriveAtStation(Controller.ReadSnapshot().Run);
        }
    }
}
