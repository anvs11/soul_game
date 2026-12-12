using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Input
{
    // Keep a reference to the same action asset as the player without spawning a combat actor at Home.
    public sealed class ShelterBindings : ScriptableObject
    {
        public InputActionAsset actions;
    }
}
