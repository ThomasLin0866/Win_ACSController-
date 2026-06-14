using EasyMotion.Models;
using Newtonsoft.Json;
using System;
using System.IO;

namespace EasyMotion.Services
{
    public class EasyMotionSettingsService
    {
        private readonly string _settingsPath;

        public EasyMotionSettingsService()
        {
            string appFolder = AppDomain.CurrentDomain.BaseDirectory;
            _settingsPath = Path.Combine(appFolder, "EasyMotionSettings.json");
        }

        public EasyMotionSettings Load()
        {
            try
            {
                if (!File.Exists(_settingsPath))
                    return CreateDefault();

                string json = File.ReadAllText(_settingsPath);
                var settings = JsonConvert.DeserializeObject<EasyMotionSettings>(json);

                return settings ?? CreateDefault();
            }
            catch
            {
                return CreateDefault();
            }
        }

        public void Save(EasyMotionSettings settings)
        {
            if (settings == null)
                return;

            string json = JsonConvert.SerializeObject(settings, Formatting.Indented);
            File.WriteAllText(_settingsPath, json);
        }

        private EasyMotionSettings CreateDefault()
        {
            return new EasyMotionSettings
            {
                IP = "10.0.0.100",
                Port = 701,
                SelectedMotionType = Win_ACSController_472.Model.MotionTypeEnum.Step,
                Step01 = 10.0,
                Step23 = 1.0,
                Vel01 = 10.0,
                Vel23 = 1.0
            };
        }
    }
}