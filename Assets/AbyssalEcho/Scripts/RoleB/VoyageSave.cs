using System;
using AbyssalEcho.Environment;
using AbyssalEcho.Power;
using AbyssalEcho.RoleC;
using UnityEngine;

namespace AbyssalEcho.RoleB
{
    // Single-slot station save. It is written whenever the boat is tied up (after
    // docking and again just before the next leg departs), so it always describes
    // the boat at a station rather than mid-transit.
    [Serializable]
    public class VoyageSaveData
    {
        public int Version = 3;
        public VoyageGameMode GameMode = VoyageGameMode.Story;
        public int Run = 1, Scrap, FailedAttempts, FuelRods, RepairKits, ReactorGear;
        public float Hull01 = 1f, TankOxygen, BatteryCharge, ElapsedSeconds;
        public bool CargoDelivered;
        public string StoryFlags = "";
        public int[] RodStates = Array.Empty<int>();
        public float[] RodRemaining = Array.Empty<float>();
        public float[] BoxDurability = Array.Empty<float>();
        public int[] ApplianceLevels = Array.Empty<int>();
        public bool[] RoomPowered = Array.Empty<bool>();
        public string[] CompartmentIds = Array.Empty<string>();
        public float[] WaterLevels = Array.Empty<float>();
        public float[] OxygenMoles = Array.Empty<float>();
        public string[] LeakIds = Array.Empty<string>();
        public float[] LeakDurability = Array.Empty<float>();
        public string[] OpeningIds = Array.Empty<string>();
        public bool[] OpeningOpen = Array.Empty<bool>();
        public string[] CapacitorIds = Array.Empty<string>();
        public float[] CapacitorCharges = Array.Empty<float>();
        public bool FlashlightOn;
        public bool HasPose;
        public float[] PlayerPosition = new float[3];
        public float[] PlayerRotation = new float[4];
    }

    public static class VoyageSave
    {
        private const string Key = "AbyssalEcho.Save.v1";

        public static bool Exists()
        {
            return PlayerPrefs.HasKey(Key);
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        public static void Write(VoyageSaveData data)
        {
            if (data == null)
                return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static VoyageSaveData Read()
        {
            if (!PlayerPrefs.HasKey(Key))
                return null;
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json))
                return null;
            try
            {
                return JsonUtility.FromJson<VoyageSaveData>(json);
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static VoyageSaveData Capture(VoyageSnapshot voyage,
            FloodingEnvironmentController environment,
            CompartmentFloodController[] compartments,
            LeakPoint[] leaks,
            PowerDistributionPanel panel,
            ReactorController reactor,
            JunctionBox[] boxes,
            PlayerBattery battery,
            PlayerFuelRods rods,
            PlayerRepairKits kits,
            SlidingPanel[] openings,
            CapacitorController[] capacitors,
            FlashlightToggle flashlight,
            Transform player)
        {
            VoyageSaveData data = new VoyageSaveData();
            if (voyage != null)
            {
                data.Run = voyage.Run;
                data.GameMode = voyage.GameMode;
                data.Scrap = voyage.Scrap;
                data.FailedAttempts = voyage.FailedAttempts;
                data.Hull01 = voyage.Hull01;
                data.ElapsedSeconds = voyage.ElapsedSeconds;
                data.CargoDelivered = voyage.CargoDelivered;
                data.StoryFlags = voyage.StoryFlags;
            }
            if (environment != null)
                data.TankOxygen = environment.TankMoles;
            if (battery != null)
                data.BatteryCharge = battery.Charge;
            if (rods != null)
                data.FuelRods = rods.Count;
            if (kits != null)
                data.RepairKits = kits.Count;
            if (panel != null)
            {
                data.ApplianceLevels = new int[panel.ApplianceCount];
                for (int i = 0; i < data.ApplianceLevels.Length; i++)
                    data.ApplianceLevels[i] = panel.GetApplianceLevel(i);
                data.RoomPowered = new bool[panel.RoomCount];
                for (int i = 0; i < data.RoomPowered.Length; i++)
                    data.RoomPowered[i] = panel.GetRoomSwitch(panel.GetRoomId(i));
            }
            if (reactor != null)
            {
                data.ReactorGear = reactor.Gear;
                int slots = reactor.RodSlotCount;
                data.RodStates = new int[slots];
                data.RodRemaining = new float[slots];
                for (int i = 0; i < slots; i++)
                {
                    data.RodStates[i] = (int)reactor.GetRodState(i);
                    data.RodRemaining[i] = reactor.GetRodRemaining(i);
                }
            }
            if (boxes != null)
            {
                data.BoxDurability = new float[boxes.Length];
                for (int i = 0; i < boxes.Length; i++)
                    data.BoxDurability[i] = boxes[i] != null ? boxes[i].Durability01 : 1f;
            }
            if (compartments != null)
            {
                data.CompartmentIds = new string[compartments.Length];
                data.WaterLevels = new float[compartments.Length];
                data.OxygenMoles = new float[compartments.Length];
                for (int i = 0; i < compartments.Length; i++)
                {
                    if (compartments[i] == null)
                        continue;
                    data.CompartmentIds[i] = compartments[i].CompartmentId;
                    data.WaterLevels[i] = compartments[i].WaterLevel;
                    data.OxygenMoles[i] = compartments[i].OxygenMoles;
                }
            }
            if (leaks != null)
            {
                data.LeakIds = new string[leaks.Length];
                data.LeakDurability = new float[leaks.Length];
                for (int i = 0; i < leaks.Length; i++)
                {
                    if (leaks[i] == null)
                        continue;
                    data.LeakIds[i] = leaks[i].LeakId;
                    data.LeakDurability[i] = leaks[i].Durability;
                }
            }
            if (openings != null)
            {
                data.OpeningIds = new string[openings.Length];
                data.OpeningOpen = new bool[openings.Length];
                for (int i = 0; i < openings.Length; i++)
                {
                    if (openings[i] == null)
                        continue;
                    data.OpeningIds[i] = openings[i].gameObject.name;
                    data.OpeningOpen[i] = openings[i].IsOpen;
                }
            }
            if (capacitors != null)
            {
                data.CapacitorIds = new string[capacitors.Length];
                data.CapacitorCharges = new float[capacitors.Length];
                for (int i = 0; i < capacitors.Length; i++)
                {
                    if (capacitors[i] == null)
                        continue;
                    data.CapacitorIds[i] = capacitors[i].gameObject.name;
                    data.CapacitorCharges[i] = capacitors[i].Charge;
                }
            }
            if (flashlight != null)
                data.FlashlightOn = flashlight.IsOn;
            if (player != null)
            {
                data.HasPose = true;
                Vector3 position = player.position;
                Quaternion rotation = player.rotation;
                data.PlayerPosition = new[] { position.x, position.y, position.z };
                data.PlayerRotation = new[] { rotation.x, rotation.y, rotation.z, rotation.w };
            }
            return data;
        }

        // A saved boat is always tied up: docking or the cargo already delivered.
        public static VoyageSnapshot ToSnapshot(VoyageSaveData data)
        {
            if (data == null)
                return null;
            VoyageSnapshot voyage = new VoyageSnapshot();
            voyage.GameMode = data.GameMode;
            voyage.Mode = data.CargoDelivered && data.GameMode == VoyageGameMode.Story
                ? VoyageMode.Completed : VoyageMode.Docked;
            voyage.Run = data.GameMode == VoyageGameMode.Story
                ? Mathf.Clamp(data.Run, 1, RoleBSimulation.StoryRunCount)
                : Mathf.Max(1, data.Run);
            voyage.Scrap = data.Scrap;
            voyage.FailedAttempts = data.FailedAttempts;
            voyage.Hull01 = Mathf.Clamp01(data.Hull01);
            voyage.ElapsedSeconds = data.ElapsedSeconds;
            voyage.CargoDelivered = data.CargoDelivered;
            voyage.StoryFlags = data.StoryFlags == null ? "" : data.StoryFlags;
            voyage.FuelRods = data.FuelRods;
            voyage.RepairKits = data.RepairKits;
            return voyage;
        }

        public static void Restore(VoyageSaveData data,
            FloodingEnvironmentController environment,
            CompartmentFloodController[] compartments,
            LeakPoint[] leaks,
            PowerDistributionPanel panel,
            ReactorController reactor,
            JunctionBox[] boxes,
            PlayerBattery battery,
            PlayerFuelRods rods,
            PlayerRepairKits kits,
            SlidingPanel[] openings,
            CapacitorController[] capacitors,
            FlashlightToggle flashlight,
            Transform player)
        {
            if (data == null)
                return;
            if (environment != null)
                environment.SetTankMoles(data.TankOxygen);
            if (battery != null)
                battery.SetCharge(data.BatteryCharge);
            if (rods != null)
                rods.SetCount(data.FuelRods);
            if (kits != null)
                kits.SetCount(data.RepairKits);
            if (panel != null)
            {
                int levels = data.ApplianceLevels != null ? data.ApplianceLevels.Length : 0;
                int levelCount = Mathf.Min(levels, panel.ApplianceCount);
                for (int i = 0; i < levelCount; i++)
                    panel.SetApplianceLevel(i, data.ApplianceLevels[i]);
                int rooms = data.RoomPowered != null ? data.RoomPowered.Length : 0;
                int roomCount = Mathf.Min(rooms, panel.RoomCount);
                for (int i = 0; i < roomCount; i++)
                    panel.SetRoomPowered(panel.GetRoomId(i), data.RoomPowered[i]);
            }
            if (reactor != null && data.RodStates != null && data.RodRemaining != null)
            {
                int slots = Mathf.Min(Mathf.Min(data.RodStates.Length, data.RodRemaining.Length),
                    reactor.RodSlotCount);
                for (int i = 0; i < slots; i++)
                    reactor.SetRodState(i, (ReactorController.RodState)data.RodStates[i],
                        data.RodRemaining[i]);
                reactor.SetGear(data.ReactorGear);
            }
            if (boxes != null && data.BoxDurability != null)
            {
                int count = Mathf.Min(data.BoxDurability.Length, boxes.Length);
                for (int i = 0; i < count; i++)
                    if (boxes[i] != null)
                        boxes[i].SetDurability01(data.BoxDurability[i]);
            }
            if (compartments != null && data.CompartmentIds != null)
            {
                for (int i = 0; i < data.CompartmentIds.Length; i++)
                {
                    string id = data.CompartmentIds[i];
                    if (string.IsNullOrEmpty(id))
                        continue;
                    CompartmentFloodController room = FindCompartment(compartments, id);
                    if (room == null)
                        continue;
                    if (data.WaterLevels != null && i < data.WaterLevels.Length)
                        room.SetWaterLevel(data.WaterLevels[i]);
                    if (data.OxygenMoles != null && i < data.OxygenMoles.Length)
                        room.SetOxygenMoles(data.OxygenMoles[i]);
                }
            }
            if (leaks != null && data.LeakIds != null)
            {
                for (int i = 0; i < data.LeakIds.Length; i++)
                {
                    if (string.IsNullOrEmpty(data.LeakIds[i]))
                        continue;
                    LeakPoint leak = FindLeak(leaks, data.LeakIds[i]);
                    if (leak == null)
                        continue;
                    if (data.LeakDurability != null && i < data.LeakDurability.Length)
                        leak.SetDurability(data.LeakDurability[i]);
                }
            }
            if (openings != null)
            {
                foreach (SlidingPanel opening in openings)
                {
                    if (opening == null)
                        continue;
                    string id = opening.gameObject.name;
                    int index = IndexOf(data.OpeningIds, id);
                    bool open = index >= 0 && data.OpeningOpen != null
                        && index < data.OpeningOpen.Length && data.OpeningOpen[index];
                    opening.SetOpenImmediate(open);
                }
            }
            if (capacitors != null)
            {
                foreach (CapacitorController capacitor in capacitors)
                {
                    if (capacitor == null)
                        continue;
                    int index = IndexOf(data.CapacitorIds, capacitor.gameObject.name);
                    float charge = index >= 0 && data.CapacitorCharges != null
                        && index < data.CapacitorCharges.Length ? data.CapacitorCharges[index] : 0f;
                    capacitor.SetCharge(charge);
                }
            }
            if (flashlight != null)
                flashlight.SetOn(data.FlashlightOn);
            if (player != null && data.HasPose
                && data.PlayerPosition != null && data.PlayerPosition.Length == 3
                && data.PlayerRotation != null && data.PlayerRotation.Length == 4)
            {
                Vector3 position = new Vector3(data.PlayerPosition[0], data.PlayerPosition[1],
                    data.PlayerPosition[2]);
                Quaternion rotation = new Quaternion(data.PlayerRotation[0], data.PlayerRotation[1],
                    data.PlayerRotation[2], data.PlayerRotation[3]);
                CharacterController controller = player.GetComponent<CharacterController>();
                bool wasEnabled = controller != null && controller.enabled;
                if (controller != null)
                    controller.enabled = false;
                player.SetPositionAndRotation(position, rotation);
                if (controller != null)
                    controller.enabled = wasEnabled;
                Physics.SyncTransforms();
            }
        }

        private static int IndexOf(string[] ids, string id)
        {
            if (ids == null || string.IsNullOrEmpty(id))
                return -1;
            for (int i = 0; i < ids.Length; i++)
                if (string.Equals(ids[i], id, StringComparison.Ordinal))
                    return i;
            return -1;
        }

        private static CompartmentFloodController FindCompartment(
            CompartmentFloodController[] compartments, string id)
        {
            foreach (CompartmentFloodController room in compartments)
                if (room != null && string.Equals(room.CompartmentId, id,
                        StringComparison.OrdinalIgnoreCase))
                    return room;
            return null;
        }

        private static LeakPoint FindLeak(LeakPoint[] leaks, string id)
        {
            foreach (LeakPoint leak in leaks)
                if (leak != null && string.Equals(leak.LeakId, id,
                        StringComparison.OrdinalIgnoreCase))
                    return leak;
            return null;
        }
    }
}
