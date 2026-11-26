using System.Collections.Generic;
using UnityEngine;

namespace FishingGame
{
    /// <summary>
    /// Keeps track of which menus are open. While any menu is open the mouse
    /// cursor is shown and the player can't move, look around or fish.
    /// Menus call OpenMenu(this) / CloseMenu(this).
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        /// <summary>True while any menu (inventory, shop...) is open.</summary>
        public static bool IsMenuOpen => Instance != null && Instance.openMenus.Count > 0;

        private readonly HashSet<Object> openMenus = new HashSet<Object>();

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            UpdateCursor();
        }

        private void Update()
        {
            // If the cursor got unlocked (e.g. Esc in the editor) and no menu is open,
            // clicking the game view locks it again.
            if (!IsMenuOpen && Cursor.lockState != CursorLockMode.Locked && GameInput.PrimaryPressed)
            {
                UpdateCursor();
            }
        }

        public void OpenMenu(Object menu)
        {
            openMenus.Add(menu);
            UpdateCursor();
        }

        /// <summary>Frame a menu was last closed. Stops the same E press from re-opening it.</summary>
        public static int LastCloseFrame { get; private set; } = -1;

        public void CloseMenu(Object menu)
        {
            if (openMenus.Remove(menu)) LastCloseFrame = Time.frameCount;
            UpdateCursor();
        }

        private void UpdateCursor()
        {
            bool menu = openMenus.Count > 0;
            Cursor.lockState = menu ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = menu;
        }
    }
}
