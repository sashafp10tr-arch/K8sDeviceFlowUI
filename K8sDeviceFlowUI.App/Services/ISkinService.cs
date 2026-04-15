namespace K8sDeviceFlowUI.Services;

public interface ISkinService
{
    string CurrentSkinPath { get; }
    void ApplySkin(string skinPath);
}