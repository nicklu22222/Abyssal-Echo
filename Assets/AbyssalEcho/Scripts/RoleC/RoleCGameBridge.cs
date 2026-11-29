using System;
using UnityEngine;

namespace AbyssalEcho.RoleC
{
    public class PurchaseRequest
    {
        public SupplyItem Item;
        public bool Accepted;
        public string Message = "Supplies unavailable.";
    }

    // C's real integration endpoint. It does not invent ship resource values or progression.
    // A/B publish snapshots and subscribe to requests; handlers respond synchronously.
    public class RoleCGameBridge : MonoBehaviour, IRoleCBackend
    {
        [SerializeField] private ShopBalance balance = new ShopBalance();
        private VoyageSnapshot published = new VoyageSnapshot();
        private bool inputBlocked;
        public event Action<VoyageGameMode> NewGameRequested;
        public event Action LoadRequested, DepartureRequested, MenuRequested;
        public event Action<bool> PauseRequested, InputBlockChanged;
        public event Action<PurchaseRequest> PurchaseRequested;
        // A supplies the answer; C only asks whether the single slot is occupied.
        public Func<bool> SaveQuery;

        public void PublishSnapshot(VoyageSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            published = snapshot.Copy();
        }
        public VoyageSnapshot ReadSnapshot() { return published.Copy(); }
        public ShopBalance ReadShopBalance() { return balance; }
        public bool HasSave() { return SaveQuery != null && SaveQuery(); }
        public void NewGame(VoyageGameMode mode) { NewGameRequested?.Invoke(mode); }
        // Loading only makes sense from the menu or the failure screen.
        public void LoadSave()
        {
            if (!HasSave()) return;
            if (published.Mode == VoyageMode.Transit) return;
            LoadRequested?.Invoke();
        }
        public void DepartStation() { if (published.Mode == VoyageMode.Docked) DepartureRequested?.Invoke(); }
        public void ReturnToMenu() { MenuRequested?.Invoke(); }
        public void SetPaused(bool paused)
        {
            if (published.Paused == paused) return;
            published.Paused = paused; PauseRequested?.Invoke(paused);
        }
        public void SetUiInputBlocked(bool blocked)
        {
            if (inputBlocked == blocked) return;
            inputBlocked = blocked; InputBlockChanged?.Invoke(blocked);
        }
        public bool TryBuy(SupplyItem item, out string message)
        {
            if (published.Mode != VoyageMode.Docked) { message = "Dock before buying supplies."; return false; }
            if (item != SupplyItem.HullPatch && item != SupplyItem.FuelRod
                && item != SupplyItem.RepairKit)
            { message = "Unknown supply."; return false; }
            var request = new PurchaseRequest { Item = item };
            PurchaseRequested?.Invoke(request); message = request.Message; return request.Accepted;
        }
    }
}
