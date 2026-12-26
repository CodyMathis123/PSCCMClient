using PSCCMClient.Core;

// Prints an overview of a ConfigMgr client. Read-only.
// Usage: ConsoleApp [computer]
var client = new CCMClient(args.FirstOrDefault());

try
{
    var info = client.Info.GetClientInfo();
    Console.WriteLine($"{info.ComputerName}: client {info.ClientVersion}, site {info.SiteCode}, MP {info.CurrentManagementPoint}");
    foreach (var error in info.Errors)
    {
        Console.WriteLine($"  could not read {error.Key}: {error.Value}");
    }

    foreach (var application in client.Applications.GetApplications())
    {
        Console.WriteLine($"  {application.Name} {application.SoftwareVersion}: {application.InstallState}");
    }

    foreach (var update in client.SoftwareUpdates.GetSoftwareUpdates())
    {
        Console.WriteLine($"  missing update {update.ArticleID}: {update.EvaluationState}");
    }

    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Could not read the client on {client.ComputerName}: {ex.Message}");
    return 1;
}
