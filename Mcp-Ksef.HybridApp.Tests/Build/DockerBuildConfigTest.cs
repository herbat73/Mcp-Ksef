namespace Mcp_Ksef.HybridApp.Tests.Build;

public class DockerBuildConfigTest
{
    private const string Workflow = ".github/workflows/build_and_push_to_dockerhub.yml";

    [Fact]
    public void Dockerfile_ReadsNuGetTokenOnlyFromBuildKitSecret()
    {
        var dockerfile = ReadRepositoryFile("Dockerfile");

        Assert.Contains("--mount=type=secret,id=nuget_token,required=true", dockerfile);
        Assert.DoesNotContain("PAT_TOKEN", dockerfile);
        Assert.DoesNotContain("--password", dockerfile);
    }

    [Theory]
    [InlineData(Workflow)]
    [InlineData("compose_with_build.yaml")]
    [InlineData("Docs/Installation.md")]
    public void DockerBuildCallers_PassNuGetTokenAsSecret(string path)
    {
        var content = ReadRepositoryFile(path);

        Assert.Contains("nuget_token", content);
        Assert.DoesNotContain("--build-arg PAT_TOKEN", content);
        Assert.DoesNotContain("PAT_TOKEN:", content);
    }

    [Fact]
    public void Workflow_FreesDiskSpaceBeforeDockerBuild()
    {
        var workflow = ReadRepositoryFile(Workflow);

        var prune = workflow.IndexOf("docker system prune", StringComparison.Ordinal);
        var build = workflow.IndexOf("docker build ", StringComparison.Ordinal);

        Assert.True(prune >= 0 && prune < build, "Docker resources must be pruned before the image is built.");
    }

    [Theory]
    [InlineData("compose.yaml")]
    [InlineData("compose_with_build.yaml")]
    [InlineData("compose_with_cert.yaml")]
    [InlineData("Docs/RunAsDocker.md")]
    [InlineData("Docs/HowToRun.md")]
    public void DockerExamples_PublishOnLoopbackAndSetApiKey(string path)
    {
        var content = ReadRepositoryFile(path);

        Assert.Contains("127.0.0.1:8080:8080", content);
        Assert.DoesNotMatch(@"(?m)^\s*(- ""?8080:8080|docker run .*-p 8080:8080)", content);
        Assert.Contains("MCP_API_KEY", content);
    }

    private static string ReadRepositoryFile(string path)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "McpKsef.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return File.ReadAllText(Path.Combine(directory.FullName, path));
    }
}
