using System.Collections.Generic;
using AbyssalEcho.Environment;
using AbyssalEcho.Power;
using AbyssalEcho.Propulsion;
using AbyssalEcho.RoleB;
using AbyssalEcho.RoleC;
using UnityEngine;

namespace AbyssalEcho.Transit
{
    public class TransitRuntime : MonoBehaviour
    {
        // Sonar metres per level; mirrors NavigationUI.MetersPerLevel.
        private const float SonarMetersPerLevel = 20f;

        [SerializeField] private TransitDirector director;
        [SerializeField] private RoleBGameController controller;
        [SerializeField] private SubmarinePropulsion propulsion;
        [SerializeField] private FloodingEnvironmentController environment;
        [SerializeField] private ApplianceController sonarTerminal;

        private LeakPoint[] leakPoints;
        readonly List<string> candidateLeakIds = new List<string>();
        private bool subscribed;

        public void Configure(TransitDirector newDirector, RoleBGameController newController,
                              SubmarinePropulsion newPropulsion, FloodingEnvironmentController newEnvironment,
                              ApplianceController newSonarTerminal)
        {
            Unsubscribe();
            director = newDirector;
            controller = newController;
            propulsion = newPropulsion;
            environment = newEnvironment;
            sonarTerminal = newSonarTerminal;
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void Awake()
        {
            leakPoints = FindObjectsByType<LeakPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        // Subscribe at runtime: subscriptions made while HullBuilder generates the
        // scene are not serialized, so Configure alone never reached Play mode.
        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (subscribed)
                return;
            if (director != null)
            {
                director.HazardStruck += OnHazardStruck;
                director.CreatureContactTick += OnCreatureContact;
                director.CreatureBreach += OnCreatureBreach;
                director.LootCollected += OnLootCollected;
            }
            if (controller != null)
            {
                controller.TransitStarted += OnTransitStarted;
                controller.SaveLoaded += OnSaveLoaded;
            }
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
                return;
            if (director != null)
            {
                director.HazardStruck -= OnHazardStruck;
                director.CreatureContactTick -= OnCreatureContact;
                director.CreatureBreach -= OnCreatureBreach;
                director.LootCollected -= OnLootCollected;
            }
            if (controller != null)
            {
                controller.TransitStarted -= OnTransitStarted;
                controller.SaveLoaded -= OnSaveLoaded;
            }
            subscribed = false;
        }

        private void OnTransitStarted(int run)
        {
            ResetTransit(run);
        }

        private void OnSaveLoaded(int run)
        {
            ResetTransit(run);
        }

        private void ResetTransit(int run)
        {
            if (director != null)
            {
                bool story = controller == null || controller.ReadSnapshot().GameMode == VoyageGameMode.Story;
                director.BeginTransit(run, story);
            }
            if (propulsion != null)
                propulsion.ResetMotion();
        }

        private void Update()
        {
            if (director == null || controller == null || propulsion == null || environment == null)
                return;
            if (!controller.Simulation.IsRunning)
                return;
            float sonarRange = 0f;
            int sonarLevel = 0;
            if (sonarTerminal != null && sonarTerminal.IsPowered)
            {
                sonarLevel = sonarTerminal.Level;
                sonarRange = sonarLevel * SonarMetersPerLevel;
            }
            director.Tick(Time.deltaTime, propulsion.CurrentSpeed,
                environment.SubmarineDepth, sonarRange, sonarLevel);
            if (director.HorizontalBlocked)
                propulsion.ResetMotion();
            if (director.VerticalBlocked)
                environment.SetSubmarineDepth(director.CurrentDepth);
        }

        private void OnHazardStruck(TransitEventSpec hazard)
        {
            if (controller != null && director != null)
                controller.Simulation.DamageHull(director.ImpactHullDamage);
            OpenRandomLeaks(director != null ? director.ImpactLeakCount : 1);
        }

        private void OnCreatureContact(TransitEventSpec hazard)
        {
            if (controller != null && director != null)
                controller.Simulation.DamageHull(director.AttackDamagePerSecond * Time.deltaTime);
        }

        private void OnCreatureBreach(TransitEventSpec hazard)
        {
            OpenRandomLeaks(1);
        }

        private void OnLootCollected(int scrap, int rods, int kits)
        {
            if (controller != null)
                controller.CollectLoot(scrap, rods, kits);
        }

        private void OpenRandomLeaks(int count)
        {
            if (environment == null || leakPoints == null || leakPoints.Length == 0 || count <= 0)
                return;
            candidateLeakIds.Clear();
            // A fresh breach only opens on a pipe that is still whole...
            CollectBreachCandidates(requireWhole: true);
            if (candidateLeakIds.Count == 0)
                // ...unless every pipe is already torn open, in which case it deepens one.
                CollectBreachCandidates(requireWhole: false);
            for (int i = 0; i < count && candidateLeakIds.Count > 0; i++)
            {
                int index = Random.Range(0, candidateLeakIds.Count);
                environment.OpenLeak(candidateLeakIds[index]);
                candidateLeakIds.RemoveAt(index);
            }
        }

        private void CollectBreachCandidates(bool requireWhole)
        {
            foreach (LeakPoint point in leakPoints)
            {
                if (point == null || string.IsNullOrEmpty(point.LeakId))
                    continue;
                if (requireWhole && point.IsOpen)
                    continue;
                candidateLeakIds.Add(point.LeakId);
            }
        }
    }
}
