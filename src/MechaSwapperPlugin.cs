using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace DSP.MechaSwapper
{
    /// <summary>
    /// Plugin that changes the mecha's appearance with custom colors
    /// </summary>
    [BepInPlugin("com.dsp.mechaswapper", "DSP Mecha Swapper", "2.0.0")]
    public class MechaSwapperPlugin : BaseUnityPlugin
    {
        private Harmony _harmony;
        private const string PLUGIN_VERSION = "2.0.0-CONTINUOUS-UPDATE";
        private static ManualLogSource StaticLogger;

        // Configuration: Customize your mecha color here!
        // Set RGB values between 0.0 and 1.0
        // Examples:
        //   Cyan-blue: new Color(0.2f, 0.8f, 1.0f)
        //   Pink-red: new Color(1.0f, 0.3f, 0.5f)
        //   Gold: new Color(1.0f, 0.84f, 0.0f)
        //   Purple: new Color(0.6f, 0.2f, 1.0f)
        private static readonly Color CUSTOM_MECHA_COLOR = new Color(0.2f, 0.8f, 1.0f); // Cyan-blue
        private static bool hasInspected = false;
        private static float lastColorApplyTime = 0f;
        private static int colorApplicationAttempts = 0;

        private void Awake()
        {
            StaticLogger = Logger;

            Logger.LogInfo($"========================================");
            Logger.LogInfo($"MechaSwapper VERSION {PLUGIN_VERSION} LOADING");
            Logger.LogInfo($"========================================");
            Logger.LogInfo($"Custom mecha color: R={CUSTOM_MECHA_COLOR.r}, G={CUSTOM_MECHA_COLOR.g}, B={CUSTOM_MECHA_COLOR.b}");

            try
            {
                _harmony = new Harmony("com.dsp.mechaswapper");

                Logger.LogInfo("Attempting to patch Mecha.Init...");
                var mechaInitMethod = AccessTools.Method(typeof(Mecha), "Init");
                Logger.LogInfo($"Mecha.Init method found: {mechaInitMethod != null}");

                Logger.LogInfo("Attempting to patch Player.SetForNewGame...");
                var playerSetMethod = AccessTools.Method(typeof(Player), "SetForNewGame");
                Logger.LogInfo($"Player.SetForNewGame method found: {playerSetMethod != null}");

                _harmony.PatchAll(typeof(MechaSwapperPlugin));

                Logger.LogInfo("MechaSwapper: Harmony patches applied successfully!");

                // List all patches
                var patches = Harmony.GetAllPatchedMethods();
                Logger.LogInfo($"Total patched methods in game: {patches.Count()}");
            }
            catch (Exception ex)
            {
                Logger.LogError($"Error applying patches: {ex}");
            }

            Logger.LogInfo($"========================================");
        }

        private void Start()
        {
            Logger.LogInfo("[MechaSwapper] Start() called - plugin is active in scene");
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }

        private void Update()
        {
            // Log once per second to verify Update is running
            if (colorApplicationAttempts == 0 && Time.time > 1f)
            {
                Logger.LogInfo("[MechaSwapper] Update() IS RUNNING - will attempt color application every 2 seconds");
                colorApplicationAttempts = 1;
            }

            // Continuously try to apply colors every 2 seconds for the first 30 seconds, then every 10 seconds
            float currentTime = Time.time;
            float interval = colorApplicationAttempts < 15 ? 2f : 10f;

            if (currentTime - lastColorApplyTime > interval)
            {
                lastColorApplyTime = currentTime;

                Logger.LogInfo($"[MechaSwapper] UPDATE #{colorApplicationAttempts} - Attempting to apply mecha color (version {PLUGIN_VERSION})");
                colorApplicationAttempts++;

                try
                {
                    if (GameMain.mainPlayer != null && GameMain.mainPlayer.mecha != null)
                    {
                        Logger.LogInfo("[MechaSwapper] Player and mecha found in Update, applying color...");
                        ModifyMechaAppearance(GameMain.mainPlayer.mecha);

                        // Also try to find and color the player's visual model directly
                        SearchAndColorPlayerModel();
                    }
                    else
                    {
                        Logger.LogInfo($"[MechaSwapper] GameMain.mainPlayer or mecha is null (mainPlayer: {GameMain.mainPlayer != null}, mecha: {GameMain.mainPlayer?.mecha != null})");
                    }
                }
                catch (Exception ex)
                {
                    Logger.LogError($"[MechaSwapper] Exception in Update: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Patches the Mecha.Init method to inspect and modify the mecha appearance
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Mecha), "Init")]
        private static void Mecha_Init_Postfix(Mecha __instance)
        {
            if (__instance == null)
                return;

            try
            {
                StaticLogger.LogInfo("[MechaSwapper] ===== Mecha Init Postfix Called =====");

                // Inspect the Mecha class structure (only once for performance)
                if (!hasInspected)
                {
                    InspectMechaClass(__instance);
                    hasInspected = true;
                }

                // Try to modify the mecha's appearance
                ModifyMechaAppearance(__instance);
            }
            catch (Exception ex)
            {
                StaticLogger.LogError($"[MechaSwapper] Error in Mecha_Init_Postfix: {ex}");
            }
        }

        /// <summary>
        /// Patches Player to find and color the mecha via the Player class
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Player), "SetForNewGame")]
        private static void Player_SetForNewGame_Postfix(Player __instance)
        {
            try
            {
                StaticLogger.LogInfo("[MechaSwapper] Player SetForNewGame called, attempting to color mecha via Player");
                if (__instance != null)
                {
                    InspectPlayerClass(__instance);
                    if (__instance.mecha != null)
                    {
                        ModifyMechaAppearance(__instance.mecha);
                    }
                }
            }
            catch (Exception ex)
            {
                StaticLogger.LogError($"[MechaSwapper] Error in Player_SetForNewGame_Postfix: {ex}");
            }
        }

        /// <summary>
        /// Inspects the Mecha class to understand its structure
        /// </summary>
        private static void InspectMechaClass(Mecha mecha)
        {
            try
            {
                StaticLogger.LogInfo("[MechaSwapper] ===== Inspecting Mecha Class =====");
                Type mechaType = mecha.GetType();

                // Log all fields that might contain visual components
                StaticLogger.LogInfo("[MechaSwapper] Fields that might contain visual components:");
                var fields = mechaType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                int count = 0;
                foreach (var field in fields)
                {
                    if (count >= 50) break; // Limit to avoid spam

                    var fieldType = field.FieldType;
                    if (fieldType == typeof(GameObject) || fieldType == typeof(Transform) ||
                        fieldType.Name.Contains("Renderer") || fieldType.Name.Contains("Model") ||
                        fieldType.Name.Contains("Visual") || fieldType.Name.Contains("Appearance") ||
                        typeof(Component).IsAssignableFrom(fieldType))
                    {
                        StaticLogger.LogInfo($"[MechaSwapper]   - {field.Name} : {field.FieldType.Name}");
                        try
                        {
                            var value = field.GetValue(mecha);
                            if (value != null)
                            {
                                StaticLogger.LogInfo($"[MechaSwapper]     Value type: {value.GetType().Name}");
                            }
                        }
                        catch { }
                        count++;
                    }
                }

                // Check if Mecha inherits from Component/MonoBehaviour
                StaticLogger.LogInfo($"[MechaSwapper] Mecha base type: {mechaType.BaseType?.Name}");
                StaticLogger.LogInfo($"[MechaSwapper] Is Component: {typeof(Component).IsAssignableFrom(mechaType)}");
                StaticLogger.LogInfo($"[MechaSwapper] Is MonoBehaviour: {typeof(MonoBehaviour).IsAssignableFrom(mechaType)}");

                StaticLogger.LogInfo("[MechaSwapper] ===== Inspection Complete =====");
            }
            catch (Exception ex)
            {
                StaticLogger.LogError($"[MechaSwapper] Error inspecting Mecha class: {ex}");
            }
        }

        /// <summary>
        /// Inspects the Player class to find visual/model components
        /// </summary>
        private static void InspectPlayerClass(Player player)
        {
            try
            {
                StaticLogger.LogInfo("[MechaSwapper] ===== Inspecting Player Class =====");
                Type playerType = player.GetType();

                // Look for animator, model, or visual-related fields
                var fields = playerType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                StaticLogger.LogInfo("[MechaSwapper] Player fields that might contain visual components:");
                int count = 0;
                foreach (var field in fields)
                {
                    if (count >= 30) break;

                    var fieldType = field.FieldType;
                    if (fieldType == typeof(GameObject) || fieldType == typeof(Transform) ||
                        fieldType.Name.Contains("Animator") || fieldType.Name.Contains("Model") ||
                        fieldType.Name.Contains("Renderer") || fieldType.Name.Contains("Visual") ||
                        typeof(Component).IsAssignableFrom(fieldType))
                    {
                        StaticLogger.LogInfo($"[MechaSwapper]   - {field.Name} : {field.FieldType.Name}");
                        try
                        {
                            var value = field.GetValue(player);
                            if (value != null)
                            {
                                StaticLogger.LogInfo($"[MechaSwapper]     Value type: {value.GetType().Name}");

                                // Try to apply color to this component
                                GameObject targetObj = null;
                                if (value is GameObject)
                                    targetObj = (GameObject)value;
                                else if (value is Transform)
                                    targetObj = ((Transform)value).gameObject;
                                else if (value is Component)
                                    targetObj = ((Component)value).gameObject;

                                if (targetObj != null)
                                {
                                    int modified = ApplyColorToGameObject(targetObj, $"Player.{field.Name}");
                                    if (modified > 0)
                                        StaticLogger.LogInfo($"[MechaSwapper]     Applied color to {modified} materials from {field.Name}!");
                                }
                            }
                        }
                        catch { }
                        count++;
                    }
                }

                StaticLogger.LogInfo("[MechaSwapper] ===== Player Inspection Complete =====");
            }
            catch (Exception ex)
            {
                StaticLogger.LogError($"[MechaSwapper] Error inspecting Player class: {ex}");
            }
        }

        /// <summary>
        /// Attempts to modify the mecha's appearance
        /// </summary>
        private static void ModifyMechaAppearance(Mecha mecha)
        {
            try
            {
                StaticLogger.LogInfo($"[MechaSwapper] Attempting to modify mecha appearance to color: RGB({CUSTOM_MECHA_COLOR.r:F2}, {CUSTOM_MECHA_COLOR.g:F2}, {CUSTOM_MECHA_COLOR.b:F2})");

                Type mechaType = mecha.GetType();
                int modificationsApplied = 0;

                // Approach 1: Look for GameObject or Transform fields
                var fields = mechaType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

                foreach (var field in fields)
                {
                    try
                    {
                        var value = field.GetValue(mecha);
                        if (value == null) continue;

                        GameObject targetObj = null;

                        // Check if this field is a GameObject
                        if (value is GameObject)
                        {
                            targetObj = (GameObject)value;
                            StaticLogger.LogInfo($"[MechaSwapper] Found GameObject field: {field.Name}");
                        }
                        // Check if this field is a Transform
                        else if (value is Transform)
                        {
                            targetObj = ((Transform)value).gameObject;
                            StaticLogger.LogInfo($"[MechaSwapper] Found Transform field: {field.Name}");
                        }
                        // Check if this field is a Component
                        else if (value is Component)
                        {
                            targetObj = ((Component)value).gameObject;
                            StaticLogger.LogInfo($"[MechaSwapper] Found Component field: {field.Name} (type: {value.GetType().Name})");
                        }

                        if (targetObj != null)
                        {
                            int changed = ApplyColorToGameObject(targetObj, field.Name);
                            modificationsApplied += changed;
                        }
                    }
                    catch (Exception ex)
                    {
                        // Skip fields that can't be accessed
                        StaticLogger.LogWarning($"[MechaSwapper] Could not access field: {ex.Message}");
                    }
                }

                // Approach 2: If Mecha inherits from Component, try to get its gameObject
                if (typeof(Component).IsAssignableFrom(mechaType))
                {
                    StaticLogger.LogInfo("[MechaSwapper] Mecha is a Component, accessing its GameObject directly");
                    Component mechaComponent = (Component)(object)mecha;
                    if (mechaComponent != null && mechaComponent.gameObject != null)
                    {
                        int changed = ApplyColorToGameObject(mechaComponent.gameObject, "MechaComponent");
                        modificationsApplied += changed;
                    }
                }

                if (modificationsApplied > 0)
                {
                    StaticLogger.LogInfo($"[MechaSwapper] ✓ Successfully applied color to {modificationsApplied} materials!");
                }
                else
                {
                    StaticLogger.LogWarning("[MechaSwapper] ✗ No renderers found to modify. Check the inspection logs for field details.");
                }
            }
            catch (Exception ex)
            {
                StaticLogger.LogError($"[MechaSwapper] Error modifying mecha appearance: {ex}");
            }
        }

        /// <summary>
        /// Applies custom color to all renderers in a GameObject hierarchy
        /// </summary>
        private static int ApplyColorToGameObject(GameObject obj, string sourceName)
        {
            int modificationsApplied = 0;

            try
            {
                // Get all renderers including inactive ones
                var renderers = obj.GetComponentsInChildren<Renderer>(true);
                StaticLogger.LogInfo($"[MechaSwapper] Found {renderers.Length} renderers in '{sourceName}' ({obj.name})");

                foreach (var renderer in renderers)
                {
                    if (renderer == null) continue;

                    try
                    {
                        // Get materials from the renderer
                        var materials = renderer.materials;
                        StaticLogger.LogInfo($"[MechaSwapper]   Renderer '{renderer.name}' has {materials.Length} materials");

                        for (int i = 0; i < materials.Length; i++)
                        {
                            if (materials[i] == null) continue;

                            // Try different color properties
                            bool modified = false;

                            if (materials[i].HasProperty("_Color"))
                            {
                                materials[i].SetColor("_Color", CUSTOM_MECHA_COLOR);
                                modified = true;
                                StaticLogger.LogInfo($"[MechaSwapper]     ✓ Set _Color on material {i} '{materials[i].name}'");
                            }

                            if (materials[i].HasProperty("_BaseColor"))
                            {
                                materials[i].SetColor("_BaseColor", CUSTOM_MECHA_COLOR);
                                modified = true;
                                StaticLogger.LogInfo($"[MechaSwapper]     ✓ Set _BaseColor on material {i} '{materials[i].name}'");
                            }

                            if (materials[i].HasProperty("_EmissionColor"))
                            {
                                materials[i].SetColor("_EmissionColor", CUSTOM_MECHA_COLOR * 0.5f);
                                modified = true;
                                StaticLogger.LogInfo($"[MechaSwapper]     ✓ Set _EmissionColor on material {i} '{materials[i].name}'");
                            }

                            if (modified)
                            {
                                modificationsApplied++;
                            }
                            else
                            {
                                StaticLogger.LogInfo($"[MechaSwapper]     Material {i} '{materials[i].name}' has no recognized color properties");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        StaticLogger.LogWarning($"[MechaSwapper] Error modifying renderer '{renderer.name}': {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                StaticLogger.LogError($"[MechaSwapper] Error in ApplyColorToGameObject: {ex}");
            }

            return modificationsApplied;
        }

        /// <summary>
        /// Searches for and colors the mecha using the Player.animator approach (like dsp-icarus-skins)
        /// </summary>
        private static void SearchAndColorPlayerModel()
        {
            try
            {
                StaticLogger.LogInfo("[MechaSwapper] ===== Searching for Mecha via Player.animator =====");

                if (GameMain.mainPlayer == null)
                {
                    StaticLogger.LogWarning("[MechaSwapper] GameMain.mainPlayer is null");
                    return;
                }

                if (GameMain.mainPlayer.animator == null)
                {
                    StaticLogger.LogWarning("[MechaSwapper] GameMain.mainPlayer.animator is null");
                    return;
                }

                StaticLogger.LogInfo("[MechaSwapper] Accessing renderers from Player.animator...");
                Renderer[] renderers = GameMain.mainPlayer.animator.GetComponentsInChildren<Renderer>(true);
                StaticLogger.LogInfo($"[MechaSwapper] Found {renderers.Length} renderers in animator");

                int totalModifications = 0;
                bool foundIcarusMaterial = false;

                foreach (Renderer renderer in renderers)
                {
                    if (renderer == null) continue;

                    Material mat = renderer.sharedMaterial;
                    if (mat != null)
                    {
                        StaticLogger.LogInfo($"[MechaSwapper] Renderer '{renderer.name}' has material: '{mat.name}'");

                        // Look for icarus materials
                        if (mat.name.StartsWith("icarus"))
                        {
                            foundIcarusMaterial = true;
                            StaticLogger.LogInfo($"[MechaSwapper] ✓ Found Icarus material: '{mat.name}'");

                            // Apply color
                            if (mat.HasProperty("_Color"))
                            {
                                mat.SetColor("_Color", CUSTOM_MECHA_COLOR);
                                StaticLogger.LogInfo($"[MechaSwapper] ✓ Set _Color on '{mat.name}'");
                                totalModifications++;
                            }

                            if (mat.HasProperty("_BaseColor"))
                            {
                                mat.SetColor("_BaseColor", CUSTOM_MECHA_COLOR);
                                StaticLogger.LogInfo($"[MechaSwapper] ✓ Set _BaseColor on '{mat.name}'");
                                totalModifications++;
                            }

                            if (mat.HasProperty("_EmissionColor"))
                            {
                                mat.SetColor("_EmissionColor", CUSTOM_MECHA_COLOR * 0.5f);
                                StaticLogger.LogInfo($"[MechaSwapper] ✓ Set _EmissionColor on '{mat.name}'");
                            }
                        }
                    }
                }

                if (totalModifications > 0)
                {
                    StaticLogger.LogInfo($"[MechaSwapper] ===== SUCCESS: Applied color to {totalModifications} material properties! =====");
                }
                else if (foundIcarusMaterial)
                {
                    StaticLogger.LogWarning("[MechaSwapper] Found Icarus materials but they don't have _Color or _BaseColor properties");
                }
                else
                {
                    StaticLogger.LogWarning("[MechaSwapper] No Icarus materials found in animator renderers");
                }
            }
            catch (Exception ex)
            {
                StaticLogger.LogError($"[MechaSwapper] Error in SearchAndColorPlayerModel: {ex}");
            }
        }

        /// <summary>
        /// Patch MechaArmorModel to maintain our custom color
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MechaArmorModel), "RefreshMaterialParametersStatic")]
        private static void MechaArmorModel_RefreshMaterialParametersStatic_Postfix(MechaArmorModel __instance)
        {
            try
            {
                if (__instance != null && __instance.inst_part_ar_mat != null)
                {
                    __instance.inst_part_ar_mat.SetColor("_Color", CUSTOM_MECHA_COLOR);
                    StaticLogger.LogInfo($"[MechaSwapper] MechaArmorModel patch: Set color to {CUSTOM_MECHA_COLOR}");
                }
            }
            catch (Exception ex)
            {
                StaticLogger.LogError($"[MechaSwapper] Error in MechaArmorModel patch: {ex}");
            }
        }
    }
}
