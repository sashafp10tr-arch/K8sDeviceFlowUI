using System.Collections.Generic;
using K8sDeviceFlowUI.Models;

namespace K8sDeviceFlowUI.Services;

public interface IStatusMessageParser
{
    IReadOnlyList<StatusMessagePart> Parse(string message);
}