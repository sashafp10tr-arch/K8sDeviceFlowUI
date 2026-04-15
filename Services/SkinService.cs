namespace K8sDeviceFlowUI.Services;

public sealed class SkinService : ISkinService
{
    public string CurrentSkinPath => SkinManager.CurrentSkinPath;

    public void ApplySkin(string skinPath)
    {
        SkinManager.ApplySkin(skinPath);
    }
}