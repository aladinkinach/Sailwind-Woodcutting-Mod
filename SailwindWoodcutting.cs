// Original BepInEx extension for the user's installed copy of Sailwind.
// No game assets or game assemblies are distributed with this plugin.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AladinMods
{
    [BepInPlugin("local.aladin.sailwind.woodcutting", "Sailwind Woodcutting", "0.2.3")]
    public sealed class Woodcutting : BaseUnityPlugin
    {
        private static Woodcutting instance;
        private Harmony harmony;
        private ConfigEntry<float> chopSeconds;
        private ConfigEntry<int> woodCount;
        private ConfigEntry<float> regrowHours;
        private ConfigEntry<string> treeTypes;
        private ConfigEntry<bool> virtualTrees;
        private ConfigEntry<bool> contextualHint, persistentTrees;
        private ConfigEntry<float> minNpcDistance, crateRadius, regrowMinPlayerDistance;
        private ConfigEntry<int> lumberWood, logsWood, saltBarrelWood;
        private bool cargoReady, cargoDirectoryReported;
        private readonly HashSet<int> verifiedLogPrefabs = new HashSet<int>();
        private float sceneGraceUntil;
        private enum CargoKind { None, Lumber, Logs, SaltBarrel }
        private static readonly Regex CargoPrefix = new Regex(@"^(?:\d+\s+|\(\d+\)\s*)+", RegexOptions.CultureInvariant);
        private static readonly Regex CargoSuffix = new Regex(@"(?:\s*\(Clone\)|\s+\(\d+\))+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private ConfigEntry<int> configRevision;
        private static readonly FieldInfo PointedButton = AccessTools.Field(typeof(GoPointer), "pointedAtButton");
        private static readonly FieldInfo StickyButton = AccessTools.Field(typeof(GoPointer), "stickyClickedButton");
        private static readonly FieldInfo ControlsText = AccessTools.Field(typeof(LookUI), "controlsText");
        private static readonly MethodInfo RightIcon = AccessTools.Method(typeof(LookUI), "ShowRicon");
        private const string SaveKey = "local.aladin.sailwind.woodcutting.trees.v1";
        // Keep the existing day-only key as an index for older releases.
        // Store exact game-clock hours separately under our own versioned key.
        private const string HourSaveKey = "local.aladin.sailwind.woodcutting.trees.v2";
        private readonly Dictionary<string, double> savedCuts = new Dictionary<string, double>(StringComparer.Ordinal);
        private sealed class CrateCandidate
        {
            public CrateInventory Inventory;
            public float DistanceSquared;
        }
        private readonly List<TrunkCandidate> trunkCache = new List<TrunkCandidate>();
        private readonly List<Transform> npcCache = new List<Transform>();
        private float nextTrunkScan, nextNpcScan, nextReconcile;
        private bool hintFailed, persistenceReady;
        private int lastSlot = -1;
        private int loadEpoch;
        private sealed class TrunkCandidate
        {
            public GameObject Root;
            public MeshFilter Trunk;
        }
        private static readonly Regex InstanceSuffix = new Regex(
            @" \(\d+\)$", RegexOptions.CultureInvariant);
        // Field inspected in the supplied game assembly; independently raycast
        // to avoid acting on a stale GoPointer.hit when looking away.
        private static readonly FieldInfo PointerRay = AccessTools.Field(typeof(GoPointer), "raycastRay");
        // The game's MeshCombiner serializes the individual source objects.
        // Switch only a batch that explicitly lists the selected tree.
        private static readonly FieldInfo CombinedSources = AccessTools.Field(typeof(MeshCombiner), "combinedObjects");
        private const int InteractionMask = -67713029;
        private const float Reach = 1.8f;
        private ShipItemAxe activeAxe;
        private GameObject activeTree;
        private MeshFilter activeVirtualTrunk;
        private Vector3 treeHit;
        private float startedAt;
        private float lastHeldAt;
        private float rotationBefore;
        private float nextSound;
        private bool rotationCaptured;
        private MethodInfo playSound;
        private Type soundEnum;
        private bool failed;
        private readonly List<CutTree> cutTrees = new List<CutTree>();

        private sealed class RendererState
        {
            public Renderer Renderer;
            public bool Enabled;
        }

        private sealed class CutTree
        {
            public GameObject Object;
            public double CutHour;
            public string Key;
        }

        private void Awake()
        {
            instance = this;
            chopSeconds = Config.Bind("Woodcutting", "ChopSeconds", 6.6f,
                "Continuous seconds of the regular axe action (real time).");
            woodCount = Config.Bind("Woodcutting", "WoodPerTree", 20, "Pieces of firewood per tree (1-48).");
            // BepInEx keeps old values. Migrate the previous default only once.
            configRevision = Config.Bind("Woodcutting", "ConfigRevision", 0, "Internal migration marker; do not edit.");
            regrowHours = Config.Bind("Woodcutting", "RegrowHours", 168f,
                "Elapsed IN-GAME hours to regrow (default 168 for 7 days; 1 for testing). RegrowDays from older versions is no longer used.");
            regrowMinPlayerDistance = Config.Bind("Woodcutting", "RegrowMinPlayerDistance", 200f,
                "Minimum player distance in meters for visual regrowth after the in-game timer. Trees must also be outside the camera frustum.");
            lumberWood = Config.Bind("CargoWoodcutting", "WoodPerLumber", 12,
                "Experimental firewood yield for a verified lumber item (0 disables the extension, 1-48).");
            logsWood = Config.Bind("CargoWoodcutting", "WoodPerLogs", 20,
                "Experimental firewood yield for a verified logs cargo (0 disables the extension, 1-48).");
            saltBarrelWood = Config.Bind("CargoWoodcutting", "WoodPerEmptySaltBarrel", 3,
                "Firewood yield for a purchased empty salt barrel (0 disables the extension, 1-48).");
            treeTypes = Config.Bind("Woodcutting", "TreeTypes", "tree_*",
                "Comma-separated tree name patterns. * matches any sequence and ? one character. Use specific prefixes, e.g. tree_* or tree_fat*. Bare wildcards are rejected.");
            virtualTrees = Config.Bind("Woodcutting", "EnableColliderlessTrees", true,
                "Allow axe-only geometric targeting of verified tree trunks without a solid collider. No physical collider is added.");
            contextualHint = Config.Bind("Woodcutting", "ShowChopHint", true, "Display the native right-action icon and Chop tree hint.");
            minNpcDistance = Config.Bind("Woodcutting", "MinNpcDistance", 50f,
                "Minimum horizontal distance from the tree to an active NPC, in meters. 0 disables.");
            if (configRevision.Value < 3)
            {
                // New test defaults approved by the player. Preserve other custom values.
                if (woodCount.Value == 5 || woodCount.Value == 24) woodCount.Value = 20;
                if (minNpcDistance.Value == 0f) minNpcDistance.Value = 50f;
                configRevision.Value = 3;
            }
            crateRadius = Config.Bind("Woodcutting", "CrateSearchRadius", 2f,
                "Radius in meters to unsealed player-owned crates with free slots. Nearest first, any existing contents. 0 disables auto-fill.");
            persistentTrees = Config.Bind("Woodcutting", "PersistentTrees", true, "Save cut tree state in native modData. Restart after changing.");
            if (PointerRay == null)
            {
                Logger.LogError("GoPointer.raycastRay missing. Mod disabled; no objects modified.");
                failed = true;
                return;
            }
            try
            {
                foreach (MethodInfo m in typeof(UISoundPlayer).GetMethods())
                {
                    ParameterInfo[] p = m.GetParameters();
                    if (m.Name == "PlayUISound" && p.Length == 3 && p[0].ParameterType.IsEnum
                        && p[1].ParameterType == typeof(float) && p[2].ParameterType == typeof(float))
                    {
                        playSound = m;
                        soundEnum = p[0].ParameterType;
                        break;
                    }
                }
                harmony = new Harmony("local.aladin.sailwind.woodcutting");
                MethodInfo activate = AccessTools.Method(typeof(ShipItemAxe), "OnAltActivate", Type.EmptyTypes);
                MethodInfo held = AccessTools.Method(typeof(ShipItemAxe), "OnAltHeld", Type.EmptyTypes);
                if (activate == null || held == null) throw new MissingMethodException("Axe alternate action");
                harmony.Patch(activate, postfix: new HarmonyMethod(typeof(Woodcutting), "AfterActivate"));
                harmony.Patch(held, postfix: new HarmonyMethod(typeof(Woodcutting), "AfterHeld"));
                // Optional modules must not disable the already-proven cutting path.
                try
                {
                    if (PointedButton == null || StickyButton == null || ControlsText == null || RightIcon == null)
                        throw new MissingMemberException("Native LookUI fields");
                    harmony.Patch(AccessTools.Method(typeof(GoPointer), "LateUpdate"), postfix: new HarmonyMethod(typeof(Woodcutting), "AfterPointer"));
                }
                catch (Exception ex) { hintFailed = true; Logger.LogWarning("Contextual hint unavailable: " + ex.Message); }
                try
                {
                    if (persistentTrees.Value)
                    {
                        harmony.Patch(AccessTools.Method(typeof(SaveLoadManager), "LoadGame"), prefix: new HarmonyMethod(typeof(Woodcutting), "BeforeLoad"));
                        harmony.Patch(AccessTools.Method(typeof(SaveLoadManager), "LoadModData"), postfix: new HarmonyMethod(typeof(Woodcutting), "AfterLoadData"));
                        harmony.Patch(AccessTools.Method(typeof(SaveLoadManager), "SaveModData"), prefix: new HarmonyMethod(typeof(Woodcutting), "BeforeSaveData"));
                        persistenceReady = true;
                    }
                }
                catch (Exception ex) { Logger.LogWarning("Persistent trees unavailable; using scene-only mode: " + ex.Message); }
                try
                {
                    MethodInfo can = AccessTools.Method(typeof(ShipItemAxe), "CanChop", new Type[] { typeof(ShipItem) });
                    MethodInfo chop = AccessTools.Method(typeof(ShipItemAxe), "ChopItem", new Type[] { typeof(ShipItem) });
                    if (can == null || chop == null) throw new MissingMethodException("Native cargo axe path");
                    harmony.Patch(chop, prefix: new HarmonyMethod(typeof(Woodcutting), "BeforeCargoChop"),
                        finalizer: new HarmonyMethod(typeof(Woodcutting), "AfterCargoChop"));
                    harmony.Patch(can, prefix: new HarmonyMethod(typeof(Woodcutting), "BeforeCanChop"));
                    cargoReady = true;
                }
                catch (Exception ex) { Logger.LogWarning("Cargo cutting unavailable: " + ex.Message); }
                Logger.LogInfo("Ready 0.2.3. WoodPerTree=" + woodCount.Value + " | NPC distance=" + minNpcDistance.Value +
                    " | regrow hours=" + RegrowthHours().ToString("F2", CultureInfo.InvariantCulture) +
                    " | crate radius=" + crateRadius.Value + " | persistence=" + persistenceReady + " | hint=" + !hintFailed +
                    " | regrow min player distance=" + RegrowDistance() + " | off-screen required=True" +
                    " | cargo cutting=" + cargoReady + " | lumber=" + lumberWood.Value +
                    " | logs=" + logsWood.Value + " | empty salt barrel=" + saltBarrelWood.Value);
            }
            catch (Exception e)
            {
                failed = true;
                if (harmony != null) harmony.UnpatchSelf();
                Logger.LogError("Initialization failed; woodcutting disabled: " + e);
            }
        }

        // Exact prefab + exact instance name; never grant cutting by substring.
        // The two chip-log instruments are explicitly outside the allowlist.
        private static string CargoName(string name)
        {
            return CargoPrefix.Replace(CargoSuffix.Replace(name ?? "", "").Trim(), "").Trim().ToLowerInvariant();
        }

        private static bool IsLogsName(string name)
        {
            // Only an unmistakably named plural cargo item; a singular "log"
            // is diagnostic-only until the actual game prefab is confirmed.
            return name == "logs" || name == "wood logs";
        }

        private CargoKind IdentifyCargo(ShipItem item)
        {
            if (item == null || PrefabsDirectory.instance == null) return CargoKind.None;
            SaveablePrefab saveable = item.GetComponent<SaveablePrefab>();
            GameObject[] directory = PrefabsDirectory.instance.directory;
            if (saveable == null || directory == null || saveable.prefabIndex < 0 ||
                saveable.prefabIndex >= directory.Length) return CargoKind.None;
            int id = saveable.prefabIndex;
            if (id != 217 && id != 385 && !verifiedLogPrefabs.Contains(id)) return CargoKind.None;
            GameObject prefab = directory[id];
            if (prefab == null || prefab.GetComponent<ShipItem>() == null ||
                prefab.GetComponent<SaveablePrefab>() == null) return CargoKind.None;
            string source = CargoName(prefab.name);
            string actual = CargoName(item.gameObject.name);
            if (source != actual) return CargoKind.None;
            if (id == 217 && source == "lumber") return CargoKind.Lumber;
            if (id == 385 && source == "salt barrel" && item is ShipItemSalt &&
                prefab.GetComponent<ShipItemSalt>() != null) return CargoKind.SaltBarrel;
            if (id != 92 && id != 93 && IsLogsName(source) && item.GetComponent<Good>() != null &&
                prefab.GetComponent<Good>() != null) return CargoKind.Logs;
            return CargoKind.None;
        }

        private int CargoYield(CargoKind kind)
        {
            if (kind == CargoKind.Lumber) return Mathf.Clamp(lumberWood.Value, 0, 48);
            if (kind == CargoKind.Logs) return Mathf.Clamp(logsWood.Value, 0, 48);
            if (kind == CargoKind.SaltBarrel) return Mathf.Clamp(saltBarrelWood.Value, 0, 48);
            return 0;
        }

        private bool CanCutCargo(ShipItem item, CargoKind kind)
        {
            if (item == null || !item.sold || item.held != null || item.nailed ||
                item.itemRigidbodyC == null || !item.gameObject.activeInHierarchy) return false;
            SaveablePrefab saveable = item.GetComponent<SaveablePrefab>();
            if (saveable == null || saveable.instanceId == 0 || saveable.currentCrateId != 0) return false;
            Good good = item.GetComponent<Good>();
            if (good != null && good.GetMissionIndex() >= 0) return false;
            if (kind == CargoKind.SaltBarrel && !(item.amount <= 0f)) return false;
            return true;
        }

        private static bool BeforeCanChop(ShipItem __0, ref bool __result)
        {
            if (instance == null || instance.failed || !instance.cargoReady) return true;
            try
            {
                CargoKind kind = instance.IdentifyCargo(__0);
                if (kind == CargoKind.None || instance.CargoYield(kind) == 0) return true;
                // Native LookUI and the axe share CanChop. No prefab is mutated.
                __result = instance.CanCutCargo(__0, kind);
                return false;
            }
            catch (Exception ex)
            {
                instance.cargoReady = false;
                instance.Logger.LogWarning("Cargo eligibility disabled: " + ex.Message);
                return true;
            }
        }

        private static bool BeforeCargoChop(ShipItem __0, ref int __state)
        {
            __state = Int32.MinValue;
            if (instance == null || instance.failed || !instance.cargoReady) return true;
            try
            {
                CargoKind kind = instance.IdentifyCargo(__0);
                int count = instance.CargoYield(kind);
                if (kind == CargoKind.None || count == 0) return true;
                // Recheck ownership, mission, contents and save system on completion.
                GameObject first, second;
                if (!instance.CanCutCargo(__0, kind) || !instance.TryWoodPrefabs(out first, out second))
                {
                    instance.Notify("Cannot cut this cargo. Check ownership, contents and save readiness.");
                    return false;
                }
                instance.Logger.LogInfo("Native cargo chop requested: " + __0.gameObject.name +
                    " | kind=" + kind + " | wood=" + count + " | original yield=" + __0.firewoodAmount);
                __state = __0.firewoodAmount;
                __0.firewoodAmount = count;
                return true;
            }
            catch (Exception ex)
            {
                instance.Logger.LogWarning("Cargo cut cancelled: " + ex.Message);
                return false;
            }
        }

        // The original ChopItem performs its own movement/contents checks,
        // registers the wood and destroys the consumed item. Restore an
        // unconsumed item's field even if the original threw an exception.
        private static Exception AfterCargoChop(ShipItem __0, int __state, Exception __exception)
        {
            if (__state != Int32.MinValue && __0 != null)
                __0.firewoodAmount = __state;
            return __exception;
        }

        private void ReportCargoDirectory()
        {
            if (!cargoReady || cargoDirectoryReported || PrefabsDirectory.instance == null ||
                PrefabsDirectory.instance.directory == null) return;
            cargoDirectoryReported = true;
            GameObject[] directory = PrefabsDirectory.instance.directory;
            bool logsFound = false;
            for (int i = 0; i < directory.Length; i++)
            {
                GameObject prefab = directory[i];
                if (prefab == null) continue;
                string name = CargoName(prefab.name);
                if (i != 217 && i != 385 && !Regex.IsMatch(name, @"\b(lumber|logs?|salt barrel)\b")) continue;
                ShipItem item = prefab.GetComponent<ShipItem>();
                Good good = prefab.GetComponent<Good>();
                bool enabledLogs = i != 92 && i != 93 && IsLogsName(name) && item != null &&
                    good != null && prefab.GetComponent<SaveablePrefab>() != null;
                if (enabledLogs) verifiedLogPrefabs.Add(i);
                logsFound |= enabledLogs;
                Logger.LogInfo("Cargo prefab diagnostic: index=" + i + " | name=" + prefab.name +
                    " | ShipItem=" + (item != null) + " | Good=" + (good != null) +
                    " | SaveablePrefab=" + (prefab.GetComponent<SaveablePrefab>() != null) +
                    " | native wood=" + (item == null ? "n/a" : item.firewoodAmount.ToString()) +
                    " | verified logs candidate=" + enabledLogs);
            }
            if (!logsFound) Logger.LogInfo("No exact verified logs cargo prefab found; logs remain diagnostic-only.");
        }

        private static void AfterActivate(ShipItemAxe __instance)
        {
            if (instance == null || instance.failed) return;
            try { instance.Begin(__instance); }
            catch (Exception e) { instance.StopChop(); instance.Logger.LogError("Start failed: " + e); }
        }

        private static void AfterHeld(ShipItemAxe __instance)
        {
            if (instance == null || instance.failed) return;
            try { instance.ContinueChop(__instance); }
            catch (Exception e) { instance.StopChop(); instance.Logger.LogError("Cut failed: " + e); }
        }

        private bool CanUse(ShipItemAxe axe)
        {
            return axe != null && axe.sold && axe.held != null &&
                   !GameState.currentlyLoading && GameState.playing &&
                   !GameState.inCursorMenu && !GameState.sleeping && GameState.inBed == null;
        }

        private void Notify(string message)
        {
            Logger.LogInfo(message);
            if (NotificationUi.instance != null)
                NotificationUi.instance.ShowNotification(message);
        }

        private bool TryPointerRay(GoPointer pointer, out Ray ray)
        {
            ray = new Ray();
            if (pointer == null) return false;
            ray = (Ray)PointerRay.GetValue(pointer);
            return ray.direction.sqrMagnitude >= 0.9f;
        }

        private bool TryRay(GoPointer pointer, out Ray ray, out RaycastHit hit)
        {
            hit = new RaycastHit();
            if (!TryPointerRay(pointer, out ray)) return false;
            return Physics.Raycast(ray, out hit, Reach, InteractionMask);
        }

        private bool IsAllowedTree(string objectName)
        {
            if (String.IsNullOrEmpty(objectName)) return false;
            string baseName = InstanceSuffix.Replace(objectName, "");
            string entries = treeTypes.Value ?? "";
            foreach (string item in entries.Split(','))
            {
                string name = item.Trim();
                if (name.Length == 0) continue;
                int wildcard = name.IndexOfAny(new char[] { '*', '?' });
                if (wildcard < 0)
                {
                    if (String.Equals(name, baseName, StringComparison.OrdinalIgnoreCase))
                        return true;
                    continue;
                }
                // Require a meaningful literal prefix; never let "*" match
                // every collider in the game.
                if (wildcard < 3 || name.Length > 128) continue;
                string regex = @"\A" + Regex.Escape(name).Replace(@"\*", ".*")
                    .Replace(@"\?", ".") + @"\z";
                if (Regex.IsMatch(baseName, regex, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                    return true;
            }
            return false;
        }

        private bool IsSafeTree(GameObject candidate)
        {
            return candidate != null && candidate.activeInHierarchy && IsAllowedTree(candidate.name) &&
                candidate.GetComponentInParent<ShipItem>() == null &&
                candidate.GetComponentInChildren<ShipItem>(true) == null &&
                candidate.GetComponentInChildren<Terrain>(true) == null &&
                candidate.GetComponentInChildren<TerrainCollider>(true) == null &&
                candidate.GetComponentInChildren<SaveablePrefab>(true) == null;
        }

        private GameObject RootForTrunk(GameObject source)
        {
            // In the confirmed wood groups, the trunk is either the named tree
            // object or a child of it. Never use an arbitrary scene ancestor.
            Transform current = source.transform;
            GameObject root = null;
            for (int i = 0; current != null && i < 5; i++, current = current.parent)
            {
                if (IsAllowedTree(current.name)) root = current.gameObject;
                else if (root != null) break;
            }
            return root;
        }

        private bool IsColliderlessTree(GameObject candidate)
        {
            if (!IsSafeTree(candidate)) return false;
            foreach (Collider c in candidate.GetComponentsInChildren<Collider>(true))
            {
                if (c != null && c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger)
                    return false;
            }
            return true;
        }

        private bool TryVirtualHit(Ray worldRay, MeshFilter trunk, float limit, out Vector3 contact, out float distance)
        {
            contact = Vector3.zero;
            distance = float.PositiveInfinity;
            if (trunk == null || !trunk.gameObject.activeInHierarchy || trunk.sharedMesh == null || limit <= 0f)
                return false;
            // Intersect the oriented bounds of the trunk in local mesh space.
            // Convert the resulting point back to world space, so scaled or
            // rotated tree instances use the same 1.8m reach as normal cutting.
            Transform t = trunk.transform;
            Vector3 origin = t.InverseTransformPoint(worldRay.origin);
            Vector3 direction = t.InverseTransformVector(worldRay.direction);
            if (direction.sqrMagnitude < 0.000001f) return false;
            Ray localRay = new Ray(origin, direction.normalized);
            Bounds bounds = trunk.sharedMesh.bounds;
            float localDistance = 0f;
            if (!bounds.Contains(origin) && !bounds.IntersectRay(localRay, out localDistance))
                return false;
            contact = t.TransformPoint(localRay.GetPoint(localDistance));
            distance = Vector3.Dot(contact - worldRay.origin, worldRay.direction.normalized);
            return distance >= 0f && distance <= limit;
        }

        private bool TryFindVirtualTree(Ray ray, float limit, out GameObject root, out MeshFilter trunk, out Vector3 contact)
        {
            root = null;
            trunk = null;
            contact = Vector3.zero;
            if (!virtualTrees.Value || CombinedSources == null) return false;
            float best = limit;
            int groups = 0, sourcesSeen = 0, rootsSeen = 0, noCollider = 0;
            HashSet<MeshFilter> seen = new HashSet<MeshFilter>();
            List<string> nearby = new List<string>();
            // Only use the original meshes in the game's verified tree-wood
            // material groups, not combined outputs, foliage, or terrain.
            foreach (MeshCombiner group in Resources.FindObjectsOfTypeAll<MeshCombiner>())
            {
                if (group == null || !group.gameObject.scene.IsValid() || !group.gameObject.scene.isLoaded)
                    continue;
                string material = group.materialToCombine == null ? "" : group.materialToCombine.name;
                if (material.IndexOf("tree wood", StringComparison.OrdinalIgnoreCase) < 0 &&
                    group.name.IndexOf("tree wood", StringComparison.OrdinalIgnoreCase) < 0) continue;
                groups++;
                GameObject[] sources = CombinedSources.GetValue(group) as GameObject[];
                if (sources == null) continue;
                foreach (GameObject source in sources)
                {
                    if (source == null || !source.activeInHierarchy) continue;
                    sourcesSeen++;
                    MeshFilter mesh = source.GetComponent<MeshFilter>();
                    if (mesh == null || mesh.sharedMesh == null || !seen.Add(mesh)) continue;
                    GameObject candidate = RootForTrunk(source);
                    if (candidate == null) continue;
                    rootsSeen++;
                    if (!IsColliderlessTree(candidate)) continue;
                    noCollider++;
                    float approx = Vector3.Distance(ray.origin, source.transform.position);
                    if (approx <= 6f && nearby.Count < 10)
                        nearby.Add(candidate.name + " (~" + approx.ToString("F1") + "m)");
                    Vector3 p;
                    float d;
                    if (TryVirtualHit(ray, mesh, best, out p, out d))
                    {
                        root = candidate;
                        trunk = mesh;
                        contact = p;
                        best = d;
                    }
                }
            }
            Logger.LogInfo("Virtual tree scan: wood groups=" + groups + " | sources=" + sourcesSeen +
                " | allowed roots=" + rootsSeen + " | colliderless=" + noCollider +
                " | nearby=" + String.Join(", ", nearby.ToArray()) +
                " | result=" + (root == null ? "(none)" : root.name) +
                " | unobstructed reach=" + limit.ToString("F2"));
            if (root != null)
            {
                Logger.LogInfo("Virtual tree candidate: " + root.name + " | trunk mesh=" + trunk.name +
                    " | distance=" + best.ToString("F2") + " | position=" + root.transform.position);
                return true;
            }
            // Diagnostic only: detect terrain tree instances near the player,
            // which cannot be cut through individual MeshCombiner sources.
            foreach (Terrain terrain in Terrain.activeTerrains)
            {
                if (terrain == null || terrain.terrainData == null) continue;
                Vector3 local = terrain.transform.InverseTransformPoint(ray.origin);
                Vector3 size = terrain.terrainData.size;
                if (local.x >= -10f && local.z >= -10f && local.x <= size.x + 10f && local.z <= size.z + 10f)
                    Logger.LogInfo("Terrain diagnostic: " + terrain.name +
                        " | tree instances=" + terrain.terrainData.treeInstanceCount);
            }
            return false;
        }

        // Check configured tree patterns; retain the structural checks below, and
        // never deactivate a parent island, Terrain, item, or unrelated collider.
        private void RefreshTrunkCache()
        {
            if (Time.unscaledTime < nextTrunkScan) return;
            nextTrunkScan = Time.unscaledTime + 2f;
            trunkCache.Clear();
            if (!virtualTrees.Value || CombinedSources == null) return;
            HashSet<MeshFilter> seen = new HashSet<MeshFilter>();
            foreach (MeshCombiner group in Resources.FindObjectsOfTypeAll<MeshCombiner>())
            {
                if (group == null || !group.gameObject.scene.IsValid() || !group.gameObject.scene.isLoaded ||
                    !group.gameObject.activeInHierarchy) continue;
                string material = group.materialToCombine == null ? "" : group.materialToCombine.name;
                if (material.IndexOf("tree wood", StringComparison.OrdinalIgnoreCase) < 0 &&
                    group.name.IndexOf("tree wood", StringComparison.OrdinalIgnoreCase) < 0) continue;
                GameObject[] sources = CombinedSources.GetValue(group) as GameObject[];
                if (sources == null) continue;
                foreach (GameObject source in sources)
                {
                    if (source == null || !source.activeInHierarchy) continue;
                    MeshFilter mesh = source.GetComponent<MeshFilter>();
                    if (mesh == null || mesh.sharedMesh == null || !seen.Add(mesh)) continue;
                    GameObject root = RootForTrunk(source);
                    if (IsColliderlessTree(root)) trunkCache.Add(new TrunkCandidate { Root = root, Trunk = mesh });
                }
            }
        }

        private static void AfterPointer(GoPointer __instance)
        {
            if (instance == null || instance.failed || instance.hintFailed || !instance.contextualHint.Value) return;
            try { instance.ShowTreeHint(__instance); }
            catch (Exception ex)
            {
                instance.hintFailed = true;
                instance.Logger.LogWarning("Tree hint disabled for this session: " + ex.Message);
            }
        }

        private void ShowTreeHint(GoPointer pointer)
        {
            if (!Settings.controlsTextEnabled || pointer.lookUI == null) return;
            ShipItemAxe axe = pointer.GetHeldItem() as ShipItemAxe;
            if (!CanUse(axe) || axe.held != pointer) return;
            // The original game gets priority for all interactive objects.
            if ((PointedButton.GetValue(pointer) as GoPointerButton) != null ||
                (StickyButton.GetValue(pointer) as GoPointerButton) != null || pointer.GetPointedAtItem() != null) return;
            Ray ray;
            if (!TryPointerRay(pointer, out ray)) return;
            RaycastHit hit;
            bool physical = Physics.Raycast(ray, out hit, Reach, InteractionMask);
            GameObject target = physical ? FindTree(hit, false) : null;
            Vector3 contact = physical ? hit.point : Vector3.zero;
            if (target == null && virtualTrees.Value)
            {
                RefreshTrunkCache();
                float best = physical ? Mathf.Min(Reach, hit.distance) : Reach;
                foreach (TrunkCandidate entry in trunkCache)
                {
                    if (entry.Root == null || !entry.Root.activeInHierarchy || entry.Trunk == null) continue;
                    Vector3 point;
                    float distance;
                    if (TryVirtualHit(ray, entry.Trunk, best, out point, out distance))
                    {
                        target = entry.Root;
                        contact = point;
                        best = distance;
                    }
                }
            }
            if (target == null || IsAlreadyCut(target)) return;
            bool blocked = NpcTooClose(target, false);
            Camera cam = Camera.main;
            TextMesh label = ControlsText.GetValue(pointer.lookUI) as TextMesh;
            if (label == null || cam == null) return;
            pointer.lookUI.ClearText();
            // Same native TextMesh, camera facing and RMB icon as other actions.
            // Guarantee a little separation from the camera for virtual hits.
            pointer.lookUI.transform.position = ray.origin + ray.direction *
                Mathf.Max(0.65f, Vector3.Distance(ray.origin, contact));
            pointer.lookUI.transform.LookAt(cam.transform);
            if (!blocked) RightIcon.Invoke(pointer.lookUI, null);
            label.text = blocked ? "\nNo tree cutting in town" : "\nChop tree";
        }

        private void CollectNpc<T>() where T : Component
        {
            foreach (T npc in UnityEngine.Object.FindObjectsOfType<T>())
            {
                if (npc != null && npc.gameObject.activeInHierarchy) npcCache.Add(npc.transform);
            }
        }

        private bool NpcTooClose(GameObject tree, bool fresh)
        {
            float limit = Mathf.Max(0f, minNpcDistance.Value);
            if (limit <= 0f || tree == null) return false;
            if (fresh || Time.unscaledTime >= nextNpcScan)
            {
                nextNpcScan = Time.unscaledTime + 2f;
                npcCache.Clear();
                CollectNpc<NPCAnimations>();
                CollectNpc<NPCPlayerCol>();
                CollectNpc<Shopkeeper>();
                CollectNpc<PortDude>();
                CollectNpc<QuestDude>();
                CollectNpc<TavernRumorsDude>();
                CollectNpc<CargoTransportDude>();
            }
            Vector3 p = tree.transform.position;
            float squared = limit * limit;
            Transform nearest = null;
            foreach (Transform npc in npcCache)
            {
                if (npc == null || !npc.gameObject.activeInHierarchy) continue;
                Vector3 delta = npc.position - p;
                float distance = delta.x * delta.x + delta.z * delta.z;
                if (distance < squared) { squared = distance; nearest = npc; }
            }
            if (nearest == null) return false;
            if (fresh) Logger.LogInfo("NPC restriction: " + nearest.name + " | distance=" + Mathf.Sqrt(squared).ToString("F1"));
            return true;
        }

        private GameObject FindTree(RaycastHit hit, bool diagnostic)
        {
            if (hit.collider == null || hit.collider is TerrainCollider) return null;
            GameObject candidate = hit.collider.gameObject;
            if (!IsAllowedTree(candidate.name))
            {
                if (diagnostic && candidate.name.StartsWith("tree", StringComparison.OrdinalIgnoreCase))
                    Logger.LogInfo("Unknown tree type: " + candidate.name + " (use F3 to confirm; add the base name or a specific prefix pattern to TreeTypes if it is a tree).");
                return null;
            }
            if (!IsSafeTree(candidate))
            {
                if (diagnostic) Logger.LogWarning("Rejected unsafe tree candidate: " + candidate.name);
                return null;
            }
            Renderer render = candidate.GetComponentInChildren<Renderer>(true);
            if (diagnostic)
            {
                string parent = candidate.transform.parent == null ? "(none)" : candidate.transform.parent.name;
                Logger.LogInfo("Tree candidate: " + candidate.name + " | parent=" + parent +
                    " | collider=" + hit.collider.GetType().Name + " | layer=" + candidate.layer +
                    " | renderer=" + (render == null ? "(none)" : render.name) +
                    " | renderer enabled=" + (render != null && render.enabled) +
                    " | Unity static batch=" + (render != null && render.isPartOfStaticBatch) +
                    " | position=" + candidate.transform.position);
            }
            // If collision and visual mesh are separate, diagnose instead of
            // disabling the collider and granting wood for an invisible change.
            if (render == null)
            {
                if (diagnostic) Notify("Tree mesh not found. Please send the BepInEx log.");
                return null;
            }
            return candidate;
        }

        private void Begin(ShipItemAxe axe)
        {
            if (activeAxe != null && activeAxe != axe) return;
            if (activeTree != null) CancelChop("new axe activation");
            else StopChop();
            if (!CanUse(axe) || axe.held.GetPointedAtItem() != null) return;
            Ray ray;
            if (!TryPointerRay(axe.held, out ray)) return;
            RaycastHit hit;
            bool physical = Physics.Raycast(ray, out hit, Reach, InteractionMask);
            GameObject target = physical ? FindTree(hit, true) : null;
            MeshFilter virtualTrunk = null;
            Vector3 contact = physical ? hit.point : Vector3.zero;
            if (target == null)
            {
                float limit = physical ? Mathf.Min(Reach, hit.distance) : Reach;
                if (!TryFindVirtualTree(ray, limit, out target, out virtualTrunk, out contact)) return;
            }
            if (IsAlreadyCut(target)) { Notify("Tree already cut."); return; }
            if (NpcTooClose(target, true)) { Notify("Tree cutting is prohibited within town limits."); return; }
            GameObject first, second;
            if (!TryWoodPrefabs(out first, out second))
            {
                Notify("Wood prefabs or save system not ready. No tree changed.");
                return;
            }
            activeAxe = axe;
            activeTree = target;
            activeVirtualTrunk = virtualTrunk;
            treeHit = contact;
            startedAt = Time.unscaledTime;
            lastHeldAt = startedAt;
            nextSound = startedAt + 0.45f;
            rotationBefore = axe.heldRotationOffset;
            rotationCaptured = true;
            Notify("Chopping tree... keep holding.");
        }

        private void ContinueChop(ShipItemAxe axe)
        {
            if (activeAxe != axe) return;
            if (!CanUse(axe) || activeTree == null || !activeTree.activeInHierarchy ||
                axe.held.GetPointedAtItem() != null)
            {
                CancelChop("axe unavailable, menu/other item targeted, or tree inactive");
                return;
            }
            Ray ray;
            RaycastHit hit;
            if (activeVirtualTrunk != null)
            {
                if (!TryPointerRay(axe.held, out ray))
                {
                    CancelChop("invalid virtual aim");
                    return;
                }
                bool physical = Physics.Raycast(ray, out hit, Reach, InteractionMask);
                float limit = physical ? Mathf.Min(Reach, hit.distance) : Reach;
                Vector3 contact;
                float distance;
                if (!TryVirtualHit(ray, activeVirtualTrunk, limit, out contact, out distance))
                {
                    CancelChop("virtual trunk no longer within aim/reach or is obstructed");
                    return;
                }
                treeHit = contact;
            }
            else if (!TryRay(axe.held, out ray, out hit) || hit.collider == null ||
                hit.collider.gameObject != activeTree)
            {
                CancelChop(hit.collider != null ? "aim changed to " + hit.collider.name : "no collider within reach");
                return;
            }
            lastHeldAt = Time.unscaledTime;
            float duration = Mathf.Clamp(chopSeconds.Value, 2f, 60f);
            float elapsed = lastHeldAt - startedAt;
            // A separate swing while cutting trees, not a modification of
            // the native animation routine for wooden items.
            axe.heldRotationOffset = rotationBefore - 70f *
                (0.5f - 0.5f * Mathf.Cos(elapsed * 2f * Mathf.PI / 0.7f));
            if (lastHeldAt >= nextSound)
            {
                Sound(10, 0.7f);
                nextSound = lastHeldAt + 0.7f;
            }
            if (elapsed < duration) return;
            GameObject target = activeTree;
            Vector3 finalContact = treeHit;
            StopChop();
            if (NpcTooClose(target, true)) { Notify("Tree cutting is prohibited within town limits."); return; }
            Cut(target, finalContact, ray.origin);
        }

        private void Sound(int index, float volume)
        {
            try
            {
                if (playSound != null && UISoundPlayer.instance != null)
                    playSound.Invoke(UISoundPlayer.instance,
                        new object[] { Enum.ToObject(soundEnum, index), 1f, volume });
            }
            catch (Exception e)
            {
                Logger.LogWarning("Native chop sound unavailable: " + e.Message);
                playSound = null;
            }
        }

        private bool TryWoodPrefabs(out GameObject first, out GameObject second)
        {
            first = null;
            second = null;
            if (PrefabsDirectory.instance == null || SaveLoadManager.instance == null ||
                !SaveLoadManager.readyToSave) return false;
            GameObject[] directory = PrefabsDirectory.instance.directory;
            if (directory == null || directory.Length <= 283) return false;
            first = directory[282];
            second = directory[283];
            return IsWood(first) && IsWood(second);
        }

        private bool IsWood(GameObject prefab)
        {
            return prefab != null &&
                prefab.name.IndexOf("fuel wood chopped", StringComparison.OrdinalIgnoreCase) >= 0 &&
                prefab.GetComponent<ShipItem>() != null &&
                prefab.GetComponent<SaveablePrefab>() != null;
        }

        private void SetRenderer(Renderer renderer, bool enabled, List<RendererState> undo)
        {
            if (renderer == null || renderer.enabled == enabled) return;
            undo.Add(new RendererState { Renderer = renderer, Enabled = renderer.enabled });
            renderer.enabled = enabled;
        }

        private void RestoreVisuals(List<RendererState> undo)
        {
            for (int i = undo.Count - 1; i >= 0; i--)
                if (undo[i].Renderer != null) undo[i].Renderer.enabled = undo[i].Enabled;
        }

        // A cut must not leave a ghost in the game's pre-combined scenery.
        // The batch's original source objects are retained by Sailwind even
        // with their MeshRenderers disabled. Enable those renderers and hide
        // only the generated renderers under the matching MeshCombiner. No
        // objects, meshes, colliders, or original materials are destroyed.
        private bool PrepareTreeVisual(GameObject tree, List<RendererState> undo)
        {
            int matchingBatches = 0;
            if (CombinedSources != null)
            {
                MeshCombiner[] combiners = Resources.FindObjectsOfTypeAll<MeshCombiner>();
                foreach (MeshCombiner combiner in combiners)
                {
                    if (combiner == null || !combiner.gameObject.scene.IsValid() ||
                        combiner.gameObject.scene.handle != tree.scene.handle) continue;
                    GameObject[] sources = CombinedSources.GetValue(combiner) as GameObject[];
                    if (sources == null || sources.Length == 0) continue;
                    bool containsTree = false;
                    foreach (GameObject source in sources)
                    {
                        if (source != null && (source == tree || source.transform.IsChildOf(tree.transform)))
                        {
                            containsTree = true;
                            break;
                        }
                    }
                    if (!containsTree) continue;
                    matchingBatches++;

                    List<MeshRenderer> originals = new List<MeshRenderer>();
                    foreach (GameObject source in sources)
                    {
                        if (source == null)
                        {
                            Logger.LogWarning("Cannot expand " + combiner.name + ": missing source object.");
                            return false;
                        }
                        MeshRenderer renderer = source.GetComponent<MeshRenderer>();
                        MeshFilter filter = source.GetComponent<MeshFilter>();
                        if (renderer == null || filter == null || filter.sharedMesh == null)
                        {
                            Logger.LogWarning("Cannot expand " + combiner.name + ": invalid source " + source.name);
                            return false;
                        }
                        if (!originals.Contains(renderer)) originals.Add(renderer);
                    }

                    List<MeshRenderer> outputs = new List<MeshRenderer>();
                    foreach (Transform child in combiner.transform)
                    {
                        MeshRenderer renderer = child.GetComponent<MeshRenderer>();
                        MeshFilter filter = child.GetComponent<MeshFilter>();
                        if (renderer != null && filter != null && filter.sharedMesh != null &&
                            !originals.Contains(renderer))
                            outputs.Add(renderer);
                    }
                    if (outputs.Count == 0)
                    {
                        Logger.LogWarning("Cannot expand " + combiner.name + ": no generated mesh renderers.");
                        return false;
                    }
                    int before = undo.Count;
                    foreach (MeshRenderer renderer in originals) SetRenderer(renderer, true, undo);
                    foreach (MeshRenderer renderer in outputs) SetRenderer(renderer, false, undo);
                    if (undo.Count != before)
                        Logger.LogInfo("Expanded scenery batch: " + combiner.name +
                            " | original renderers=" + originals.Count + " | combined renderers=" + outputs.Count);
                }
            }

            bool individualVisible = false;
            Renderer[] treeRenderers = tree.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in treeRenderers)
            {
                if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                {
                    individualVisible = true;
                    break;
                }
            }
            Logger.LogInfo("Tree visual: " + tree.name + " | matching batches=" + matchingBatches +
                " | individual renderer enabled=" + individualVisible +
                " | combinedObjects field found=" + (CombinedSources != null));
            if (!individualVisible)
            {
                // An invisible source with no verified group may have a
                // representation elsewhere. Do not grant wood for a ghost.
                Logger.LogWarning("Tree has no active individual renderer after batch lookup: " + tree.name);
                return false;
            }
            return true;
        }

        private void Cut(GameObject tree, Vector3 hit, Vector3 player)
        {
            GameObject first, second;
            if (tree == null || !tree.activeInHierarchy || !TryWoodPrefabs(out first, out second))
            {
                Notify("Tree or wood not ready. No tree changed.");
                return;
            }
            if (IsAlreadyCut(tree)) return;
            int count = Mathf.Clamp(woodCount.Value, 1, 48);
            string key = persistenceReady ? TreeKey(tree) : null;
            double cutHour;
            if (!TryGameHour(out cutHour))
            {
                Notify("Game clock not ready. No tree changed.");
                return;
            }
            LogTreeSize(tree);
            Vector3 towardPlayer = player - hit;
            towardPlayer.y = 0f;
            if (towardPlayer.sqrMagnitude < 0.01f) towardPlayer = Vector3.forward;
            towardPlayer.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, towardPlayer);
            Vector3 basePoint = hit + towardPlayer * 0.35f;
            int columns = count <= 6 ? 3 : (count <= 30 ? 5 : 6);
            List<GameObject> spawned = new List<GameObject>();
            List<RendererState> visualUndo = new List<RendererState>();
            try
            {
                if (!PrepareTreeVisual(tree, visualUndo))
                {
                    RestoreVisuals(visualUndo);
                    Notify("Cannot identify tree visual mesh. No tree changed.");
                    return;
                }
                for (int i = 0; i < count; i++)
                {
                    // Place pieces in a small grid on the player's side of the tree.
                    Vector3 p = basePoint + side * ((i % columns - (columns - 1) * 0.5f) * 0.28f)
                        + towardPlayer * ((i / columns) * 0.26f);
                    RaycastHit floor;
                    if (Physics.Raycast(p + Vector3.up * 0.35f, Vector3.down, out floor, 5f, InteractionMask))
                        p.y = floor.point.y + 0.25f;
                    else p.y += 0.25f;
                    GameObject item = Instantiate(i % 2 == 0 ? first : second, p,
                        Quaternion.Euler(0f, i * 57f, 0f));
                    spawned.Add(item);
                    ShipItem shipItem = item.GetComponent<ShipItem>();
                    SaveablePrefab saveable = item.GetComponent<SaveablePrefab>();
                    if (shipItem == null || saveable == null)
                        throw new InvalidOperationException("Wood instance lacks required components.");
                    shipItem.sold = true;
                    saveable.RegisterToSave();
                }
                tree.SetActive(false);
                cutTrees.Add(new CutTree { Object = tree, CutHour = cutHour, Key = key });
                if (key != null)
                {
                    savedCuts[key] = cutHour;
                    Logger.LogInfo("Persistent cut recorded: " + tree.name + " | " + FormatHour(cutHour) +
                        " | regrows at " + FormatHour(cutHour + RegrowthHours()));
                }
                else if (persistenceReady) Logger.LogWarning("Tree has no verified island identity; scene-only regrowth for " + tree.name);
            }
            catch (Exception e)
            {
                foreach (GameObject item in spawned)
                {
                    if (item == null) continue;
                    try
                    {
                        SaveablePrefab saveable = item.GetComponent<SaveablePrefab>();
                        if (saveable != null) saveable.Unregister();
                    }
                    catch (Exception cleanup) { Logger.LogWarning("Rollback unregister: " + cleanup.Message); }
                    Destroy(item);
                }
                if (key != null) savedCuts.Remove(key);
                cutTrees.RemoveAll(delegate(CutTree entry) { return entry.Object == tree; });
                if (tree != null && !tree.activeSelf) tree.SetActive(true);
                RestoreVisuals(visualUndo);
                Logger.LogError("Cut rolled back: " + e);
                Notify("Chopping failed; tree restored.");
                return;
            }
            Sound(11, 0.25f);
            Notify("Tree cut: " + count + " pieces of firewood.");
            if (crateRadius.Value > 0f) StartCoroutine(FillCrates(tree, spawned, loadEpoch));
        }

        private void CancelChop(string reason)
        {
            if (activeTree != null)
                Logger.LogInfo("Chop interrupted: " + activeTree.name + " | " + reason +
                    " | held seconds=" + (Time.unscaledTime - startedAt).ToString("F1"));
            StopChop();
        }

        private void StopChop()
        {
            if (rotationCaptured && activeAxe != null) activeAxe.heldRotationOffset = rotationBefore;
            rotationCaptured = false;
            activeAxe = null;
            activeTree = null;
            activeVirtualTrunk = null;
        }

        private int CrateCapacity(CrateInventory inv)
        {
            CrateInventoryUI ui = CrateInventoryUI.instance;
            if (inv == null || ui == null || ui.containerMeshes == null || ui.buttons == null) return 0;
            MeshFilter mesh = inv.GetComponent<MeshFilter>();
            if (mesh == null || mesh.sharedMesh == null) return 0;
            int[] capacities = { 12, 20, 30, 8 };
            for (int i = 0; i < capacities.Length && i < ui.containerMeshes.Length; i++)
                if (mesh.sharedMesh == ui.containerMeshes[i]) return Mathf.Min(capacities[i], ui.buttons.Length);
            return 0; // Never guess the capacity of an unknown box.
        }

        private bool CanFillCrate(CrateInventory inv)
        {
            if (inv == null || !inv.gameObject.activeInHierarchy || inv.containedItems == null) return false;
            ShipItemCrate crate = inv.GetComponent<ShipItemCrate>();
            SaveablePrefab saveable = inv.GetComponent<SaveablePrefab>();
            CrateInventoryUI ui = CrateInventoryUI.instance;
            // Only unsealed purchased crates, not held or inside another crate.
            // The amount field is sealed cargo; containedItems can contain any items.
            if (crate == null || !crate.sold || crate.held != null || Mathf.Abs(crate.amount) > 0.001f ||
                saveable == null || saveable.instanceId == 0 || saveable.currentCrateId != 0 ||
                ui == null || (ui.showingUI && ui.currentCrate == inv)) return false;
            return CrateCapacity(inv) > inv.containedItems.Count;
        }

        private float CrateRadius()
        {
            float radius = crateRadius.Value;
            return Single.IsNaN(radius) ? 0f : Mathf.Clamp(radius, 0f, 20f);
        }

        private List<CrateCandidate> FindCrates(Vector3 trunkPosition, float radius)
        {
            List<CrateCandidate> candidates = new List<CrateCandidate>();
            if (radius <= 0f) return candidates;
            float radiusSquared = radius * radius;
            foreach (CrateInventory inv in UnityEngine.Object.FindObjectsOfType<CrateInventory>())
            {
                if (inv == null) continue;
                float distance = (inv.transform.position - trunkPosition).sqrMagnitude;
                if (distance > radiusSquared || !CanFillCrate(inv)) continue;
                candidates.Add(new CrateCandidate { Inventory = inv, DistanceSquared = distance });
            }
            candidates.Sort(delegate(CrateCandidate a, CrateCandidate b)
            {
                int cmp = a.DistanceSquared.CompareTo(b.DistanceSquared);
                return cmp != 0 ? cmp : a.Inventory.GetInstanceID().CompareTo(b.Inventory.GetInstanceID());
            });
            return candidates;
        }

        private IEnumerator FillCrates(GameObject tree, List<GameObject> pieces, int epoch)
        {
            // All pieces already exist as normal registered ground items.
            yield return null;
            yield return new WaitForEndOfFrame();
            if (epoch != loadEpoch || GameState.currentlyLoading || !GameState.playing ||
                !SaveLoadManager.readyToSave || tree == null) yield break;

            int inserted = 0;
            int pieceIndex = 0;
            int cratesUsed = 0;
            bool abort = false;
            try
            {
                float radius = CrateRadius();
                List<CrateCandidate> candidates = FindCrates(tree.transform.position, radius);
                Logger.LogInfo("Crate search: eligible=" + candidates.Count + " | radius=" + radius.ToString("F1"));
                foreach (CrateCandidate candidate in candidates)
                {
                    if (abort || pieceIndex >= pieces.Count || tree == null) break;
                    CrateInventory inv = candidate.Inventory;
                    if (!CanFillCrate(inv) ||
                        (inv.transform.position - tree.transform.position).sqrMagnitude > radius * radius) continue;
                    ShipItemCrate crate = inv.GetComponent<ShipItemCrate>();
                    SaveablePrefab boxSave = inv.GetComponent<SaveablePrefab>();
                    if (crate == null || crate.itemRigidbodyC == null || crate.GetItemRigidbody() == null || boxSave == null)
                        continue;

                    int before = inv.containedItems.Count;
                    int placed = 0;
                    int capacity = CrateCapacity(inv);
                    while (pieceIndex < pieces.Count && CanFillCrate(inv) &&
                        inv.containedItems.Count < capacity)
                    {
                        GameObject piece = pieces[pieceIndex];
                        if (piece == null) { pieceIndex++; continue; }
                        ShipItem item = piece.GetComponent<ShipItem>();
                        SaveablePrefab saveable = piece.GetComponent<SaveablePrefab>();
                        // Skip only items that are no longer available, never move existing contents.
                        if (item == null || saveable == null || item.held != null ||
                            saveable.currentCrateId != 0 || item.itemRigidbodyC == null)
                        { pieceIndex++; continue; }
                        Vector3 oldPosition = piece.transform.position;
                        try
                        {
                            if (item.GetItemRigidbody() == null) { pieceIndex++; continue; }
                            inv.InsertItem(item);
                            if (!inv.containedItems.Contains(item) || saveable.currentCrateId != boxSave.instanceId)
                                throw new InvalidOperationException("Native crate insertion did not register item.");
                            inserted++;
                            placed++;
                            pieceIndex++;
                        }
                        catch (Exception ex)
                        {
                            // Stop distribution on mutation failure. Never retry an uncertain item in another box.
                            Logger.LogWarning("Crate insertion failed; ending auto-fill: " + ex.Message);
                            try
                            {
                                if (inv != null && inv.containedItems.Contains(item)) inv.WithdrawItem(item);
                                piece.transform.position = oldPosition;
                            }
                            catch (Exception rollback) { Logger.LogError("Crate rollback: " + rollback.Message); }
                            abort = true;
                            break;
                        }
                    }
                    if (placed > 0)
                    {
                        cratesUsed++;
                        Logger.LogInfo("Crate filled: " + inv.name + " | distance=" +
                            Mathf.Sqrt(candidate.DistanceSquared).ToString("F2") +
                            " | existing=" + before + " | added=" + placed + " | capacity=" + capacity);
                    }
                }
            }
            catch (Exception ex) { Logger.LogWarning("Auto-fill aborted: " + ex.Message); }
            Logger.LogInfo("Wood storage: crate=" + inserted + " | ground=" + (pieces.Count - inserted) +
                " | crates used=" + cratesUsed);
            if (inserted > 0) Notify(inserted + " firewood in " + cratesUsed + " crate(s); " +
                (pieces.Count - inserted) + " on ground.");
        }

        private void LogTreeSize(GameObject tree)
        {
            try
            {
                // Prefer the source trunk, not the combined foliage bounds.
                MeshFilter trunk = null;
                {
                    foreach (MeshCombiner group in Resources.FindObjectsOfTypeAll<MeshCombiner>())
                    {
                        if (group == null || group.gameObject.scene.handle != tree.scene.handle || CombinedSources == null) continue;
                        string material = group.materialToCombine == null ? "" : group.materialToCombine.name;
                        if (material.IndexOf("tree wood", StringComparison.OrdinalIgnoreCase) < 0 &&
                            group.name.IndexOf("tree wood", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        GameObject[] sources = CombinedSources.GetValue(group) as GameObject[];
                        if (sources == null) continue;
                        foreach (GameObject source in sources)
                        {
                            if (source == null || (source != tree && !source.transform.IsChildOf(tree.transform))) continue;
                            MeshFilter candidate = source.GetComponent<MeshFilter>();
                            if (candidate != null && candidate.sharedMesh != null) { trunk = candidate; break; }
                        }
                        if (trunk != null && trunk.sharedMesh != null) break;
                    }
                }
                if (trunk == null || trunk.sharedMesh == null) trunk = tree.GetComponent<MeshFilter>();
                if (trunk == null || trunk.sharedMesh == null) return;
                Vector3 bounds = trunk.sharedMesh.bounds.size;
                Vector3 scale = trunk.transform.lossyScale;
                Vector3 size = new Vector3(Mathf.Abs(bounds.x * scale.x), Mathf.Abs(bounds.y * scale.y), Mathf.Abs(bounds.z * scale.z));
                Logger.LogInfo("Tree size diagnostic: " + tree.name + " | source=" + trunk.name +
                    " | mesh bounds scaled (m) x=" + size.x.ToString("F2", CultureInfo.InvariantCulture) +
                    " y=" + size.y.ToString("F2", CultureInfo.InvariantCulture) +
                    " z=" + size.z.ToString("F2", CultureInfo.InvariantCulture));
            }
            catch (Exception ex) { Logger.LogWarning("Size diagnostic unavailable: " + ex.Message); }
        }

        private static string PositionPart(float value)
        {
            if (Mathf.Abs(value) < 0.0005f) value = 0f;
            return value.ToString("F3", CultureInfo.InvariantCulture);
        }

        private string TreeKey(GameObject tree)
        {
            if (tree == null) return null;
            IslandSceneryScene island = tree.GetComponentInParent<IslandSceneryScene>();
            if (island == null || island.transform == tree.transform || island.parentIslandIndex < 0) return null;
            // A path of local positions is independent of the floating origin,
            // does not depend on volatile instance IDs or sibling insertion.
            List<string> parts = new List<string>();
            Transform cursor = tree.transform;
            while (cursor != null && cursor != island.transform)
            {
                Vector3 pos = cursor.localPosition;
                string name = Convert.ToBase64String(Encoding.UTF8.GetBytes(cursor.name));
                parts.Add(name + ":" + PositionPart(pos.x) + "," + PositionPart(pos.y) + "," + PositionPart(pos.z));
                cursor = cursor.parent;
            }
            if (cursor != island.transform || parts.Count == 0) return null;
            parts.Reverse();
            return island.parentIslandIndex.ToString(CultureInfo.InvariantCulture) + "/" + String.Join("/", parts.ToArray());
        }

        // Sailwind saves Sun.sun.globalTime (hours, 0..24) and increments
        // GameState.day on its wrap. Use its own clock, never wall-clock time.
        private static bool TryGameHour(out double hour)
        {
            hour = 0d;
            if (Sun.sun == null) return false;
            float time = Sun.sun.globalTime;
            if (Single.IsNaN(time) || Single.IsInfinity(time) || time < 0f || time > 24f) return false;
            hour = (double)GameState.day * 24d + (double)time;
            return true;
        }

        private double RegrowthHours()
        {
            float hours = regrowHours.Value;
            if (Single.IsNaN(hours) || Single.IsInfinity(hours)) return 168d;
            return Math.Max(0.01d, (double)hours);
        }

        private static int HourDay(double hour)
        {
            return (int)Math.Floor(hour / 24d);
        }

        private static string FormatHour(double hour)
        {
            int day = HourDay(hour);
            return "day=" + day.ToString(CultureInfo.InvariantCulture) + " hour=" +
                (hour - day * 24d).ToString("F3", CultureInfo.InvariantCulture);
        }

        private bool IsAlreadyCut(GameObject tree)
        {
            foreach (CutTree cut in cutTrees)
                if (cut.Object == tree) return true;
            if (!persistenceReady || savedCuts.Count == 0) return false;
            string key = TreeKey(tree);
            // Expiry is eligibility, not permission to cut again.
            return key != null && savedCuts.ContainsKey(key);
        }

        private bool Expired(double cutHour)
        {
            double now;
            // With an unavailable game clock keep the saved cut; never guess real time.
            return TryGameHour(out now) && now - cutHour >= RegrowthHours();
        }

        private static void BeforeLoad()
        {
            if (instance == null || !instance.persistenceReady) return;
            try
            {
                instance.ResetTreeState();
                if (GameState.modData != null)
                {
                    GameState.modData.Remove(SaveKey);
                    GameState.modData.Remove(HourSaveKey);
                }
            }
            catch (Exception ex) { instance.Logger.LogWarning("Before load: " + ex.Message); }
        }

        private static void AfterLoadData()
        {
            if (instance == null || !instance.persistenceReady) return;
            try { instance.ReadSavedCuts(); }
            catch (Exception ex) { instance.Logger.LogWarning("Tree data load failed: " + ex.Message); }
        }

        private static void BeforeSaveData()
        {
            if (instance == null || !instance.persistenceReady) return;
            try { instance.WriteSavedCuts(); }
            catch (Exception ex) { instance.Logger.LogWarning("Tree data save failed: " + ex.Message); }
        }

        private void ResetTreeState()
        {
            StopChop();
            loadEpoch++;
            foreach (CutTree cut in cutTrees)
            {
                if (cut.Object != null && cut.Object.scene.isLoaded && !cut.Object.activeSelf)
                    cut.Object.SetActive(true);
            }
            cutTrees.Clear();
            savedCuts.Clear();
            trunkCache.Clear();
            npcCache.Clear();
            nextTrunkScan = nextNpcScan = nextReconcile = 0f;
            sceneGraceUntil = Time.unscaledTime + 5f;
            lastSlot = SaveSlots.currentSlot;
        }

        private void ReadSavedCuts()
        {
            savedCuts.Clear();
            lastSlot = SaveSlots.currentSlot;
            // Keep v1 as the authoritative index so a rollback to 0.2.0 can
            // edit/expire cuts without an obsolete v2 entry resurrecting them.
            Dictionary<string, double> exact = new Dictionary<string, double>(StringComparer.Ordinal);
            string hourData;
            if (GameState.modData != null && GameState.modData.TryGetValue(HourSaveKey, out hourData) &&
                !String.IsNullOrEmpty(hourData))
            {
                foreach (string line in hourData.Split('\n'))
                {
                    int delimiter = line.IndexOf('|');
                    if (delimiter <= 0 || delimiter >= line.Length - 1) continue;
                    double hour;
                    if (!Double.TryParse(line.Substring(0, delimiter), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out hour) || Double.IsNaN(hour) || Double.IsInfinity(hour) ||
                        hour < (double)Int32.MinValue * 24d || hour >= (double)Int32.MaxValue * 24d)
                        continue;
                    string key = line.Substring(delimiter + 1);
                    if (key.Length <= 4096) exact[key] = hour;
                }
            }
            double now;
            bool clockReady = TryGameHour(out now);
            int legacy = 0;
            int expired = 0;
            string data;
            if (GameState.modData != null && GameState.modData.TryGetValue(SaveKey, out data) && !String.IsNullOrEmpty(data))
            {
                foreach (string line in data.Split('\n'))
                {
                    int delimiter = line.IndexOf('|');
                    if (delimiter <= 0 || delimiter >= line.Length - 1) continue;
                    int day;
                    if (!Int32.TryParse(line.Substring(0, delimiter), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out day)) continue;
                    string key = line.Substring(delimiter + 1);
                    if (key.Length > 4096 || day > (clockReady ? HourDay(now) : GameState.day)) continue;
                    double hour;
                    if (!exact.TryGetValue(key, out hour) || HourDay(hour) != day)
                    {
                        // Legacy saves did not store time of day. Use the latest
                        // plausible point on that original cut day (at most 24 h
                        // late); same-day records anchor to the loaded game clock.
                        hour = clockReady ? Math.Min(now, (double)day * 24d + 23.99999d) :
                            (double)day * 24d + 23.99999d;
                        legacy++;
                    }
                    else if (clockReady && hour > now)
                        hour = now; // Native save coroutine samples time before modData.
                    if (clockReady && now - hour >= RegrowthHours()) expired++;
                    savedCuts[key] = hour;
                }
            }
            nextReconcile = 0f;
            sceneGraceUntil = Time.unscaledTime + 5f;
            Logger.LogInfo("Persistent tree records loaded: " + savedCuts.Count + " | migrated day-only=" + legacy +
                " | eligible pending=" + expired + " | slot=" + lastSlot +
                (clockReady ? " | " + FormatHour(now) : " | clock pending"));
        }

        private void WriteSavedCuts()
        {
            if (lastSlot >= 0 && lastSlot != SaveSlots.currentSlot) ResetTreeState();
            if (GameState.modData == null) GameState.modData = new Dictionary<string, string>();
            StringBuilder legacyData = new StringBuilder();
            StringBuilder exactData = new StringBuilder();
            int count = 0;
            foreach (KeyValuePair<string, double> cut in savedCuts)
            {
                legacyData.Append(HourDay(cut.Value).ToString(CultureInfo.InvariantCulture)).Append('|').Append(cut.Key).Append('\n');
                exactData.Append(cut.Value.ToString("R", CultureInfo.InvariantCulture)).Append('|').Append(cut.Key).Append('\n');
                count++;
            }
            // Both keys belong only to this mod; retain the day-only index for rollback.
            GameState.modData[SaveKey] = legacyData.ToString();
            GameState.modData[HourSaveKey] = exactData.ToString();
            Logger.LogInfo("Persistent tree records saved: " + count + " | slot=" + SaveSlots.currentSlot + " | game-hour format");
        }

        private bool HidePreviouslyCut(GameObject tree)
        {
            if (tree == null || !IsSafeTree(tree)) return false;
            List<RendererState> undo = new List<RendererState>();
            try
            {
                if (!PrepareTreeVisual(tree, undo)) { RestoreVisuals(undo); return false; }
                tree.SetActive(false);
                return true;
            }
            catch (Exception ex)
            {
                RestoreVisuals(undo);
                Logger.LogWarning("Could not restore cut state: " + ex.Message);
                return false;
            }
        }

        private float RegrowDistance()
        {
            float distance = regrowMinPlayerDistance.Value;
            return Single.IsNaN(distance) || Single.IsInfinity(distance) ? 200f : Mathf.Max(0f, distance);
        }

        private static bool TryTreeBounds(GameObject tree, out Bounds worldBounds)
        {
            worldBounds = new Bounds();
            bool found = false;
            // Shared mesh bounds remain available while the tree is inactive.
            // Include all eight transformed corners of every source mesh, not
            // just the trunk; no use of inactive Renderer.bounds.
            foreach (MeshFilter filter in tree.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter == null || filter.sharedMesh == null) continue;
                Bounds local = filter.sharedMesh.bounds;
                Vector3 center = local.center, extent = local.extents;
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Vector3 point = filter.transform.TransformPoint(center +
                                new Vector3(extent.x * x, extent.y * y, extent.z * z));
                            if (!found) { worldBounds = new Bounds(point, Vector3.zero); found = true; }
                            else worldBounds.Encapsulate(point);
                        }
            }
            if (found) worldBounds.Expand(2f);
            return found;
        }

        private static bool TryRegrowView(out Vector3 player, out Plane[] planes)
        {
            player = Vector3.zero;
            planes = null;
            Camera cam = Camera.main;
            if (cam == null || !cam.enabled || !cam.gameObject.activeInHierarchy ||
                Refs.charController == null || !Refs.charController.gameObject.activeInHierarchy) return false;
            player = Refs.charController.transform.position;
            planes = GeometryUtility.CalculateFrustumPlanes(cam);
            return planes != null && planes.Length == 6;
        }

        private bool CanRegrow(GameObject tree, double cutHour, Vector3 player, Plane[] planes)
        {
            if (tree == null || planes == null || !Expired(cutHour)) return false;
            float minimum = RegrowDistance();
            if ((tree.transform.position - player).sqrMagnitude < minimum * minimum) return false;
            Bounds world;
            if (!TryTreeBounds(tree, out world)) return false;
            return !GeometryUtility.TestPlanesAABB(planes, world);
        }

        private void ForgetRegrown(CutTree cut, Vector3 player)
        {
            cut.Object.SetActive(true);
            if (cut.Key != null) savedCuts.Remove(cut.Key);
            nextTrunkScan = 0f;
            double now;
            TryGameHour(out now);
            Logger.LogInfo("Tree regrown off-screen: " + cut.Object.name + " | elapsed game hours=" +
                (now - cut.CutHour).ToString("F3", CultureInfo.InvariantCulture) +
                " | player distance=" + Vector3.Distance(player, cut.Object.transform.position).ToString("F1") +
                " | " + FormatHour(now));
        }

        private static bool TryIslandIndex(string key, out int index)
        {
            index = -1;
            int slash = key.IndexOf('/');
            return slash > 0 && Int32.TryParse(key.Substring(0, slash), out index) && index >= 0;
        }

        private void ReconcileCutTrees()
        {
            if (cutTrees.Count == 0 && savedCuts.Count == 0) return;
            // One camera frustum per reconciliation, at most every 2 seconds.
            Vector3 player;
            Plane[] planes;
            bool viewReady = TryRegrowView(out player, out planes);
            HashSet<string> known = new HashSet<string>(StringComparer.Ordinal);
            for (int i = cutTrees.Count - 1; i >= 0; i--)
            {
                CutTree cut = cutTrees[i];
                if (cut.Object == null) { cutTrees.RemoveAt(i); continue; }
                if (viewReady && CanRegrow(cut.Object, cut.CutHour, player, planes))
                {
                    ForgetRegrown(cut, player);
                    cutTrees.RemoveAt(i);
                    continue;
                }
                if (cut.Object.activeInHierarchy) HidePreviouslyCut(cut.Object);
                if (cut.Key != null) known.Add(cut.Key);
            }
            if (!persistenceReady || savedCuts.Count <= known.Count) return;
            HashSet<int> islandsNeeded = new HashSet<int>();
            foreach (string key in savedCuts.Keys)
            {
                if (known.Contains(key)) continue;
                int index;
                if (TryIslandIndex(key, out index)) islandsNeeded.Add(index);
            }
            // Include inactive scenery roots so disabled/LOD-hidden islands
            // are never mistaken for an actually unloaded island.
            HashSet<int> loadedIslands = new HashSet<int>();
            foreach (IslandSceneryScene island in Resources.FindObjectsOfTypeAll<IslandSceneryScene>())
            {
                if (island == null || !island.gameObject.scene.IsValid() || !island.gameObject.scene.isLoaded) continue;
                loadedIslands.Add(island.parentIslandIndex);
                if (!island.gameObject.activeInHierarchy || !islandsNeeded.Contains(island.parentIslandIndex)) continue;
                foreach (Transform candidate in island.GetComponentsInChildren<Transform>(false))
                {
                    if (candidate == null || !IsAllowedTree(candidate.name)) continue;
                    GameObject tree = candidate.gameObject;
                    string key = TreeKey(tree);
                    double hour;
                    if (key == null || known.Contains(key) || !savedCuts.TryGetValue(key, out hour)) continue;
                    if (!IsSafeTree(tree)) continue;
                    if (viewReady && CanRegrow(tree, hour, player, planes))
                    {
                        // Fresh scenery already contains the original tree.
                        savedCuts.Remove(key);
                        nextTrunkScan = 0f;
                        Logger.LogInfo("Tree regrowth accepted on restored off-screen scenery: " + tree.name);
                        continue;
                    }
                    if (!HidePreviouslyCut(tree)) continue;
                    cutTrees.Add(new CutTree { Object = tree, CutHour = hour, Key = key });
                    known.Add(key);
                    Logger.LogInfo("Restored cut tree: " + tree.name + " | island=" + island.parentIslandIndex +
                        " | cut " + FormatHour(hour) + " | timer eligible at " + FormatHour(hour + RegrowthHours()) +
                        " | wait for distance and off-screen");
                }
            }
            // For an island truly absent from loaded scenes, regrowth can
            // happen naturally on return. Require an expired timer, a valid
            // player/camera, a settled load, known island anchor and distance.
            if (!viewReady || Time.unscaledTime < sceneGraceUntil || Refs.islands == null) return;
            List<string> absentExpired = new List<string>();
            foreach (KeyValuePair<string, double> entry in savedCuts)
            {
                int islandIndex;
                if (known.Contains(entry.Key) || !Expired(entry.Value) ||
                    !TryIslandIndex(entry.Key, out islandIndex) || loadedIslands.Contains(islandIndex) ||
                    islandIndex >= Refs.islands.Length || Refs.islands[islandIndex] == null) continue;
                float minimum = RegrowDistance();
                if ((Refs.islands[islandIndex].position - player).sqrMagnitude < minimum * minimum) continue;
                absentExpired.Add(entry.Key);
            }
            foreach (string key in absentExpired)
            {
                savedCuts.Remove(key);
                Logger.LogInfo("Tree regrowth eligible on unloaded island: " + key);
            }
        }

        private void Update()
        {
            if (failed) return;
            if (rotationCaptured &&
                (!CanUse(activeAxe) || Time.unscaledTime - lastHeldAt > 0.25f))
                CancelChop("button released or axe not available");
            if (GameState.currentlyLoading || !GameState.playing) return;
            if (lastSlot < 0) lastSlot = SaveSlots.currentSlot;
            else if (lastSlot != SaveSlots.currentSlot)
            {
                ResetTreeState();
                if (persistenceReady && GameState.modData != null)
                {
                    GameState.modData.Remove(SaveKey);
                    GameState.modData.Remove(HourSaveKey);
                }
            }
            if (Time.unscaledTime < nextReconcile) return;
            nextReconcile = Time.unscaledTime + 2f;
            try { ReportCargoDirectory(); }
            catch (Exception ex) { cargoDirectoryReported = true; Logger.LogWarning("Cargo diagnostic unavailable: " + ex.Message); }
            try { ReconcileCutTrees(); }
            catch (Exception ex) { Logger.LogWarning("Tree state reconcile failed: " + ex.Message); }
        }
        private void OnDestroy()
        {
            StopChop();
            if (harmony != null) harmony.UnpatchSelf();
            if (instance == this) instance = null;
        }
    }
}
