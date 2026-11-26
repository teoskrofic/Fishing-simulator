using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace FishingGame.EditorTools
{
    /// <summary>
    /// Debug helper: renders the scene from a few fixed angles into Assets/Screenshots
    /// and logs where the player and camera are. Handy when checking the layout.
    /// </summary>
    public static class FishingDebugCapture
    {
        [MenuItem("Fishing/Debug/Capture Overview")]
        public static void CaptureOverview()
        {
            Directory.CreateDirectory("Assets/Screenshots");
            Capture("overview_top", new Vector3(0f, 70f, -45f), Quaternion.Euler(55f, 0f, 0f));
            Capture("overview_shore", new Vector3(0f, 4f, 8f), Quaternion.Euler(8f, 0f, 0f));

            Camera main = Camera.main;
            GameObject player = GameObject.Find("Player");
            Debug.Log($"[Fishing Debug] camera={(main ? main.transform.position.ToString() : "none")} " +
                      $"player={(player ? player.transform.position.ToString() : "none")}");
            AssetDatabase.Refresh();
        }

        /// <summary>Play mode only: rolls a fish exactly like a real bite would and adds it.</summary>
        [MenuItem("Fishing/Debug/Give Random Fish (Play Mode)")]
        public static void GiveRandomFish()
        {
            if (!Application.isPlaying) { Debug.LogWarning("Enter Play Mode first."); return; }
            GameManager gm = GameManager.Instance;
            CaughtFish fish = CatchCalculator.RollCatch(gm.FishDatabase, gm.Rarities, gm.CurrentIsland.islandNumber, 0f);
            Inventory.Instance.Add(fish);
            Debug.Log($"[Fishing Debug] Gave {fish.fish.displayName} {Format.Weight(fish.weight)} {Format.Money(fish.value)}");
        }

        [MenuItem("Fishing/Debug/Toggle Inventory (Play Mode)")]
        public static void ToggleInventory()
        {
            if (!Application.isPlaying) return;
            var ui = Object.FindFirstObjectByType<InventoryUI>();
            if (ui.IsOpen) ui.Close(); else ui.Open();
        }

        /// <summary>Play mode only: stands on the pier end and does a full-power cast (no mouse needed).</summary>
        [MenuItem("Fishing/Debug/Test Cast From Pier (Play Mode)")]
        public static void TestCast()
        {
            if (!Application.isPlaying) return;
            var fishing = Object.FindFirstObjectByType<FishingController>();
            fishing.GetComponent<PlayerController>().Teleport(new Vector3(0f, 1.3f, 31f));
            typeof(FishingController).GetProperty("CastPower").GetSetMethod(true).Invoke(fishing, new object[] { 1f });
            typeof(FishingController).GetMethod("TryCast", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(fishing, null);
            Debug.Log($"[Fishing Debug] After cast: state={fishing.State}");
        }

        [MenuItem("Fishing/Debug/Hook If Biting (Play Mode)")]
        public static void Hook()
        {
            if (!Application.isPlaying) return;
            var fishing = Object.FindFirstObjectByType<FishingController>();
            Debug.Log($"[Fishing Debug] frame={Time.frameCount} time={Time.time:0.00} State before hook: {fishing.State}, bobber at {fishing.BobberTransform.position} active={fishing.BobberTransform.gameObject.activeInHierarchy}");
            if (fishing.State == FishingState.Bite)
                typeof(FishingController).GetMethod("HookFish", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(fishing, null);
            Debug.Log($"[Fishing Debug] State after: {fishing.State}, inventory count {Inventory.Instance.Count}");
        }

        [MenuItem("Fishing/Debug/Win Reel Minigame (Play Mode)")]
        public static void WinMinigame()
        {
            if (!Application.isPlaying) return;
            var mg = Object.FindFirstObjectByType<FishingMinigame>();
            if (!mg.IsRunning) { Debug.Log("[Fishing Debug] Minigame not running."); return; }
            typeof(FishingMinigame).GetField("progress", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(mg, 0.999f);
            Debug.Log("[Fishing Debug] Minigame progress set to 99.9%");
        }

        [MenuItem("Fishing/Debug/Open Market (Play Mode)")]
        public static void OpenMarket()
        {
            if (!Application.isPlaying) return;
            Object.FindFirstObjectByType<MarketManager>().Interact();
        }

        [MenuItem("Fishing/Debug/Market Sell All (Play Mode)")]
        public static void SellAll()
        {
            if (!Application.isPlaying) return;
            int earned = Object.FindFirstObjectByType<MarketManager>().SellAll();
            Debug.Log($"[Fishing Debug] Sold all for {Format.Money(earned)}. Cash now {Format.Money(GameManager.Instance.Cash)}");
        }

        [MenuItem("Fishing/Debug/Give $5000 (Play Mode)")]
        public static void GiveCash()
        {
            if (Application.isPlaying) GameManager.Instance.AddCash(5000);
        }

        [MenuItem("Fishing/Debug/Open Tackle Shop (Play Mode)")]
        public static void OpenShop()
        {
            if (Application.isPlaying) Object.FindFirstObjectByType<ShopManager>().Interact();
        }

        [MenuItem("Fishing/Debug/Buy Bamboo Rod + Worms (Play Mode)")]
        public static void BuyStuff()
        {
            if (!Application.isPlaying) return;
            var shop = Object.FindFirstObjectByType<ShopManager>();
            var eq = PlayerEquipment.Instance;
            bool rod = shop.BuyRod(eq.AllRods[1]);
            bool bait = shop.BuyBait(eq.AllBait[0]);
            Debug.Log($"[Fishing Debug] rod bought={rod} bait bought={bait} equipped={eq.EquippedRod.displayName} luck={eq.RodLuck} bait={eq.GetBaitCount(eq.AllBait[0])} cash={GameManager.Instance.Cash}");
        }

        private static void Capture(string name, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject("DebugCaptureCam");
            var cam = go.AddComponent<Camera>();
            go.transform.SetPositionAndRotation(pos, rot);
            cam.farClipPlane = 600f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes($"Assets/Screenshots/{name}.png", tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
