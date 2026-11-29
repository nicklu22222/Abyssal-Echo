using AbyssalEcho;
using UnityEngine;
using System.Collections.Generic;

namespace AbyssalEcho.RoleC
{
    [RequireComponent(typeof(BoxCollider))]
    public class RoleCTerminal : MonoBehaviour, IInteractable
    {
        public RoleCUI UI;
        private static readonly List<RoleCTerminal> active = new List<RoleCTerminal>();
        public static IEnumerable<RoleCTerminal> Active => active;
        private void OnEnable() { active.Add(this); }
        private void OnDisable() { active.Remove(this); }
        public bool CanInteract(PlayerInteractor player)
        {
            if (UI == null || UI.Snapshot == null || UI.BlocksPlayerInput || player.Motor == null || player.Motor.IsControlLocked) return false;
            return UI.Snapshot.Mode == VoyageMode.Docked;
        }
        public void Interact(PlayerInteractor player)
        {
            if (!CanInteract(player)) return;
            UI.ShowResupplyTerminal();
        }
    }
}
