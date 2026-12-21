namespace DAKOptimizer.Core;

public enum RiskLevel { Safe, Caution, Danger }
public sealed record SystemSnapshot(string WindowsVersion,string Architecture,string Machine,int LogicalProcessors,double TotalMemoryGb,string PowerPlan,DateTime CollectedAt);
public sealed record TweakDefinition(string Id,string Name,string Description,string Category,RiskLevel Risk,bool Reversible);
public interface ISystemProbe { SystemSnapshot Collect(); }

public sealed record AppxPackage(string Name,string FullName,string Publisher,string Version);
public sealed record AppxPackageAssessment(AppxPackage Package, bool IsEssential, string Reason);
public sealed record AppxRemovalResult(string PackageFullName, bool Confirmed, bool Succeeded, string Message);
public sealed record ServiceSnapshot(string Name, string Status, string StartType, DateTimeOffset CapturedAt);
public sealed record ServiceOperationResult(ServiceSnapshot Before, ServiceSnapshot? After, bool Changed, string Message);
public sealed record NetworkAdapterInfo(string Name, string Description, bool IsUp, string Type, IReadOnlyList<string> Addresses, long SpeedBitsPerSecond);
public sealed record DnsServerInfo(string Adapter, IReadOnlyList<string> Servers);
public sealed record NetworkConnectivityResult(string Host, bool Reachable, long? RoundtripMs, string Detail);
public sealed record NetworkOptimizationReport(IReadOnlyList<NetworkAdapterInfo> Adapters, IReadOnlyList<DnsServerInfo> Dns, IReadOnlyList<NetworkConnectivityResult> Connectivity, DateTimeOffset CollectedAt);
public sealed record StorageCandidate(string Path, long SizeBytes, DateTime LastWriteUtc, string Reason);
public sealed record StorageDeletionResult(string Path, bool Confirmed, bool Deleted, string Message);
public sealed record InstallerPreview(string PackageId, string Arguments, bool Valid, string Message);
public sealed record InstallerResult(string PackageId, bool Confirmed, bool Preview, bool Succeeded, string Message);
