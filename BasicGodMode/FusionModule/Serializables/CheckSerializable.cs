using LabFusion.Network.Serialization;

namespace BasicGodMode.FusionModule.Serializables;

public class CheckSerializable : INetSerializable
{
    public bool IsResponse;
    public bool GodModeEnabled;
    public byte SenderId;
    public string SenderName;

    public void Serialize(INetSerializer serializer)
    {
        serializer.SerializeValue(ref IsResponse);
        serializer.SerializeValue(ref GodModeEnabled);
        serializer.SerializeValue(ref SenderId);
        serializer.SerializeValue(ref SenderName);
    }
}