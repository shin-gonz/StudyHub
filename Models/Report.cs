namespace StudyHub.Models;

public class Report
{
    public int ReportId { get; }
    public int ReporterId { get; }
    public string ReporterName { get; }
    public int TargetId { get; }
    public string TargetType { get; } // "Resource" or "Comment"
    public string TargetSummary { get; }
    public string Reason { get; }
    public string Status { get; private set; } // "Pending", "Resolved", "Dismissed"
    public DateTime DateReported { get; }

    public Report(int reportId, int reporterId, int targetId, string targetType, string reason,
                  string status = "Pending", DateTime? dateReported = null,
                  string reporterName = "Student", string targetSummary = "")
    {
        ReportId = reportId;
        ReporterId = reporterId;
        ReporterName = reporterName;
        TargetId = targetId;
        TargetType = targetType;
        TargetSummary = targetSummary;
        Reason = reason;
        Status = status;
        DateReported = dateReported ?? DateTime.Now;
    }

    public void MarkResolved() => Status = "Resolved";
    public void Dismiss() => Status = "Dismissed";
}