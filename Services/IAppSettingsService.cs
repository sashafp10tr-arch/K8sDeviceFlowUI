using K8sDeviceFlowUI.Models;

namespace K8sDeviceFlowUI.Services;

public interface IAppSettingsService
{
    AppSettingsState Load();
    void Save(AppSettingsState state);
}