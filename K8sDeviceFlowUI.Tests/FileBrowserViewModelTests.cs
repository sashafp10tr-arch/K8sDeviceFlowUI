using System.Linq;
using K8sDeviceFlowUI.ViewModels;
using Xunit;

namespace K8sDeviceFlowUI.Tests;

public class FileBrowserViewModelTests
{
    [Fact]
    public void BuildReadEnvironmentCommand_UsesPodEnvironmentCommand()
    {
        var command = FileBrowserViewModel.BuildReadEnvironmentCommand();

        Assert.Equal("env", command);
    }

    [Fact]
    public void BuildReadFileCommand_QuotesPathsWithSpaces()
    {
        var command = FileBrowserViewModel.BuildReadFileCommand("/app/my file.txt");

        Assert.Equal("cat -- \"/app/my file.txt\"", command);
    }

    [Fact]
    public void ParseDirectoryEntries_SkipsDotEntries_AndPreservesSpacedNames()
    {
        const string lsOutput = """
total 12
drwxr-xr-x    1 root root 4096 Apr 14 12:00 .
drwxr-xr-x    1 root root 4096 Apr 14 12:00 ..
-rw-r--r--    1 root root  123 Apr 14 12:01 my file.txt
drwxr-xr-x    2 root root 4096 Apr 14 12:02 logs
""";

        var entries = FileBrowserViewModel.ParseDirectoryEntries(lsOutput, "/app");

        Assert.Equal(2, entries.Count);

        var fileEntry = entries.Single(entry => !entry.IsDirectory);
        Assert.Equal("my file.txt", fileEntry.Name);
        Assert.Equal("/app/my file.txt", fileEntry.FullPath);

        var directoryEntry = entries.Single(entry => entry.IsDirectory);
        Assert.Equal("logs", directoryEntry.Name);
        Assert.Equal("/app/logs", directoryEntry.FullPath);
    }
}