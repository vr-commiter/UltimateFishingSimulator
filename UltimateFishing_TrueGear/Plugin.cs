using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.Mono;
using HarmonyLib;
using Moonlit.IceFishing;
using MyTrueGear;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.Remoting.Metadata.W3cXsd2001;
using UnityEngine;

namespace UltimateFishing_TrueGear
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        internal static new ManualLogSource Logger;
        internal static TrueGearMod _TrueGear;

        private static EffectQueueRunner runner;

        private static float fishNetMoveTime = 0;
        private static Vector3 lastFishNetLocation = new Vector3();
        private static float boatTime = 0;
        private static float lastDepth = 0;
        private static float lastDepthTime = 0;
        private static float updateTensionTime = 0;
        private static float rotateLineGuardTime = 0;
        private static float updateThrowStrengthTime = 0;

        private void Awake()
        {
            // Plugin startup logic
            Logger = base.Logger;

            Harmony.CreateAndPatchAll(typeof(Plugin));
            _TrueGear = new TrueGearMod();

            Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");

            GameObject go = new GameObject("TrueGearEffectQueue");
            GameObject.DontDestroyOnLoad(go);
            runner = go.AddComponent<EffectQueueRunner>();

        }

        private static void EnqueuePlay(string effect, float power)
        {
            runner.Enqueue(effect, power);
        }


        [HarmonyPostfix, HarmonyPatch(typeof(FishingController), "ThrowBait")]
        private static void FishingController_ThrowBait_Postfix(FishingController __instance)
        {
            Logger.LogInfo("----------------------------------------------");
            if (VRManager.isVROn && VRControllersManager.Instance.isLeftHanded)
            {
                Logger.LogInfo("LeftHandThrowBait");
                _TrueGear.Play("LeftHandThrowBait");
            }
            else
            {
                Logger.LogInfo("RightHandThrowBait");
                _TrueGear.Play("RightHandThrowBait");
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(FishingController), "UpdateThrowStrength")]
        private static void FishingController_UpdateThrowStrength_Postfix(FishingController __instance)
        {
            if (Time.time - updateThrowStrengthTime < 0.1f)
            {
                return;
            }
            updateThrowStrengthTime = Time.time;
            Logger.LogInfo("----------------------------------------------");
            if (VRManager.isVROn && VRControllersManager.Instance.isLeftHanded)
            {
                Logger.LogInfo("LeftHandUpdateThrowStrength");
                EnqueuePlay("LeftHandUpdateThrowStrength", __instance.currentThrowStrength01);
            }
            else
            {
                Logger.LogInfo("RightHandUpdateThrowStrength");
                EnqueuePlay("RightHandUpdateThrowStrength", __instance.currentThrowStrength01);
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(FishFight), "OnStart")]
        private static void FishFight_OnStart_Postfix(FishFight __instance)
        {
            Logger.LogInfo("----------------------------------------------");
            Logger.LogInfo("TakeTheBite");
            _TrueGear.Play("TakeTheBite");
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Bait), "HitWater")]
        private static void Bait_HitWater_Postfix(Bait __instance)
        {
            Logger.LogInfo("----------------------------------------------");
            if (VRManager.isVROn && VRControllersManager.Instance.isLeftHanded)
            {
                Logger.LogInfo("LeftHandBaitHitWater");
                _TrueGear.Play("LeftHandBaitHitWater");
            }
            else
            {
                Logger.LogInfo("RightHandBaitHitWater");
                _TrueGear.Play("RightHandBaitHitWater");
            }
        }


        [HarmonyPrefix, HarmonyPatch(typeof(FishingReel), "RotateLineGuard")]
        private static void FishingReel_RotateLineGuard_Prefix(FishingReel __instance, float speed)
        {
            if (speed < 0f && __instance.fishingHands.fishingLine.isMaxLength())
            {
                return;
            }
            if (speed < 0f && !__instance.fishingHands.fishingLine.CanReelOut())
            {
                return;
            }
            float dur = 0.21f / speed;
            if (speed > 2f)
            {
                dur = 0.08f / (speed - 2f);
            }
            if (Time.time - rotateLineGuardTime < 0.21f / speed)
            {
                return;
            }
            rotateLineGuardTime = Time.time;
            Logger.LogInfo("----------------------------------------------");
            float power = Math.Abs(speed);
            if (power > 2f)
            {
                power = 2f;
            }
            if (VRManager.isVROn && VRControllersManager.Instance.isLeftHanded)
            {
                Logger.LogInfo("RightHandRotateLineGuard");
                EnqueuePlay("RightHandRotateLineGuard", power);
            }
            else
            {
                Logger.LogInfo("LeftHandRotateLineGuard");
                EnqueuePlay("LeftHandRotateLineGuard", power);
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(FishingLine), "UpdateTension")]
        private static void FishingLine_UpdateTension_Postfix(FishingLine __instance)
        {
            if (__instance.currentTension > 0f)
            {
                if (Time.time - updateTensionTime < 0.07f / __instance.currentTension)
                {
                    return;
                }
                updateTensionTime = Time.time;
                Logger.LogInfo("----------------------------------------------");
                float power = __instance.currentTension;
                if (power < 0.1f)
                {
                    power = 0.1f;
                }
                if (VRManager.isVROn && VRControllersManager.Instance.isLeftHanded)
                {
                    Logger.LogInfo("LeftHandTension");
                    EnqueuePlay("LeftHandTension", power);
                }
                else
                {
                    Logger.LogInfo("RightHandTension");
                    EnqueuePlay("RightHandTension", power);
                }
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(FishingPlayer), "LineBreak", new Type[] { typeof(string), typeof(float) })]
        private static void FishingPlayer_LineBreak_Prefix(FishingPlayer __instance)
        {
            if (__instance.gameController.fishingPlayer.currentHands.fishingNet.gameObject.activeInHierarchy)
            {
                return;
            }
            if (__instance.currentState == FishingPlayer.PlayerState.WATCH_FISH || (__instance.fish && __instance.fish.isWatchingFish))
            {
                return;
            }
            if (__instance.fish && __instance.fish.transform.parent == null)
            {
                return;
            }
            if (__instance.junk && __instance.junk.transform.parent == null)
            {
                return;
            }
            Logger.LogInfo("----------------------------------------------");
            Logger.LogInfo("LineBreak");
            _TrueGear.Play("LineBreak");
        }

        [HarmonyPrefix, HarmonyPatch(typeof(FishingPlayer), "WatchFishDecision")]
        private static void FishingPlayer_WatchFishDecision_Prefix(FishingPlayer __instance, int decision)
        {
            if (decision == 5)
            {
                Logger.LogInfo("----------------------------------------------");
                Logger.LogInfo("SaveFish");
                _TrueGear.Play("SaveFish");
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(RodStand), "PutRod")]
        private static void RodStand_PutRod_Postfix(RodStand __instance, bool __result)
        {
            Logger.LogInfo("----------------------------------------------");
            if (VRManager.isVROn && VRControllersManager.Instance.isLeftHanded)
            {
                Logger.LogInfo("LeftHandPutRod");
                _TrueGear.Play("LeftHandPutRod");
            }
            else
            {
                Logger.LogInfo("RightHandPutRod");
                _TrueGear.Play("RightHandPutRod");
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(RodStand.RodPlace), "TakeRod")]
        private static void RodPlace_TakeRod_Postfix(RodStand.RodPlace __instance)
        {
            Logger.LogInfo("----------------------------------------------");
            if (VRManager.isVROn && VRControllersManager.Instance.isLeftHanded)
            {
                Logger.LogInfo("LeftHandTakeRod");
                _TrueGear.Play("LeftHandTakeRod");
            }
            else
            {
                Logger.LogInfo("RightHandTakeRod");
                _TrueGear.Play("RightHandTakeRod");
            }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Hole), "SetProgress")]
        private static void Hole_SetProgress_Postfix(Hole __instance, float depth, float thickness)
        {
            if (lastDepth == depth)
            {
                return;
            }
            lastDepth = depth;
            if (Time.time - lastDepthTime < 0.1f)
            {
                return;
            }
            Logger.LogInfo("----------------------------------------------");
            if (VRManager.isVROn && VRControllersManager.Instance.isLeftHanded)
            {
                Logger.LogInfo("LeftHandDrill");
                _TrueGear.Play("LeftHandDrill");
            }
            else
            {
                Logger.LogInfo("RightHandDrill");
                _TrueGear.Play("RightHandDrill");
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(BoatSimulator), "Update")]
        private static void BoatSimulator_Update_Prefix(BoatSimulator __instance)
        {
            if (Time.timeScale == 0f)
            {
                return;
            }
            if (BugReporter.Instance && BugReporter.Instance.isVisible)
            {
                return;
            }
            if (VRManager.IsVROn() && GameController.Instance.IsQuickMenu())
            {
                return;
            }
            if (FisheryEditor.Instance || !__instance.initialized)
            {
                return;
            }
            if (__instance.currentState == BoatSimulator.BoatState.PLAYER_DRIVING)
            {
                if (Time.time - boatTime < 0.1f)
                {
                    return;
                }
                boatTime = Time.time;
                Logger.LogInfo("----------------------------------------------");
                if (__instance.currentSpeedFx > 0.05f)
                {
                    float power = __instance.currentSpeedFx / 0.15f;
                    Logger.LogInfo("BoatMove");
                    EnqueuePlay("BoatMove", power);
                }
                if (__instance.keyPressedA)
                {
                    float power = __instance.currentWheelFactor / 0.25f;
                    Logger.LogInfo("TurnLeft");
                    EnqueuePlay("TurnLeft", power);
                }
                else if (__instance.keyPressedD)
                {
                    float power = __instance.currentWheelFactor / 0.25f;
                    Logger.LogInfo("TurnRight");
                    EnqueuePlay("TurnRight", power);
                }
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(FishingNet), "ShowNet")]
        private static void FishingNet_ShowNet_Prefix(FishingNet __instance)
        {
            Logger.LogInfo("----------------------------------------------");
            if (VRManager.isVROn && VRControllersManager.Instance.isLeftHanded)
            {
                Logger.LogInfo("RightHandShowNet");
                _TrueGear.Play("RightHandShowNet");
            }
            else
            {
                Logger.LogInfo("LeftHandShowNet");
                _TrueGear.Play("LeftHandShowNet");
            }
        }

        [HarmonyPrefix, HarmonyPatch(typeof(FishingNet), "UpdateNetInput")]
        private static void FishingNet_UpdateNetInput_Prefix(FishingNet __instance)
        {
            if (!__instance.canBeUpdated)
            {
                return;
            }
            if (!GameController.Instance.manualFishingNet)
            {
                return;
            }
            float fishCanBePulledTimer1 = __instance.fishCanBePulledTimer;
            if (fishCanBePulledTimer1 > 0f)
            {
                fishCanBePulledTimer1 -= Time.deltaTime;
                if (fishCanBePulledTimer1 < 15f)
                {
                    return;
                }
            }
            if (VRManager.Instance.IsVRFishingNet())
            {
                Vector3 localPosition3 = __instance.transform.localPosition;
                if (lastFishNetLocation != localPosition3)
                {
                    if (Time.time - fishNetMoveTime > 0.1f)
                    {
                        fishNetMoveTime = Time.time;
                        if (VRManager.isVROn && VRControllersManager.Instance.isLeftHanded)
                        {
                            Logger.LogInfo("RightHandFishNetMove");
                            _TrueGear.Play("RightHandFishNetMove");
                        }
                        else
                        {
                            Logger.LogInfo("LeftHandFishNetMove");
                            _TrueGear.Play("LeftHandFishNetMove");
                        }
                    }
                }
                lastFishNetLocation = localPosition3;
            }
            else
            {
                Vector3 localPosition4 = __instance.rigidbodyMount.transform.localPosition;
                if (lastFishNetLocation != localPosition4)
                {
                    if (Time.time - fishNetMoveTime > 0.1f)
                    {
                        fishNetMoveTime = Time.time;

                        Logger.LogInfo("----------------------------------------------");
                        if (VRManager.isVROn && VRControllersManager.Instance.isLeftHanded)
                        {
                            Logger.LogInfo("RightHandFishNetMove");
                            _TrueGear.Play("RightHandFishNetMove");
                        }
                        else
                        {
                            Logger.LogInfo("LeftHandFishNetMove");
                            _TrueGear.Play("LeftHandFishNetMove");
                        }
                    }
                }
                lastFishNetLocation = localPosition4;
            }

        }



    }

    public class EffectQueueRunner : MonoBehaviour
    {
        private Queue<string> effectQueue = new Queue<string>();
        private Queue<float> powerQueue = new Queue<float>();
        private float lastSendTime = 0f;
        private const float SEND_INTERVAL = 0.002f;

        public void Enqueue(string effect, float power)
        {
            effectQueue.Enqueue(effect);
            powerQueue.Enqueue(power);
        }

        private void Update()
        {
            if (effectQueue.Count == 0) return;
            if (Time.time - lastSendTime < SEND_INTERVAL) return;

            string effect = effectQueue.Dequeue();
            float power = powerQueue.Dequeue();
            Plugin._TrueGear.PlayPower(effect, power);
            lastSendTime = Time.time;
        }
    }

}
