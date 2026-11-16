using Multiscreen.Util;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using Logger = Multiscreen.Util.Logger;

namespace Multiscreen.Settings;

[Serializable]
public class ModSettings
{
    [XmlIgnore]
    private static string settingsFilePath;

    public int Version = 2;
    public int LastRun = -1;
    public bool UpdatePrompted = false;

    //V1.x Settings
    public bool FocusManager = true;

    //V2.x Settings 
    public List<DisplaySettings> Displays = [];
    public bool SaveWindowsOnExit = true;
    public bool RestoreWindowsOnLoad = true;
    public List<WindowSettings> Windows = [];

    public LogLevel DebugLogging = LogLevel.Info;

    public static ModSettings Load(string modDirectory)
    {
        settingsFilePath = Path.Combine(modDirectory, "Settings.xml");
        ModSettings settings = new();
        //settings.Windows = [];

        if (!File.Exists(settingsFilePath))
        {
            Logger.Log($"Settings file not found at {settingsFilePath}. Creating new settings.");
            settings.Save();
            return settings;
        }

        try
        {
            using (var stream = new FileStream(settingsFilePath, FileMode.OpenOrCreate))
            {
                Logger.Log($"Reading settings file {settingsFilePath}.");
                var serializer = new XmlSerializer(typeof(ModSettings));

                var loadedSettings = (ModSettings)serializer.Deserialize(stream);
                //loadedSettings.Windows ??= [];

                return loadedSettings;
            }
        }
        catch (Exception ex)
        {
            Logger.Log($"Error reading settings file: {ex.Message}. Creating new settings.");
            settings.Save();
            return settings;
        }
    }

    public void Save()
    {
        //if (gameDisplay == secondDisplay)
        //{
        //    secondDisplay = -1;
        //}

        //secondDisplayScale = Mathf.Clamp(secondDisplayScale, 0.2f, 2f);

        //Todo: add validation code for displays

        XmlSerializer serializer = new XmlSerializer(typeof(ModSettings));

        using (StreamWriter writer = new StreamWriter(settingsFilePath))
        {
            serializer.Serialize(writer, this);
        }
    }
}