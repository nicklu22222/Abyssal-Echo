using System;
using UnityEngine;

namespace AbyssalEcho.RoleC
{
    public enum VoyageMode { Menu, Transit, Docked, Failed, Completed }
    public enum VoyageGameMode { Story, Endless }
    public enum SupplyItem { HullPatch, FuelRod, RepairKit }

    // A/B publish real values through this snapshot. C never writes to it.
    [Serializable]
    public class VoyageSnapshot
    {
        public VoyageMode Mode = VoyageMode.Menu;
        public VoyageGameMode GameMode = VoyageGameMode.Story;
        public int Run = 1, Scrap, FailedAttempts, ActiveLeaks;
        public string FromStation = "Vent Alpha", ToStation = "Relay 5";
        public string Prompt = "", FailureReason = "";
        public string CurrentCompartment = "";
        public float Hull01 = 1f, Oxygen01 = 1f, Flood01, DepthMetres;
        public float Battery01 = 1f;
        public int FuelRods, RepairKits;
        public float Repair01, ElapsedSeconds;
        public bool IsRepairing, Paused, CargoDelivered;
        public bool ReviewMode;
        public bool SonarActive, EngineRunning;
        // Live states C reacts to: the grid is over its overload threshold, and a
        // provoked creature is latched onto the hull chewing through it.
        public bool Overloaded, CreatureAttacking;
        // Monotonic counters, so C can spot a fresh breach by comparing snapshots.
        public int IceImpacts;
        // World positions of the audible sources, for 3D playback.
        public Vector3 EnginePos, SonarPos, RepairPos;
        public string RadioMessage = "";
        public string StoryFlags = ""; // Comma-separated persistent story records.
        public string ConsoleLog = ""; // Recent ECHO / radio lines shown on the HUD during transit.
        public string Checklist = "";  // Recommended current objective and contextual instructions.
        public string CurrentRoom = ""; // Player's compartment, for the HUD readout.
        public float RoomOxygenMoles = 1f; // Current compartment air, mol per cubic metre.
        public VoyageSnapshot Copy() { return (VoyageSnapshot)MemberwiseClone(); }
    }

    public interface IRoleCBackend
    {
        VoyageSnapshot ReadSnapshot();
        ShopBalance ReadShopBalance();
        bool HasSave();
        void NewGame(VoyageGameMode mode);
        void LoadSave();
        void SetPaused(bool paused);
        void SetUiInputBlocked(bool blocked);
        bool TryBuy(SupplyItem item, out string message);
        void DepartStation();
        void ReturnToMenu();
    }

    [Serializable]
    public class ShopBalance
    {
        public int HullPatchCost = 10, FuelRodCost = 5, FuelRodMax = 10;
        public int RepairKitCost = 20, RepairKitMax = 5;
        public float HullPatchAmount = 0.25f;
    }

    // B owns this account (or maps its own account to it in one transaction).
    [Serializable]
    public class SupplyAccount
    {
        public bool Docked;
        public int Scrap;
        public float Hull01;
    }

    public static class RoleCShop
    {
        public static bool TryPurchase(SupplyAccount account, SupplyItem item,
            ShopBalance balance, out string message)
        {
            if (account == null || balance == null) { message = "Store unavailable."; return false; }
            if (!account.Docked) { message = "Supplies are available only while docked."; return false; }
            if (item != SupplyItem.HullPatch && item != SupplyItem.FuelRod
                && item != SupplyItem.RepairKit)
            { message = "Unknown supply."; return false; }
            if (item == SupplyItem.RepairKit)
            {
                if (balance.RepairKitCost <= 0) { message = "Invalid store configuration."; return false; }
                if (account.Scrap < balance.RepairKitCost) { message = "Not enough scrap."; return false; }
                account.Scrap -= balance.RepairKitCost;
                message = "Repair kit stocked.";
                return true;
            }
            if (item == SupplyItem.FuelRod)
            {
                if (balance.FuelRodCost <= 0) { message = "Invalid store configuration."; return false; }
                if (account.Scrap < balance.FuelRodCost) { message = "Not enough scrap."; return false; }
                account.Scrap -= balance.FuelRodCost;
                message = "Fuel rod stocked.";
                return true;
            }
            int cost = balance.HullPatchCost;
            float amount = balance.HullPatchAmount;
            float current = account.Hull01;
            if (cost <= 0 || float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0f || amount > 1f)
            { message = "Invalid store configuration."; return false; }
            if (float.IsNaN(current) || float.IsInfinity(current) || current < 0f || current > 1f)
            { message = "Invalid resource value."; return false; }
            if (current >= 1f) { message = "Hull is already full."; return false; }
            if (account.Scrap < cost) { message = "Not enough scrap."; return false; }
            // Validate everything first. Charge once, then apply exactly one effect.
            account.Scrap -= cost;
            account.Hull01 = Math.Min(1f, current + amount);
            message = "Hull patch applied.";
            return true;
        }
    }

    public static class RoleCRules
    {
        public static string Grade(VoyageSnapshot state)
        {
            if (!state.CargoDelivered) return "—";
            if (state.FailedAttempts == 0 && state.Hull01 >= .8f) return "S";
            if (state.FailedAttempts == 0 && state.Hull01 >= .5f) return "A";
            if (state.FailedAttempts == 1 || state.Hull01 >= .25f) return "B";
            return "C";
        }
    }
}
