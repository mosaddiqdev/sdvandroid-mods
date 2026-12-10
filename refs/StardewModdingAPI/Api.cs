// Compile-time reference only: signatures of the SMAPI members these mods use.
// At runtime the real SMAPI assembly on the phone is used, so these bodies never run.
// Copied from SMAPI (https://github.com/Pathoschild/SMAPI, LGPL-3.0). Add members here as mods need them.
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI.Events;

namespace StardewModdingAPI
{
    public abstract class Mod
    {
        public IModHelper Helper { get; internal set; } = null!;
        public IMonitor Monitor { get; internal set; } = null!;
        public IManifest ModManifest { get; internal set; } = null!;
        public abstract void Entry(IModHelper helper);
    }

    public interface IModLinked { string ModID { get; } }

    public interface IModHelper
    {
        IModEvents Events { get; }
        IGameContentHelper GameContent { get; }
        IInputHelper Input { get; }
        IModRegistry ModRegistry { get; }
        IDataHelper Data { get; }
        string DirectoryPath { get; }
        TConfig ReadConfig<TConfig>() where TConfig : class, new();
        void WriteConfig<TConfig>(TConfig config) where TConfig : class, new();
    }

    public interface IDataHelper
    {
        TModel? ReadGlobalData<TModel>(string key) where TModel : class;
        void WriteGlobalData<TModel>(string key, TModel? data) where TModel : class;
        TModel? ReadSaveData<TModel>(string key) where TModel : class;
        void WriteSaveData<TModel>(string key, TModel? data) where TModel : class;
        TModel? ReadJsonFile<TModel>(string path) where TModel : class;
        void WriteJsonFile<TModel>(string path, TModel? data) where TModel : class;
    }

    public interface IGameContentHelper : IModLinked
    {
        bool InvalidateCache(string assetName);
        bool InvalidateCache(Func<IAssetInfo, bool> predicate);
    }

    public interface IAssetName
    {
        string Name { get; }
        bool IsEquivalentTo(string? assetName, bool useBaseName = false);
    }

    public interface IAssetInfo
    {
        IAssetName NameWithoutLocale { get; }
        Type DataType { get; }
    }

    public interface IAssetData<TValue> : IAssetInfo where TValue : notnull
    {
        TValue Data { get; }
    }

    public interface IAssetData : IAssetData<object>
    {
        IAssetDataForDictionary<TKey, TValue> AsDictionary<TKey, TValue>();
        IAssetDataForImage AsImage();
    }

    public interface IAssetDataForImage : IAssetData<Texture2D>
    {
    }

    public interface IAssetDataForDictionary<TKey, TValue> : IAssetData<System.Collections.Generic.IDictionary<TKey, TValue>>
    {
    }

    public interface IModRegistry : IModLinked
    {
        TInterface? GetApi<TInterface>(string uniqueID) where TInterface : class;
        bool IsLoaded(string uniqueID);
    }

    public interface IInputHelper : IModLinked
    {
        bool IsDown(SButton button);
        ICursorPosition GetCursorPosition();
        bool IsSuppressed(SButton button);
        void Suppress(SButton button);
    }

    public interface ICursorPosition { Vector2 ScreenPixels { get; } Vector2 Tile { get; } }

    public interface IMonitor
    {
        void Log(string message, LogLevel level = LogLevel.Trace);
        void LogOnce(string message, LogLevel level = LogLevel.Trace);
    }

    public enum LogLevel { Trace, Debug, Info, Warn, Error, Alert }

    public static class Context
    {
        public static bool IsPlayerFree => throw null!;
        public static bool IsWorldReady => throw null!;
        public static bool IsMultiplayer => throw null!;
    }
}

namespace StardewModdingAPI.Events
{
    public enum AssetEditPriority
    {
        Early = -1000,
        Default = 0,
        Late = 1000
    }

    public enum AssetLoadPriority
    {
        Low = -1000,
        Medium = 0,
        High = 1000,
        Exclusive = 9999
    }

    public class AssetRequestedEventArgs : EventArgs
    {
        public void LoadFrom(Func<object> load, AssetLoadPriority priority, string? onBehalfOf = null) { }
        public IAssetName NameWithoutLocale => null!;
        public Type DataType => null!;
        public void Edit(Action<IAssetData> apply, AssetEditPriority priority = AssetEditPriority.Default, string? onBehalfOf = null) { }
    }

    public interface IContentEvents
    {
        event EventHandler<AssetRequestedEventArgs> AssetRequested;
    }

    public interface IModEvents
    {
        IContentEvents Content { get; }
        IDisplayEvents Display { get; }
        IGameLoopEvents GameLoop { get; }
        IInputEvents Input { get; }
        IPlayerEvents Player { get; }
    }

    public interface IDisplayEvents
    {
        event EventHandler<RenderedActiveMenuEventArgs> RenderedActiveMenu;
        event EventHandler<RenderedHudEventArgs> RenderedHud;
        event EventHandler<RenderedWorldEventArgs> RenderedWorld;
        event EventHandler<MenuChangedEventArgs> MenuChanged;
    }

    public interface IGameLoopEvents
    {
        event EventHandler<GameLaunchedEventArgs> GameLaunched;
        event EventHandler<DayStartedEventArgs> DayStarted;
        event EventHandler<UpdateTickingEventArgs> UpdateTicking;
        event EventHandler<UpdateTickedEventArgs> UpdateTicked;
        event EventHandler<ReturnedToTitleEventArgs> ReturnedToTitle;
        event EventHandler<SavingEventArgs> Saving;
        event EventHandler<DayEndingEventArgs> DayEnding;
        event EventHandler<SaveLoadedEventArgs> SaveLoaded;
    }

    public interface IPlayerEvents { event EventHandler<WarpedEventArgs> Warped; }

    public class WarpedEventArgs : EventArgs
    {
        public StardewValley.Farmer Player => throw null!;
        public StardewValley.GameLocation OldLocation => throw null!;
        public StardewValley.GameLocation NewLocation => throw null!;
        public bool IsLocalPlayer => throw null!;
    }

    public interface IInputEvents { event EventHandler<ButtonPressedEventArgs> ButtonPressed; }

    public enum EventPriority { Low = -1000, Normal = 0, High = 1000 }

    [AttributeUsage(AttributeTargets.Method)]
    public class EventPriorityAttribute : Attribute
    {
        public EventPriorityAttribute(EventPriority priority) { }
    }

    public class ButtonPressedEventArgs : EventArgs
    {
        public SButton Button => throw null!;
        public ICursorPosition Cursor => throw null!;
    }

    public class RenderedActiveMenuEventArgs : EventArgs { public SpriteBatch SpriteBatch => throw null!; }
    public class RenderedWorldEventArgs : EventArgs { public SpriteBatch SpriteBatch => throw null!; }
    public class RenderedHudEventArgs : EventArgs { public SpriteBatch SpriteBatch => throw null!; }
    public class MenuChangedEventArgs : EventArgs
    {
        public StardewValley.Menus.IClickableMenu? OldMenu => throw null!;
        public StardewValley.Menus.IClickableMenu? NewMenu => throw null!;
    }
    public class DayStartedEventArgs : EventArgs { }
    public class GameLaunchedEventArgs : EventArgs { }
    public class UpdateTickingEventArgs : EventArgs { }
    public class UpdateTickedEventArgs : EventArgs { }
    public class SavingEventArgs : EventArgs { }
    public class DayEndingEventArgs : EventArgs { }
    public class SaveLoadedEventArgs : EventArgs { }
    public class ReturnedToTitleEventArgs : EventArgs { }
}
