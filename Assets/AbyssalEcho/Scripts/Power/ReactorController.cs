using UnityEngine;

namespace AbyssalEcho.Power
{
    public class ReactorController : MonoBehaviour, IInteractable
    {
        public enum RodState { Empty, Active, Spent }

        [SerializeField, Min(4)] private int rodSlotCount = 4;
        [SerializeField, Min(0f)] private float rodDuration = 600f;
        // Gear 0 produces 100W and gear 20 produces 200W per rod, so two rods
        // span 200-400W (the 400W recommended load at full gear, with the idle
        // base load of 100W still inside the 100W overload allowance) and four
        // rods span 400-800W.
        [SerializeField, Min(0f)] private float minWatts = 100f;
        [SerializeField, Min(0.01f)] private float stepWatts = 5f;
        [SerializeField, Min(1)] private int gearMax = 20;

        private RodState[] rodStates;
        private float[] rodRemaining;
        private int gear;

        public int RodSlotCount => rodSlotCount;
        public int Gear => gear;
        public int GearMax => gearMax;
        public float WattsPerRod => minWatts + gear * stepWatts;
        public float CurrentOutput
        {
            get
            {
                int active = 0;
                for (int i = 0; i < rodStates.Length; i++)
                    if (rodStates[i] == RodState.Active)
                        active++;
                return active * WattsPerRod;
            }
        }
        public PowerSystemUI UI;

        public RodState GetRodState(int index)
        {
            return rodStates[index];
        }

        public float GetRodRemaining(int index)
        {
            return rodRemaining[index];
        }

        public int ActiveRodCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < rodStates.Length; i++)
                    if (rodStates[i] == RodState.Active)
                        count++;
                return count;
            }
        }

        public bool CanInsertRod(int index)
        {
            if (rodStates == null || index < 0 || index >= rodStates.Length)
                return false;
            return rodStates[index] == RodState.Empty;
        }

        public bool InsertRod(int index)
        {
            if (!CanInsertRod(index))
                return false;
            rodStates[index] = RodState.Active;
            rodRemaining[index] = rodDuration;
            return true;
        }

        public bool CanEjectRod(int index)
        {
            if (rodStates == null || index < 0 || index >= rodStates.Length)
                return false;
            return rodStates[index] != RodState.Empty;
        }

        // Eject discards the rod outright; it is never returned to the player inventory.
        public bool EjectRod(int index)
        {
            if (!CanEjectRod(index))
                return false;
            rodStates[index] = RodState.Empty;
            rodRemaining[index] = 0f;
            return true;
        }

        public void ResetCore()
        {
            for (int i = 0; i < rodStates.Length; i++)
            {
                rodStates[i] = RodState.Empty;
                rodRemaining[i] = 0f;
            }
            gear = 0;
        }

        public void SetGear(int value)
        {
            gear = Mathf.Clamp(value, 0, gearMax);
        }

        public void SetRodState(int index, RodState state, float remaining)
        {
            if (rodStates == null || index < 0 || index >= rodStates.Length)
                return;
            rodStates[index] = state;
            rodRemaining[index] = Mathf.Max(0f, remaining);
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;
            for (int i = 0; i < rodStates.Length; i++)
            {
                if (rodStates[i] != RodState.Active)
                    continue;
                rodRemaining[i] -= deltaTime;
                if (rodRemaining[i] <= 0f)
                {
                    rodRemaining[i] = 0f;
                    rodStates[i] = RodState.Spent;
                }
            }
        }

        public string PromptText => "Reactor";

        public bool CanInteract(PlayerInteractor player)
        {
            return player != null && player.Motor != null && !player.Motor.IsControlLocked;
        }

        public void Interact(PlayerInteractor player)
        {
            if (!CanInteract(player))
                return;
            if (UI != null)
                UI.OpenReactor(this);
        }

        private void Awake()
        {
            rodStates = new RodState[rodSlotCount];
            rodRemaining = new float[rodSlotCount];
        }
    }
}
