using System.Reflection;
using BasicGodMode.FusionModule.Handlers;
using BasicGodMode.FusionModule.Serializables;
using LabFusion.Network;
using LabFusion.Player;
using LabFusion.SDK.Modules;
using Module = LabFusion.SDK.Modules.Module;

namespace BasicGodMode.FusionModule;

public class SmartGodModeFusionModule : Module
{
    public override string Name => "Smart God Mode Module";

    public override string Author => "yTornado";

    public override Version Version => new(1, 0, 0);

    public override ConsoleColor Color => ConsoleColor.Red;

    protected override void OnModuleRegistered()
    {
        ModuleMessageManager.LoadHandlers(Assembly.GetExecutingAssembly());
    }

    protected override void OnModuleUnregistered()
    {
    }

    public static void AskGodMode(byte targetId)
    {
        var data = new CheckSerializable() { 
            IsResponse = false,
            GodModeEnabled = Core.IsGodMode,
            SenderId = PlayerIDManager.LocalSmallID,
            SenderName = PlayerIDManager.LocalID.Metadata.Nickname.GetValue()
        };
        
        MessageRelay.RelayModule<CheckHandler, CheckSerializable>(data, new MessageRoute(
            targetId,
            NetworkChannel.Reliable
            ));
    }

    public static void ReplyGodMode(byte targetId)
    {
        var data = new CheckSerializable() { 
            IsResponse = true,
            GodModeEnabled = Core.IsGodMode,
            SenderId = PlayerIDManager.LocalSmallID,
            SenderName = PlayerIDManager.LocalID.Metadata.Nickname.GetValue()
        };
        
        MessageRelay.RelayModule<CheckHandler, CheckSerializable>(data, new MessageRoute(
            targetId,
            NetworkChannel.Reliable
        ));
    }
}