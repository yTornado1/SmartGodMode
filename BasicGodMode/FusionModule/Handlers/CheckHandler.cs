using BasicGodMode.FusionModule.Serializables;
using LabFusion.Network;
using LabFusion.SDK.Modules;
using MelonLoader;

namespace BasicGodMode.FusionModule.Handlers;

public class CheckHandler : ModuleMessageHandler
{
    protected override void OnHandleMessage(ReceivedMessage received)
    {
        var data = received.ReadData<CheckSerializable>();
        
        var isResponse = data.IsResponse;
        var godModeEnabled = data.GodModeEnabled;
        var senderId = data.SenderId;
        var senderName = data.SenderName;
        
        //MelonLogger.Msg($"Received {isResponse}, {godModeEnabled}");

        if (!isResponse)
        {
            SmartGodModeFusionModule.ReplyGodMode(senderId);
        }
        else
        {
            var onOffString = godModeEnabled ? "enabled" : "disabled";
            
            Core.Notification($"{senderName} has god mode {onOffString}", "Smart God Mode", 2f);
        }
    }
}