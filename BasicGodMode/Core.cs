using System.Text.Json;
using BasicGodMode.FusionModule;
using BoneLib;
using BoneLib.BoneMenu;
using BoneLib.Notifications;
using HarmonyLib;
using Il2CppSLZ.Marrow;
using Il2CppWebSocketSharp;
using LabFusion.Network;
using LabFusion.Player;
using LabFusion.SDK.Gamemodes;
using LabFusion.SDK.Modules;
using LabFusion.Utilities;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(BasicGodMode.Core), "SmartGodMode", "1.2.0", "yTornado")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]
[assembly: MelonAdditionalDependencies("LabFusion")]

namespace BasicGodMode
{
    public class Core : MelonMod
    {
        // pages
        private Page _basicGodModePage;
        private static Page _phrasesPage;
        private static Page _hostsPage;
        private static Page _approvedHostsPage;
        private static Page _levelsPage;
        private static Page _checkGodModePage;

        private static BoolElement _godModeBool;

        private MelonPreferences_Category _smartGodModeCategory;
        private static MelonPreferences_Entry<List<string>> _filterPhrases;
        private static MelonPreferences_Entry<List<string>> _filterHosts;
        private static MelonPreferences_Entry<List<string>> _approvedHosts;
        private static MelonPreferences_Entry<List<string>> _filterLevels;
        private MelonPreferences_Entry<bool> _autoGodModeEntry;
        private MelonPreferences_Entry<bool> _godModeEntry;
        private MelonPreferences_Entry<bool> _fetchListsEntry;

        public static bool IsGodMode;
        private static bool _isAutoGodMode;
        private static bool _fetchLists;
        
        private static int _currentPlayerList;
        private static Gamemode _currentGamemode;
        
        private static readonly HttpClient Client = new();

        private const string ListsRepo = "https://raw.githubusercontent.com/yTornado1/smart-god-mode-lists/main/";

        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("smart god mode initialized :3");
            _smartGodModeCategory = MelonPreferences.CreateCategory("SmartGodModeCategory");
            _godModeEntry = _smartGodModeCategory.CreateEntry("GodMode", true);
            _autoGodModeEntry = _smartGodModeCategory.CreateEntry("AutoGodMode", true);
            _fetchListsEntry = _smartGodModeCategory.CreateEntry("FetchLists", true);
            _filterPhrases = _smartGodModeCategory.CreateEntry(
                "FilterPhrases",
                new List<string>()
            );
            _filterHosts = _smartGodModeCategory.CreateEntry("FilterHosts", new List<string>());
            _approvedHosts = _smartGodModeCategory.CreateEntry("ApprovedHosts", new List<string>());
            _filterLevels = _smartGodModeCategory.CreateEntry("FilterLevels", new List<string>());
            FetchDefaultPhrases();
            
            IsGodMode = _godModeEntry.Value;
            _isAutoGodMode = _autoGodModeEntry.Value;
            _fetchLists = _fetchListsEntry.Value;

            _basicGodModePage = Page.Root.CreatePage("Smart God Mode", Color.red, 8);

            _godModeBool = _basicGodModePage.CreateBool("God Mode", Color.green, _godModeEntry.Value, delegate(bool b)
            {
                IsGodMode = b;
                _godModeEntry.Value = b;

                Notification(IsGodMode ? "God Mode enabled" : "God Mode disabled");
            });

            _basicGodModePage.CreateBool("Auto God Mode", Color.cyan, _autoGodModeEntry.Value, delegate(bool b)
            {
                _isAutoGodMode = b;
                _autoGodModeEntry.Value = b;

                Notification(_isAutoGodMode ? "Auto God Mode enabled" : "Auto God Mode disabled");
            });
            
            _basicGodModePage.CreateBool("Fetch lists", Color.magenta, _fetchListsEntry.Value, delegate(bool b)
            {
                _fetchLists = b;
                _fetchListsEntry.Value = b;

                Notification(_fetchLists ? "Fetch Lists enabled" : "Fetch Lists disabled");
            });

            _phrasesPage = _basicGodModePage.CreatePage("Filter Phrases", Color.red, 8);
            _hostsPage = _basicGodModePage.CreatePage("Filter Hosts", Color.green, 8);
            _approvedHostsPage = _basicGodModePage.CreatePage("Approved Hosts", Color.cyan, 8);
            _levelsPage = _basicGodModePage.CreatePage("Filter Levels", Color.blue, 8);
            _checkGodModePage = _basicGodModePage.CreatePage("Check God Mode", Color.yellow, 8);
            LoadSlots();

            if (FindMelon("LabFusion", "Lakatrazz") != null)
            {
                ModuleManager.RegisterModule<SmartGodModeFusionModule>();
            }
            
            MultiplayerHooking.OnMainSceneInitialized += LobbyInfoChangedProcedure;
            MultiplayerHooking.OnDisconnected += OnDisconnectedProcedure;
            LobbyInfoManager.OnLobbyInfoChanged += LobbyInfoChangedProcedure;
            GamemodeManager.OnGamemodeStarted += OnGamemodeStartedProcedure;
            GamemodeManager.OnGamemodeStopped += OnGamemodeStoppedProcedure;
        }

        private static void ManageSlot(string slotName, string pageName, bool condition, bool saving)
        {
            if (saving)
            {
                if (condition)
                {
                    switch (pageName)
                    {
                        case "phrases":
                            _filterPhrases.Value.Add(slotName);
                            break;
                        case "levels":
                            _filterLevels.Value.Add(slotName);
                            break;
                        case "hosts":
                            _filterHosts.Value.Add(slotName);
                            break;
                        case "approvedHosts":
                            _approvedHosts.Value.Add(slotName);
                            break;
                    }

                    Notification($"Saved \"{slotName}\"");
                }
                else
                {
                    switch (pageName)
                    {
                        case "phrases":
                            _filterPhrases.Value.Remove(slotName);
                            break;
                        case "levels":
                            _filterLevels.Value.Remove(slotName);
                            break;
                        case "hosts":
                            _filterHosts.Value.Remove(slotName);
                            break;
                        case "approvedHosts":
                            _approvedHosts.Value.Remove(slotName);
                            break;
                    }

                    Notification($"Removed \"{slotName}\"");
                }
                
                MelonPreferences.Save();
            }

            if (condition)
            {
                switch (pageName)
                {
                    case "phrases":
                        _phrasesPage.CreateFunction(slotName, Color.white,
                            () => { ManageSlot(slotName, pageName, false, true); });
                        break;
                    case "levels":
                        _levelsPage.CreateFunction(slotName, Color.white,
                            () => { ManageSlot(slotName, pageName, false, true); });
                        break;
                    case "hosts":
                        _hostsPage.CreateFunction(slotName, Color.white,
                            () => { ManageSlot(slotName, pageName, false, true); });
                        break;
                    case "approvedHosts":
                        _approvedHostsPage.CreateFunction(slotName, Color.white,
                            () => { ManageSlot(slotName, pageName, false, true); });
                        break;
                }
            }
            else
            {
                LoadSlots();
            }
        }

        private static void LoadSlots()
        {
            ClearPage(_phrasesPage);
            ClearPage(_levelsPage);
            ClearPage(_hostsPage);
            ClearPage(_approvedHostsPage);
            
            // phrases
            var phrasesStringElement = _phrasesPage.CreateString("Phrase", Color.white, "", null);
            _phrasesPage.CreateFunction("Add Phrase", Color.yellow,
                () => { ManageSlot(phrasesStringElement.Value, "phrases", true, true); });

            // levels
            var levelsStringElement = _levelsPage.CreateString("Level", Color.white, "", null);
            _levelsPage.CreateFunction("Add Level", Color.yellow,
                () => { ManageSlot(levelsStringElement.Value, "levels", true, true); });

            // hosts
            var hostsStringElement = _hostsPage.CreateString("Host", Color.white, "", null);
            _hostsPage.CreateFunction("Add Host", Color.yellow,
                () => { ManageSlot(hostsStringElement.Value, "hosts", true, true); });
            var approvedHostsStringElement = _approvedHostsPage.CreateString("Host", Color.white, "", null);
            _approvedHostsPage.CreateFunction("Add Approved Host", Color.yellow,
                () => { ManageSlot(approvedHostsStringElement.Value, "approvedHosts", true, true); });

            foreach (var slotName in _filterPhrases.Value)
            {
                ManageSlot(slotName, "phrases", true, false);
            }

            foreach (var slotName in _filterHosts.Value)
            {
                ManageSlot(slotName, "hosts", true, false);
            }
            
            foreach (var slotName in _approvedHosts.Value)
            {
                ManageSlot(slotName, "approvedHosts", true, false);
            }

            foreach (var slotName in _filterLevels.Value)
            {
                ManageSlot(slotName, "levels", true, false);
            }
        }

        private static void ClearPage(Page page)
        {
            foreach (var subPage in page.IndexPages)
            {
                subPage.RemoveAll();
            }

            page.RemoveAll();
        }

        public override void OnUpdate()
        {
            if (Player.RightController is not null)
            {
                if (Player.RightController.GetAButton() && Player.RightController.GetBButtonDown())
                {
                    KeybindGodMode();
                }
            }

            if (Input.GetKeyDown(KeyCode.F8))
            {
                KeybindGodMode();
            }
        }

        private static void OnGamemodeStartedProcedure()
        {
            if (!_isAutoGodMode) return;
            if (LobbyInfoManager.LobbyInfo.GamemodeTitle == null) return;
            
            var gmTitle = LobbyInfoManager.LobbyInfo.GamemodeTitle;

            if (gmTitle.IsNullOrEmpty()) return;
            
            IsGodMode = false;
            _godModeBool.Value = false;

            Notification($"God Mode disabled due to Server Gamemode. (\"{gmTitle}\")");
        }

        private static void OnGamemodeStoppedProcedure()
        {
            if (!_isAutoGodMode) return;
            
            ReEnableGodMode();
            CheckAllowed();
        }

        private static void LobbyInfoChangedProcedure()
        {
            MelonLogger.Msg("LobbyInfoChangedProcedure called");
            if (LobbyInfoManager.LobbyInfo.LobbyDescription is null ||
                LobbyInfoManager.LobbyInfo.LobbyName is null ||
                LobbyInfoManager.LobbyInfo.LobbyHostName is null) return;

            var savedPlayerList = _currentPlayerList;
            var savedGamemode = _currentGamemode;
            
            _currentPlayerList = LobbyInfoManager.LobbyInfo.PlayerList.Players.Length;
            _currentGamemode = GamemodeManager.ActiveGamemode;
            
            ClearPage(_checkGodModePage);
            MelonLogger.Msg(PlayerIDManager.PlayerIDs);
            foreach (var plr in PlayerIDManager.PlayerIDs)
            {
                _checkGodModePage.CreateFunction(plr.Metadata.Nickname.GetValue(), Color.white,
                    () => { SmartGodModeFusionModule.AskGodMode(plr.SmallID); });
            }
            
            if (savedPlayerList != _currentPlayerList && IsGodMode)
            {
                return;
            }

            if (savedGamemode != _currentGamemode && IsGodMode)
            {
                return;
            }
            
            MelonLogger.Msg("Checking allowed");
            CheckAllowed();
        }

        private static void OnDisconnectedProcedure()
        {
            ClearPage(_checkGodModePage);
            ReEnableGodMode();
        }

        private static void CheckAllowed()
        {
            if (!_isAutoGodMode) return;
            if (!IsGodMode) return;
            
            //MelonLogger.Msg($"Lobby Gamemode: {LobbyInfoManager.LobbyInfo.GamemodeTitle}");
            //MelonLogger.Msg($"Lobby Gamemode Barcode: {LobbyInfoManager.LobbyInfo.GamemodeBarcode}");
            //MelonLogger.Msg($"Lobby Level: {LobbyInfoManager.LobbyInfo.LevelTitle}");
            //MelonLogger.Msg($"Lobby Host: {LobbyInfoManager.LobbyInfo.LobbyHostName}");
            //MelonLogger.Msg($"Lobby Desc: {LobbyInfoManager.LobbyInfo.LobbyDescription}");
            //MelonLogger.Msg($"Lobby Name: {LobbyInfoManager.LobbyInfo.LobbyName}");

            // checks
            
            foreach (var name in _approvedHosts.Value.Where(name =>
                         LobbyInfoManager.LobbyInfo.LobbyHostName.ToLower().Trim().Equals(name.ToLower()) && IsGodMode))
            {
                Notification($"God Mode not disabled due to Approved Server Host. (\"{name}\")");

                return;
            }

            if (GamemodeManager.IsGamemodeStarted)
            {
                var gmTitle = LobbyInfoManager.LobbyInfo.GamemodeTitle;

                if (!gmTitle.IsNullOrEmpty() || gmTitle.ToLower() != "sandbox")
                {
                    IsGodMode = false;
                    _godModeBool.Value = false;
                    
                    Notification($"God Mode disabled due to Server Gamemode. (\"{gmTitle}\")");
                }
            }
            
            foreach (var phrase in _filterPhrases.Value)
            {
                if ((!LobbyInfoManager.LobbyInfo.LobbyDescription.ToLower().Contains(phrase.ToLower()) || !IsGodMode) &&
                    (!LobbyInfoManager.LobbyInfo.LobbyName.ToLower().Contains(phrase.ToLower()) || !IsGodMode)) continue;

                IsGodMode = false;
                _godModeBool.Value = false;

                Notification($"God Mode disabled due to Server Guidelines. (\"{phrase}\")");

                break;
            }

            foreach (var name in _filterHosts.Value.Where(name =>
                         LobbyInfoManager.LobbyInfo.LobbyHostName.ToLower().Trim().Equals(name.ToLower()) && IsGodMode))
            {
                IsGodMode = false;
                _godModeBool.Value = false;

                Notification($"God Mode disabled due to Server Host. (\"{name}\")");

                break;
            }

            foreach (var level in _filterLevels.Value.Where(name =>
                         LobbyInfoManager.LobbyInfo.LevelTitle.ToLower().Trim().Equals(name.ToLower()) && IsGodMode))
            {
                IsGodMode = false;
                _godModeBool.Value = false;

                Notification($"God Mode disabled due to Current Level. (\"{level}\")");

                break;
            }
        }

        private static void ReEnableGodMode()
        {
            if (!_isAutoGodMode) return;
            if (IsGodMode) return;

            IsGodMode = true;
            _godModeBool.Value = true;

            Notification("God mode re-enabled!");
        }

        private static void KeybindGodMode()
        {
            IsGodMode = !IsGodMode;
            _godModeBool.Value = !_godModeBool.Value;

            Notification(IsGodMode ? "God mode enabled" : "God mode disabled");
        }

        public static void Notification(string message, string title = "Smart God Mode", float duration = 1f)
        {
            Notifier.Send(new Notification
            {
                ShowTitleOnPopup = true,
                Title = title,
                Message = message,
                PopupLength = duration
            });
        }

        private void FetchDefaultPhrases()
        {
            if (!_fetchListsEntry.Value) return;
            
            var file = FetchFile("default-phrases.json");

            var deserializedFile = JsonSerializer.Deserialize<List<string>>(file.Result);

            foreach (var phrase in deserializedFile.Where(
                         phrase => !_filterPhrases.Value.Contains(phrase)))
            {
                _filterPhrases.Value.Add(phrase);
            }
            MelonPreferences.Save();
        }

        private static async Task<string> FetchFile(string fileName)
        {
            try
            {
                var finalPath = ListsRepo + fileName;
            
                var fileContent = Client.GetStringAsync(finalPath);
            
                return await fileContent;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }

    [HarmonyPatch(typeof(Player_Health), "TAKEDAMAGE", typeof(float))] // new[] { typeof(float) }
    public class DamagePatch
    {
        public static bool Prefix()
        {
            return !Core.IsGodMode;
        }
    }
}