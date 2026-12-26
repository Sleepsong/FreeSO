using FSO.Common;
using System;
using System.Collections.Generic;
using System.IO;

namespace FSO.Client
{
    public class GlobalSettings : IniConfig
    {
        public override string HeadingComment => "FreeSO Settings File. Properties are self explanatory.";
        private static GlobalSettings defaultInstance;

        public static GlobalSettings Default
        {
            get
            {
                if (defaultInstance == null)
                {
                    defaultInstance = new GlobalSettings(Path.Combine(FSOEnvironment.UserDir, "config.ini"));
                    if (defaultInstance.DPIScaleFactor > 4 || defaultInstance.DPIScaleFactor == 0)
                        defaultInstance.DPIScaleFactor = 1; //sanity check
                    if (defaultInstance.ChatWindowsOpacity == 0 || defaultInstance.ChatWindowsOpacity > 1)
                        defaultInstance.ChatWindowsOpacity = 1; //sanity check
                    if (defaultInstance.GameEntryUrl == "http://api.freeso.org")
                    {
                        defaultInstance.GameEntryUrl = "https://api.freeso.org";
                        defaultInstance.CitySelectorUrl = "https://api.freeso.org";
                    }

                    if (defaultInstance.ArchiveClientGUID == "")
                    {
                        defaultInstance.ArchiveClientGUID = GenerateGUID();
                    }

                    if (defaultInstance.ArchiveServerGUID == "")
                    {
                        defaultInstance.ArchiveServerGUID = GenerateGUID();
                    }
                }
                return defaultInstance;
            }
        }

        private static string GenerateGUID()
        {
            return Guid.NewGuid().ToString();
        }


        public GlobalSettings(string path) : base(path) { }

        private Dictionary<string, string> _DefaultValues = new Dictionary<string, string>()
        {
            { "ShowHints", "true"},
            { "CurrentLang", "english" },
            { "ClientVersion", "0"},
            { "DebugEnabled", "false"},
            { "ScaleUI", "false"},
            { "CityShadows", "false"},
            { "ShadowQuality", "2048"},
            { "SmoothZoom", "true"},
            { "AntiAlias", "0"},
            { "EdgeScroll", "true"},
            { "ShowFPS", "false"},
            { "FastDepth2D", "true"},
            { "DualScreen", "true"},
            { "DualScreenSwap", "false"},
            { "DualScreenHints", "true"},
            { "Lighting", "true"},
            { "FXVolume", "10"},
            { "MusicVolume", "10"},
            { "VoxVolume", "10"},
            { "AmbienceVolume", "1"},
            { "StartupPath", ""},
            { "DocumentsPath", ""},
            { "Windowed", "true"},
            { "GraphicsWidth", "1024"},
            { "GraphicsHeight", "768"},
            { "LastUser", ""},
            { "SkipIntro", "true"},
            { "DebugHead", "0"},
            { "DebugBody", "0"},
            { "DebugGender", "true"},
            { "DebugSkin", "0"},
            { "LanguageCode", "1"},
            { "SurroundingLotMode", "2" },

            { "UseCustomServer", "true" },
            { "GameEntryUrl", "http://api.freeso.org" },
            { "CitySelectorUrl", "http://api.freeso.org" },

            { "TargetRefreshRate", "60" },

            { "TTSMode", "1" }, //disable/allow/force
            { "CompatState", "-1" },

            { "TS1HybridPath", "D:/Games/The Sims/" },
            { "TS1HybridEnable", "false" },
            { "TS1IsSteamInstall", "false" },
            { "TS1InstallationConfigured", "false" },

            { "Shadows3D", "false" },
            { "CitySkybox", "true" },

            { "LightingMode", "-1" },
            { "Weather", "true" },
            { "DirectionalLight3D", "true" },
            { "DPIScaleFactor", "1" },
            { "TexCompression", "0" },

            { "ChatColor", "0" }, //uint packed color. 0 means choose random
            { "ChatTTSPitch", "0" }, //-100 to 100
            { "ChatOnlyEmoji", "false" },
            { "ChatShowTimestamp", "false" },
            { "ChatSizeX", "400" },
            { "ChatSizeY", "255" },
            {"ChatLocationX", "20" },
            {"ChatLocationY", "20" },
            {"ChatDeltaScale", "8" },
            { "ChatWindowsOpacity", "0.8" },

            { "ComplexShaders", "false" },
            { "GlobalGraphicsMode", "0" }, //2d, 2d hybrid, 3d
            { "EnableTransitions", "true" },

            { "ArchiveServerGUID", "" },
            { "ArchiveClientGUID", "" },
            { "TS1FreeWill", "true" },

            { "GamePadEnabled", "true" },
            { "GamePadVirtualCursor", "true" }, //left stick drives a stand-in mouse cursor on screens without native pad support
            { "GamePadDeadZone", "0.2" },
            { "GamePadCursorSpeed", "1" },
            { "GamePadSwapConfirmCancel", "false" }, //confirm on B, cancel on A
            { "GamePadGlyphs", "auto" }, //button names in prompts: auto (from the pad's name), xbox or playstation
            { "GamePadInvertZoom", "false" }, //right stick up zooms out instead of in
            { "GamePadDirectControl", "false" }, //live mode starts in direct control (3D camera only) instead of cursor mode
            { "GamePadIgnoreEchoes", "true" }, //ignore keyboard/mouse while the pad is held (Steam Input's desktop layout sends both)
            { "UILayout", "auto" }, //Simitone lot UI: desktop, mobile, or auto (mobile for touch, or when the pad was in use as the lot loaded)
        };

        public override Dictionary<string, string> DefaultValues
        {
            get { return _DefaultValues; }
            set { _DefaultValues = value; }
        }

        public string CurrentLang { get; set; }
        public string ClientVersion { get; set; }
        public bool CityShadows { get; set; }
        public int ShadowQuality { get; set; }
        public bool SmoothZoom { get; set; }
        public int AntiAlias { get; set; }
        public bool EdgeScroll { get; set; }
        public bool ShowFPS { get; set; }
        /// <summary>Phones: draw the 2D view's depth in one pass where the GPU supports framebuffer fetch.</summary>
        public bool FastDepth2D { get; set; }
        /// <summary>Devices with a second screen (the AYN Thor's bottom screen): the lot's controls go there.</summary>
        public bool DualScreen { get; set; }
        /// <summary>Swap the screens: the game on the other display (the Thor's bottom screen, or a TV or monitor), the controls on this one. Applied at once.</summary>
        public bool DualScreenSwap { get; set; }
        /// <summary>With the lot's controls on a second screen: the controller's button hints still show over the lot. (That screen lists the buttons, so they can be turned off there.)</summary>
        public bool DualScreenHints { get; set; }
        public bool Lighting { get; set; }
        public byte FXVolume { get; set; }
        public byte MusicVolume { get; set; }
        public byte VoxVolume { get; set; }
        public byte AmbienceVolume { get; set; }
        public string StartupPath { get; set; }
        public string DocumentsPath { get; set; }
        public bool Windowed { get; set; }
        public int GraphicsWidth { get; set; }
        public int GraphicsHeight { get; set; }
        public string LastUser { get; set; }
        public bool SkipIntro { get; set; }
        public ulong DebugHead { get; set; }
        public ulong DebugBody { get; set; }
        public bool DebugGender { get; set; }
        public int DebugSkin { get; set; }
        public byte LanguageCode { get; set; }

        public bool UseCustomServer { get; set; }
        public string GameEntryUrl { get; set; }
        public string CitySelectorUrl { get; set; }

        public int TargetRefreshRate { get; set; }
        public int TTSMode { get; set; } //disable/allow/force
        public int SurroundingLotMode { get; set; }
        public int CompatState { get; set; }

        public string TS1HybridPath { get; set; }
        public bool TS1HybridEnable { get; set; }
        public bool TS1IsSteamInstall { get; set; }
        public bool TS1InstallationConfigured { get; set; }

        public bool Shadows3D { get; set; }
        public bool CitySkybox { get; set; }

        public int LightingMode { get; set; }

        public bool Weather { get; set; }
        public bool DirectionalLight3D { get; set; }
        public float DPIScaleFactor { get; set; }
        public int TexCompression { get; set; } //first bit on/off, second bit is user defined or auto.

        public uint ChatColor { get; set; }
        public int ChatTTSPitch { get; set; }
        public int ChatOnlyEmoji { get; set; }
        public bool ChatShowTimestamp { get; set; }
        public float ChatSizeX { get; set; }
        public float ChatSizeY { get; set; }
        public float ChatLocationX { get; set; }
        public float ChatLocationY { get; set; }
        public int ChatDeltaScale { get; set; }
        public float ChatWindowsOpacity { get; set; }

        public bool ComplexShaders { get; set; }
        public int GlobalGraphicsMode { get; set; }
        public bool EnableTransitions { get; set; }


        public string ArchiveServerGUID { get; set; }
        public string ArchiveClientGUID { get; set; }

        public bool TS1FreeWill { get; set; }

        public bool GamePadEnabled { get; set; }
        public bool GamePadVirtualCursor { get; set; }
        public float GamePadDeadZone { get; set; }
        public float GamePadCursorSpeed { get; set; }
        public bool GamePadSwapConfirmCancel { get; set; }
        public string GamePadGlyphs { get; set; }
        public bool GamePadInvertZoom { get; set; }
        public bool GamePadDirectControl { get; set; }
        public bool GamePadIgnoreEchoes { get; set; }
        public string UILayout { get; set; }

        public static int TARGET_COMPAT_STATE = 2;
    }
}
