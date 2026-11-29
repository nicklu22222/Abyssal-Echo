
using UnityEngine;

namespace AbyssalEcho
{
    public interface IInteractable
    {
        bool CanInteract(PlayerInteractor player);
        void Interact(PlayerInteractor player);
        string PromptText => "Interact";
        string GetUnavailableReason(PlayerInteractor player) => "Unavailable right now.";
    }

    public interface IApplianceEffectSource
    {
        string EffectAt(int level);
    }
}
