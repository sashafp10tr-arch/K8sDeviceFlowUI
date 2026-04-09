using System;
using System.Collections.Generic;
using K8sDeviceFlowUI.Models;
using K8sDeviceFlowUI.Services;
using Xunit;

namespace K8sDeviceFlowUI.Tests;

public class KubernetesServiceTests
{
    [Fact]
    public void MapPodInfo_UsesWaitingReasonAndRestartMetadata_ForCrashLoopingPods()
    {
        var restartTime = DateTime.UtcNow.AddSeconds(-76);
        var pod = new KubernetesService.PodDto
        {
            Metadata = new KubernetesService.PodMetadataDto
            {
                Name = "isales-kafka-test-5d988b76b-pjfqc",
                Namespace = "default"
            },
            Spec = new KubernetesService.PodSpecDto
            {
                NodeName = "aks-node-01",
                Containers = new List<KubernetesService.PodContainerDto>
                {
                    new() { Name = "app" },
                    new() { Name = "sidecar" }
                }
            },
            Status = new KubernetesService.PodStatusDto
            {
                Phase = "Running",
                StartTime = DateTime.UtcNow.AddMinutes(-75),
                ContainerStatuses = new List<KubernetesService.ContainerStatusDto>
                {
                    new()
                    {
                        Ready = false,
                        RestartCount = 19,
                        State = new KubernetesService.ContainerStateDto
                        {
                            Waiting = new KubernetesService.ContainerWaitingStateDto
                            {
                                Reason = "CrashLoopBackOff"
                            }
                        },
                        LastState = new KubernetesService.ContainerStateDto
                        {
                            Terminated = new KubernetesService.ContainerTerminatedStateDto
                            {
                                Reason = "Error",
                                FinishedAt = restartTime
                            }
                        }
                    },
                    new()
                    {
                        Ready = true,
                        RestartCount = 0
                    }
                }
            }
        };

        var result = KubernetesService.MapPodInfo(pod);

        Assert.Equal("isales-kafka-test-5d988b76b-pjfqc", result.Name);
        Assert.Equal("CrashLoopBackOff", result.Status);
        Assert.True(result.IsCrashLoopBackOff);
        Assert.True(result.HasWarningState);
        Assert.Equal(1, result.ReadyContainers);
        Assert.Equal(2, result.TotalContainers);
        Assert.Equal("1/2", result.ReadySummary);
        Assert.Equal(19, result.RestartCount);
        Assert.Equal(restartTime, result.LastRestartTime);
        Assert.StartsWith("19 (", result.RestartSummary);
    }

    [Fact]
    public void MapPodInfo_FallsBackToPhase_WhenNoContainerReasonExists()
    {
        var pod = new KubernetesService.PodDto
        {
            Metadata = new KubernetesService.PodMetadataDto
            {
                Name = "echoapp-azure-864c5ffcb8-xqsvs"
            },
            Spec = new KubernetesService.PodSpecDto
            {
                Containers = new List<KubernetesService.PodContainerDto>
                {
                    new() { Name = "app" },
                    new() { Name = "sidecar" }
                }
            },
            Status = new KubernetesService.PodStatusDto
            {
                Phase = "Running",
                StartTime = DateTime.UtcNow.AddDays(-49),
                ContainerStatuses = new List<KubernetesService.ContainerStatusDto>
                {
                    new() { Ready = true, RestartCount = 0 },
                    new() { Ready = true, RestartCount = 0 }
                }
            }
        };

        var result = KubernetesService.MapPodInfo(pod);

        Assert.Equal("Running", result.Status);
        Assert.False(result.IsCrashLoopBackOff);
        Assert.Equal("2/2", result.ReadySummary);
        Assert.Equal("0", result.RestartSummary);
        Assert.False(result.HasWarningState);
    }

    [Fact]
    public void PodInfo_FormatRelativeTime_ProducesCompactKubectlLikeAgeStrings()
    {
        var ninetyMinutesAgo = DateTime.UtcNow.AddMinutes(-90);

        var formatted = PodInfo.FormatRelativeTime(ninetyMinutesAgo);

        Assert.Equal("1h 30m", formatted);
    }
}