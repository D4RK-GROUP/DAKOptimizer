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
