namespace DAKOptimizer.Core;
public enum RiskLevel { Safe, Caution, Danger }
public sealed record SystemSnapshot(string WindowsVersion,string Architecture,string Machine,int LogicalProcessors,double TotalMemoryGb,string PowerPlan,DateTime CollectedAt);
public sealed record TweakDefinition(string Id,string Name,string Description,string Category,RiskLevel Risk,bool Reversible);
public interface ISystemProbe { SystemSnapshot Collect(); }
