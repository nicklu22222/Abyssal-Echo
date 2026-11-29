using AbyssalEcho;
using UnityEngine;

namespace AbyssalEcho.Power
{
    public class ApplianceController : MonoBehaviour, IInteractable
    {
        private const string TerminalRoom = "Bridge";
        private const string TerminalAppliance = "NavigationTerminal";

        [SerializeField] private PowerDistributionPanel panel;
        [SerializeField] private PowerSystemUI ui;
        [SerializeField] private PowerSystem powerSystem;
        [SerializeField] private string compartmentId;
        [SerializeField] private string applianceId;
        [SerializeField] private string displayName;
        [SerializeField] private MonoBehaviour effectSourceObject;

        public string CompartmentId => compartmentId;
        public string ApplianceId => applianceId;
        public string DisplayName => displayName;
        public string PromptText => displayName;

        public int Level => panel != null ? panel.GetApplianceLevel(compartmentId, applianceId) : 0;
        public int MaxLevel => panel != null ? panel.GetApplianceMaxLevel(compartmentId, applianceId) : 0;
        public int MinLevel => panel != null ? panel.GetApplianceMinLevel(compartmentId, applianceId) : 0;
        public float BaseRate => panel != null ? panel.GetApplianceBaseRate(compartmentId, applianceId) : 0f;
        public float Load => panel != null ? panel.GetApplianceLoad(compartmentId, applianceId) : 0f;
        public float LoadAt(int level) => panel != null ? panel.GetApplianceLoadAt(compartmentId, applianceId, level) : 0f;

        public void Configure(string newCompartment, string newAppliance, string newName,
                              PowerDistributionPanel newPanel, PowerSystemUI newUi)
        {
            compartmentId = newCompartment;
            applianceId = newAppliance;
            displayName = newName;
            panel = newPanel;
            ui = newUi;
        }

        public void SetEffectSource(IApplianceEffectSource source)
        {
            effectSourceObject = source as MonoBehaviour;
        }

        public string EffectAt(int level)
        {
            IApplianceEffectSource source = effectSourceObject as IApplianceEffectSource;
            return source != null ? source.EffectAt(level) : null;
        }

        public void SetLevel(int level)
        {
            if (panel != null)
                panel.SetApplianceLevel(compartmentId, applianceId, level);
        }

        public bool IsPowered
        {
            get
            {
                if (Level == 0)
                    return false;
                return powerSystem == null
                    || powerSystem.IsAppliancePowered(compartmentId, applianceId);
            }
        }

        public void BindPowerSystem(PowerSystem newPowerSystem)
        {
            powerSystem = newPowerSystem;
        }

        public bool CanInteract(PlayerInteractor player)
        {
            return player != null && player.Motor != null && !player.Motor.IsControlLocked;
        }

        public void Interact(PlayerInteractor player)
        {
            if (!CanInteract(player))
                return;
            if (compartmentId == TerminalRoom && applianceId == TerminalAppliance)
            {
                OpenNavigationConsole(player);
                return;
            }
            if (ui != null)
                ui.OpenAppliance(this);
        }

        private void OpenNavigationConsole(PlayerInteractor player)
        {
            NavigationUI[] consoles = FindObjectsByType<NavigationUI>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (consoles.Length == 0)
                return;
            PlayerMotor targetMotor = ui != null && ui.Player != null
                ? ui.Player : player.Motor;
            consoles[0].SetMotor(targetMotor);
            consoles[0].Open();
        }
    }
}
