using System.Collections.Generic;
using System.Linq;
using Modding;
using SFCore;
using SFCore.Generics;
using UnityEngine;

namespace SeparateKingsoul
{
    public class SeparateKingsoulMod : Mod, ILocalSettings<SaveSettings>
    {
        public override string GetVersion() => "1.0.5";

        private static SaveSettings _settings = new();
        private KingsoulCharm _kingsoulCharm;
        private float _soulTimer;

        public void OnLoadLocal(SaveSettings s)
        {
            _settings = s ?? new SaveSettings();
            _soulTimer = 0f;
            if (_kingsoulCharm != null)
            {
                _kingsoulCharm.RestoreState(_settings);
            }
        }

        public SaveSettings OnSaveLocal()
        {
            if (_kingsoulCharm != null)
            {
                _settings = _kingsoulCharm.SaveState();
            }
            return _settings;
        }

        public override void Initialize(Dictionary<string, Dictionary<string, GameObject>> preloadedObjects)
        {
            _kingsoulCharm = new KingsoulCharm();

            On.HeroController.Update += OnHeroUpdate;
            ModHooks.AfterSavegameLoadHook += OnAfterSaveLoad;
            ModHooks.GetPlayerBoolHook += OnGetPlayerBool;
            ModHooks.SetPlayerIntHook += OnSetPlayerInt;
            ModHooks.SetPlayerBoolHook += OnSetPlayerBool;
        }

        private void OnAfterSaveLoad(SaveGameData data)
        {
            SyncUnlockState(PlayerData.instance);
        }

        private void SyncUnlockState(PlayerData pd)
        {
            if (_kingsoulCharm == null || pd == null) return;

            if (pd.royalCharmState == 4 || pd.gotShadeCharm)
            {
                _kingsoulCharm.UnlockCharm();
            }
        }

        private bool OnGetPlayerBool(string name, bool orig)
        {
            if (name == "gotCharm_36" && _kingsoulCharm != null && !_kingsoulCharm.GotCharm)
            {
                SyncUnlockState(PlayerData.instance);
            }
            return orig;
        }

        private int OnSetPlayerInt(string name, int orig)
        {
            if (name == "royalCharmState" && orig == 4 && _kingsoulCharm != null)
            {
                _kingsoulCharm.UnlockCharm();
            }
            return orig;
        }

        private bool OnSetPlayerBool(string name, bool orig)
        {
            if (name == "gotShadeCharm" && orig && _kingsoulCharm != null)
            {
                _kingsoulCharm.UnlockCharm();
            }
            return orig;
        }

        private void OnHeroUpdate(On.HeroController.orig_Update orig, HeroController self)
        {
            orig(self);

            if (_kingsoulCharm == null || !_kingsoulCharm.IsEquipped)
            {
                _soulTimer = 0f;
                return;
            }

            if (GameManager.instance == null || GameManager.instance.isPaused || self == null || self.cState.dead)
                return;

            _soulTimer += Time.deltaTime;
            if (_soulTimer >= 2f)
            {
                _soulTimer -= 2f;
                self.AddMPCharge(4);
            }
        }
    }

    public class SaveSettings
    {
        public bool GotCharm { get; set; }
        public bool IsEquipped { get; set; }
        public bool IsNew { get; set; }
    }

    public class KingsoulCharm : EasyCharm
    {
        protected override int GetCharmCost() => 5;

        protected override string GetName()
        {
            return Language.Language.Get("CHARM_NAME_36_B", "UI");
        }

        protected override string GetDescription()
        {
            return Language.Language.Get("CHARM_DESC_36_B", "UI");
        }

        protected override Sprite GetSpriteInternal()
        {
            var cachedSprite = Resources.FindObjectsOfTypeAll<Sprite>()
                .FirstOrDefault(s => s != null && (
                    s.name == "charm_36_full" ||
                    s.name == "Charm_36_Full" ||
                    s.name == "charm_white_full"));

            if (cachedSprite != null)
                return cachedSprite;

            if (CharmIconList.Instance != null)
                return CharmIconList.Instance.GetSprite(36);

            return null;
        }

        public void UnlockCharm()
        {
            if (!GotCharm)
            {
                GiveCharm();
            }
        }

        public void RestoreState(SaveSettings s)
        {
            if (s.GotCharm)
            {
                GiveCharm();
                if (PlayerData.instance != null)
                {
                    PlayerData.instance.SetBool($"equippedCharm_{Id}", s.IsEquipped);
                    PlayerData.instance.SetBool($"newCharm_{Id}", s.IsNew);
                }
            }
        }

        public SaveSettings SaveState()
        {
            return new SaveSettings
            {
                GotCharm = GotCharm,
                IsEquipped = IsEquipped,
                IsNew = IsNew
            };
        }
    }
}
