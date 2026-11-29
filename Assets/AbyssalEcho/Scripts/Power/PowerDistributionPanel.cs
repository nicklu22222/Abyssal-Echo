using System.Collections.Generic;
using UnityEngine;

namespace AbyssalEcho.Power
{
    public class PowerDistributionPanel : MonoBehaviour, IInteractable
    {
        [System.Serializable]
        private class ApplianceEntry
        {
            public string applianceId;
            public string compartmentId;
            public float[] loadPerLevel;
            public int level;
            public int minLevel;
            public float baseRate;
        }

        [SerializeField] private ApplianceEntry[] appliances;
        [SerializeField] private string[] roomIds;
        [SerializeField] private JunctionBox[] junctionBoxes;

        private Dictionary<string, bool> roomPowered;
        private Dictionary<string, ApplianceEntry> lookup;
        // Factory levels, kept so a new game can put every console back as it was built.
        private int[] initialLevels;

        public PowerSystemUI UI;
        public event System.Action<string> BreakerToggled;

        public int ApplianceCount => appliances != null ? appliances.Length : 0;

        public int RoomCount => roomIds != null ? roomIds.Length : 0;

        public float TotalDemand
        {
            get
            {
                if (appliances == null)
                    return 0f;
                float total = 0f;
                foreach (ApplianceEntry entry in appliances)
                {
                    if (entry == null)
                        continue;
                    if (!IsRoomPowered(entry.compartmentId))
                        continue;
                    total += LoadAt(entry, entry.level);
                }
                return total;
            }
        }

        public void BindJunctionBoxes(JunctionBox[] boxes)
        {
            junctionBoxes = boxes;
        }

        public bool IsRoomBroken(string compartmentId)
        {
            if (junctionBoxes == null)
                return false;
            foreach (JunctionBox box in junctionBoxes)
                if (box != null && box.RoomId == compartmentId)
                    return box.IsBroken;
            return false;
        }

        public bool IsRoomPowered(string compartmentId)
        {
            if (IsRoomBroken(compartmentId))
                return false;
            if (roomPowered == null)
                return true;
            bool powered;
            if (!roomPowered.TryGetValue(compartmentId, out powered))
                return true;
            return powered;
        }

        // Raw breaker position, without folding in a broken junction box.
        public bool GetRoomSwitch(string compartmentId)
        {
            if (roomPowered == null || string.IsNullOrEmpty(compartmentId))
                return true;
            bool powered;
            return roomPowered.TryGetValue(compartmentId, out powered) ? powered : true;
        }

        public void ToggleRoom(string compartmentId)
        {
            if (roomPowered == null)
                return;
            if (!roomPowered.ContainsKey(compartmentId))
                return;
            roomPowered[compartmentId] = !roomPowered[compartmentId];
            BreakerToggled?.Invoke(compartmentId);
        }

        public float GetApplianceLevel01(string compartmentId, string applianceId)
        {
            if (lookup == null)
                return 0f;
            ApplianceEntry entry;
            if (!lookup.TryGetValue(Key(compartmentId, applianceId), out entry))
                return 0f;
            if (!IsRoomPowered(compartmentId))
                return 0f;
            int maxAbs = MaxAbsLevel(entry);
            return maxAbs > 0 ? (float)entry.level / maxAbs : 0f;
        }

        public string GetApplianceId(int index)
        {
            if (appliances == null || index < 0 || index >= appliances.Length)
                return "";
            return appliances[index].applianceId;
        }

        public string GetApplianceRoom(int index)
        {
            if (appliances == null || index < 0 || index >= appliances.Length)
                return "";
            return appliances[index].compartmentId;
        }

        public int GetApplianceLevel(int index)
        {
            if (appliances == null || index < 0 || index >= appliances.Length)
                return 0;
            return appliances[index].level;
        }

        public int GetApplianceMaxLevel(int index)
        {
            if (appliances == null || index < 0 || index >= appliances.Length)
                return 0;
            return MaxLevel(appliances[index]);
        }

        public int GetApplianceMinLevel(int index)
        {
            if (appliances == null || index < 0 || index >= appliances.Length)
                return 0;
            return appliances[index].minLevel;
        }

        public float GetApplianceBaseRate(int index)
        {
            if (appliances == null || index < 0 || index >= appliances.Length)
                return 0f;
            return appliances[index].baseRate;
        }

        public float GetApplianceLoad(int index)
        {
            if (appliances == null || index < 0 || index >= appliances.Length)
                return 0f;
            ApplianceEntry entry = appliances[index];
            if (!IsRoomPowered(entry.compartmentId))
                return 0f;
            return LoadAt(entry, entry.level);
        }

        public string GetRoomId(int index)
        {
            if (roomIds == null || index < 0 || index >= roomIds.Length)
                return "";
            return roomIds[index];
        }

        public float GetRoomLoad(string compartmentId)
        {
            if (appliances == null)
                return 0f;
            if (!IsRoomPowered(compartmentId))
                return 0f;
            float total = 0f;
            foreach (ApplianceEntry entry in appliances)
                if (entry != null && entry.compartmentId == compartmentId)
                    total += LoadAt(entry, entry.level);
            return total;
        }

        public int GetApplianceLevel(string compartmentId, string applianceId)
        {
            if (lookup == null)
                return 0;
            ApplianceEntry entry;
            return lookup.TryGetValue(Key(compartmentId, applianceId), out entry) ? entry.level : 0;
        }

        public int GetApplianceMaxLevel(string compartmentId, string applianceId)
        {
            if (lookup == null)
                return 0;
            ApplianceEntry entry;
            return lookup.TryGetValue(Key(compartmentId, applianceId), out entry) ? MaxLevel(entry) : 0;
        }

        public int GetApplianceMinLevel(string compartmentId, string applianceId)
        {
            if (lookup == null)
                return 0;
            ApplianceEntry entry;
            return lookup.TryGetValue(Key(compartmentId, applianceId), out entry) ? entry.minLevel : 0;
        }

        public float GetApplianceBaseRate(string compartmentId, string applianceId)
        {
            if (lookup == null)
                return 0f;
            ApplianceEntry entry;
            return lookup.TryGetValue(Key(compartmentId, applianceId), out entry) ? entry.baseRate : 0f;
        }

        public float GetApplianceLoadAt(string compartmentId, string applianceId, int level)
        {
            if (lookup == null)
                return 0f;
            ApplianceEntry entry;
            if (!lookup.TryGetValue(Key(compartmentId, applianceId), out entry))
                return 0f;
            return LoadAt(entry, level);
        }

        public float GetApplianceLoad(string compartmentId, string applianceId)
        {
            if (lookup == null)
                return 0f;
            ApplianceEntry entry;
            if (!lookup.TryGetValue(Key(compartmentId, applianceId), out entry))
                return 0f;
            if (!IsRoomPowered(compartmentId))
                return 0f;
            return LoadAt(entry, entry.level);
        }

        public void SetApplianceLevel(int index, int level)
        {
            if (appliances == null || index < 0 || index >= appliances.Length)
                return;
            ApplianceEntry entry = appliances[index];
            int max = MaxLevel(entry);
            appliances[index].level = Mathf.Clamp(level, entry.minLevel, max);
        }

        public void SetAllRoomsPowered(bool powered)
        {
            if (roomIds == null)
                return;
            foreach (string id in roomIds)
                SetRoomPowered(id, powered);
        }

        // New game only: every console back to its built level and every breaker open.
        public void ResetToDefaults()
        {
            if (appliances != null && initialLevels != null)
            {
                for (int i = 0; i < appliances.Length; i++)
                {
                    ApplianceEntry entry = appliances[i];
                    if (entry == null)
                        continue;
                    int level = i < initialLevels.Length ? initialLevels[i] : 0;
                    entry.level = Mathf.Clamp(level, entry.minLevel, MaxLevel(entry));
                }
            }
            SetAllRoomsPowered(false);
        }

        public void SetRoomPowered(string compartmentId, bool powered)
        {
            if (roomPowered == null || string.IsNullOrEmpty(compartmentId))
                return;
            roomPowered[compartmentId] = powered;
        }

        // Raw breaker positions only: a broken junction does not count as open.
        public bool AllBreakersClosed()
        {
            if (roomPowered == null || roomPowered.Count == 0)
                return false;
            foreach (KeyValuePair<string, bool> room in roomPowered)
                if (!room.Value)
                    return false;
            return true;
        }

        // Story opening only: the previous crew left oxygen, lights, vents and
        // room pumps on their lowest setting. Engine, ballast pumps and sonar
        // stay off, and every breaker stays open for the player to close.
        public void SetStoryStartLevels()
        {
            if (appliances == null)
                return;
            for (int i = 0; i < appliances.Length; i++)
            {
                ApplianceEntry entry = appliances[i];
                if (entry == null)
                    continue;
                if (entry.applianceId == "Engine" || entry.applianceId == "NavigationTerminal")
                    continue;
                if (entry.compartmentId == "Ballast1" || entry.compartmentId == "Ballast2")
                    continue;
                if (MaxLevel(entry) < 1 || entry.minLevel > 1)
                    continue;
                SetApplianceLevel(i, 1);
            }
        }

        public void SetApplianceLevel(string compartmentId, string applianceId, int level)
        {
            if (lookup == null)
                return;
            ApplianceEntry entry;
            if (lookup.TryGetValue(Key(compartmentId, applianceId), out entry))
                entry.level = Mathf.Clamp(level, entry.minLevel, MaxLevel(entry));
        }

        public void Configure(string[] applianceIds, string[] compartmentIds,
                              float[][] loadPerLevel, int[] defaultLevels, string[] newRoomIds,
                              int[] minLevels = null, float[] baseRates = null)
        {
            int count = applianceIds != null ? applianceIds.Length : 0;
            appliances = new ApplianceEntry[count];
            initialLevels = new int[count];
            for (int i = 0; i < count; i++)
            {
                int level = defaultLevels != null && i < defaultLevels.Length ? defaultLevels[i] : 0;
                initialLevels[i] = level;
                appliances[i] = new ApplianceEntry
                {
                    applianceId = applianceIds[i],
                    compartmentId = compartmentIds[i],
                    loadPerLevel = loadPerLevel != null && i < loadPerLevel.Length ? loadPerLevel[i] : new float[] { 0f },
                    level = level,
                    minLevel = minLevels != null && i < minLevels.Length ? minLevels[i] : 0,
                    baseRate = baseRates != null && i < baseRates.Length ? baseRates[i] : 0f
                };
            }
            roomIds = newRoomIds;
            BuildLookup();
        }

        private static string Key(string compartmentId, string applianceId)
        {
            return compartmentId + "\n" + applianceId;
        }

        private static int MaxLevel(ApplianceEntry entry)
        {
            if (entry == null || entry.loadPerLevel == null)
                return 0;
            return entry.loadPerLevel.Length - 1;
        }

        private static int MaxAbsLevel(ApplianceEntry entry)
        {
            if (entry == null || entry.loadPerLevel == null)
                return 0;
            int max = entry.loadPerLevel.Length - 1;
            int absMin = entry.minLevel < 0 ? -entry.minLevel : entry.minLevel;
            return absMin > max ? absMin : max;
        }

        private static float LoadAt(ApplianceEntry entry, int level)
        {
            if (entry == null || entry.loadPerLevel == null || entry.loadPerLevel.Length == 0)
                return 0f;
            int index = entry.minLevel < 0 ? (level < 0 ? -level : level) : level;
            if (index < 0)
                return 0f;
            if (index >= entry.loadPerLevel.Length)
                index = entry.loadPerLevel.Length - 1;
            return entry.loadPerLevel[index];
        }

        private void BuildLookup()
        {
            lookup = new Dictionary<string, ApplianceEntry>();
            roomPowered = new Dictionary<string, bool>();
            if (roomIds != null)
            {
                foreach (string id in roomIds)
                    if (!string.IsNullOrEmpty(id))
                        roomPowered[id] = false;
            }
            if (appliances != null)
                foreach (ApplianceEntry entry in appliances)
                    if (entry != null && !string.IsNullOrEmpty(entry.applianceId))
                        lookup[Key(entry.compartmentId, entry.applianceId)] = entry;
        }

        public string PromptText => "Power Distribution";

        public bool CanInteract(PlayerInteractor player)
        {
            return player != null && player.Motor != null && !player.Motor.IsControlLocked;
        }

        public void Interact(PlayerInteractor player)
        {
            if (!CanInteract(player))
                return;
            if (UI != null)
                UI.OpenDistribution(this);
        }

        private void Awake()
        {
            BuildLookup();
        }
    }
}
