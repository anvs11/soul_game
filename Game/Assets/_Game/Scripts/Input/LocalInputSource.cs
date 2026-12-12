using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Input
{
    [DisallowMultipleComponent]
    public sealed class LocalInputSource : MonoBehaviour, IPlayerInputSource
    {
        [SerializeField] private InputActionAsset actions;
        private InputActionAsset ownedActions;
        private InputActionMap map;
        private InputAction move, attack, switchWeapon, interact, pause, dodge, npc, backpack;
        private bool npcEnabled, visitingNpc, npcDialog;
        private bool backpackShortcut;
        private Func<bool> atNpcPassage;
        private int sampledFrame = -1;
        private int inputResetFrame = -1;
        private PlayerCommand command;
        private bool focused = true;
        private bool suspended;
        private bool tabHeld;

        private void OnEnable()
        {
            if (actions == null)
            {
                Debug.LogError("LocalInputSource requires Player.inputactions.", this);
                enabled = false;
                return;
            }
            ownedActions = Instantiate(actions);
            ownedActions.devices = actions.devices;
            map = ownedActions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            attack = map.FindAction("Attack", true);
            switchWeapon = map.FindAction("SwitchWeapon", true);
            interact = map.FindAction("Interact", true);
            pause = map.FindAction("Pause", true);
            dodge = map.FindAction("Dodge");
            npc = map.FindAction("NpcInteraction");
            backpack = map.FindAction("Backpack");
            sampledFrame = -1;
            RefreshEnabled();
        }

        // Configure while disabled, so every player owns an independent action instance.
        public void Configure(InputActionAsset asset)
        {
            if (isActiveAndEnabled) throw new InvalidOperationException("Disable input before configuring it.");
            actions = asset;
        }

        public PlayerCommand ReadCommand()
        {
            if (!isActiveAndEnabled || map == null || !map.enabled) return default;
            if (sampledFrame == Time.frameCount) return command;
            sampledFrame = Time.frameCount;
            bool passage = npcEnabled && atNpcPassage?.Invoke() == true;
            // Read the physical shortcut here as well as the configured action. UI focus
            // and another bound device must not hide a keyboard press.
            bool tabDown = Keyboard.current?.tabKey.isPressed == true;
            bool tabPressed = !tabHeld && (tabDown || Keyboard.current?.tabKey.wasPressedThisFrame == true);
            tabHeld = tabDown;
            bool openBackpack = (npcEnabled || backpackShortcut) && sampledFrame != inputResetFrame &&
                backpack?.WasPressedThisFrame() == true;
            bool npcPressed = npcEnabled && !openBackpack && sampledFrame != inputResetFrame &&
                (tabPressed || npc?.WasPressedThisFrame() == true || (passage && attack.WasPressedThisFrame()));
            #if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (tabPressed || npcPressed)
                Debug.Log($"CITY input frame={sampledFrame} map={map.name} focus={focused} Tab={tabPressed} npc={npcEnabled} visit={visitingNpc} dialog={npcDialog} passage={passage} sent={npcPressed}");
#endif
            bool canAttack = !visitingNpc && !npcDialog && !npcPressed && !passage && !openBackpack;
            command = new PlayerCommand(npcDialog ? Vector2.zero : move.ReadValue<Vector2>(), canAttack && attack.IsPressed(),
                !npcDialog && !npcPressed && !openBackpack && switchWeapon.WasPressedThisFrame(),
                !npcPressed && !openBackpack && interact.WasPressedThisFrame(),
                pause.WasPressedThisFrame(), canAttack && sampledFrame != inputResetFrame && dodge != null && dodge.WasPressedThisFrame(),
                npcPressed, openBackpack);
            return command;
        }

        internal void SetNpcContext(bool enabled, bool visiting, bool dialog)
        {
            npcEnabled = enabled;
            visitingNpc = visiting;
            npcDialog = dialog;
        }

        internal void SetNpcPassage(Func<bool> predicate) => atNpcPassage = predicate;

        internal void SetBackpackShortcut(bool enabled) => backpackShortcut = enabled;

        private void OnApplicationFocus(bool value) { if (focused == value) return; focused = value; RefreshEnabled(); }
        private void OnApplicationPause(bool value) { if (suspended == value) return; suspended = value; RefreshEnabled(); }
        private void RefreshEnabled()
        {
            if (map == null) return;
            map.Disable();
            command = default;
            sampledFrame = -1;
            inputResetFrame = Time.frameCount;
            tabHeld = Keyboard.current?.tabKey.isPressed == true;
            if (focused && !suspended && isActiveAndEnabled) map.Enable();
        }

        private void OnDisable()
        {
            map?.Disable();
            map = null;
            command = default;
            sampledFrame = -1;
            if (ownedActions != null) Destroy(ownedActions);
            ownedActions = null;
        }
    }
}
