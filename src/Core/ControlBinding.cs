using System;
using BepInEx.Configuration;
using Rewired;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>
    /// A key of the keyboard, or a button or a hat switch of a joystick (CORE-38).
    /// The settings of BepInEx accept keyboard keys only. Thus we save the control as text and draw our own button in the settings window.
    /// </summary>
    internal sealed class ControlBinding
    {
        private const char Separator = '|';
        private const string KeyboardName = "Keyboard";
        private const string NotSet = "Not set", Waiting = "Press a key or a button... (Esc: cancel)", Clear = "Clear";

        private static ControlBinding waiting;

        private readonly ConfigEntry<string> setting;
        private KeyCode key;
        private string joystick; // Name of the device, or null
        private int button;
        private string label;

        /// <summary>True while the pilot sets a control. Then the controls do nothing else.</summary>
        internal static bool IsWaiting => waiting != null;

        internal ControlBinding(ConfigFile config, string section, string name)
        {
            setting = config.Bind(section, name, "", new ConfigDescription("Click the button, then press a key, a joystick button or a hat switch.", null,
                new ConfigurationManagerAttributes { CustomDrawer = Draw, HideDefaultButton = true }));
            setting.SettingChanged += (sender, args) => Read();
            Read();
        }

        internal bool IsPressed
        {
            get
            {
                if (key != KeyCode.None) return ReInput.controllers.Keyboard.GetKeyDown(key);
                if (joystick == null) return false;
                foreach (Joystick device in ReInput.controllers.Joysticks)
                    if (device.hardwareName == joystick && device.GetButtonDownById(button)) return true;
                return false;
            }
        }

        // Text: "Keyboard|UpArrow", or "device|button number|button name"
        private void Read()
        {
            key = KeyCode.None;
            joystick = null;
            label = NotSet;
            string[] parts = setting.Value.Split(Separator);
            if (parts.Length == 2 && parts[0] == KeyboardName && Enum.TryParse(parts[1], out key)) label = parts[1];
            else if (parts.Length == 3 && int.TryParse(parts[1], out button))
            {
                joystick = parts[0];
                label = $"{parts[2]} ({joystick})";
            }
        }

        /// <summary>Call this in each frame. It waits for the control that the pilot presses.</summary>
        internal static void WaitForControl()
        {
            if (waiting == null) return;
            ControllerPollingInfo pressedKey = ReInput.controllers.polling.PollControllerForFirstButtonDown(ControllerType.Keyboard, 0);
            if (pressedKey.success)
            {
                if (pressedKey.keyboardKey != KeyCode.Escape) waiting.setting.Value = KeyboardName + Separator + pressedKey.keyboardKey;
                waiting = null;
                return;
            }
            ControllerPollingInfo pressed = ReInput.controllers.polling.PollAllControllersOfTypeForFirstButtonDown(ControllerType.Joystick);
            if (!pressed.success) return;
            waiting.setting.Value = string.Join(Separator.ToString(), pressed.controller.hardwareName, pressed.elementIdentifierId, pressed.elementIdentifierName);
            waiting = null;
        }

        private void Draw(ConfigEntryBase entry)
        {
            if (GUILayout.Button(waiting == this ? Waiting : label, GUILayout.ExpandWidth(true))) waiting = waiting == this ? null : this;
            if (GUILayout.Button(Clear, GUILayout.ExpandWidth(false))) setting.Value = "";
        }
    }

    /// <summary>The settings window (ConfigurationManager) finds this class by its name and reads these fields.</summary>
    internal sealed class ConfigurationManagerAttributes
    {
        public Action<ConfigEntryBase> CustomDrawer;
        public bool? HideDefaultButton;
    }
}