
using UnityEngine;

namespace AbyssalEcho
{
    public class LadderSection : MonoBehaviour, IInteractable
    {
        [SerializeField] private bool climbUp;
        private Ladder _ladder;
        public string PromptText => climbUp ? "Ladder — climb to upper deck" : "Ladder — climb to lower deck";
        public string GetUnavailableReason(PlayerInteractor player) => "Ladder unavailable — use another route.";

        private void Awake()
        {
            _ladder = GetComponentInParent<Ladder>();
        }

        public bool CanInteract(PlayerInteractor player)
        {
            return _ladder != null && !_ladder.IsBusy && _ladder.CanUse;
        }

        public void Interact(PlayerInteractor player)
        {
            _ladder.StartClimb(climbUp, player.Motor);
        }
    }
}
