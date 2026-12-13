using System;
using System.Collections.Generic;
using System.Linq;
using MySql.Data.MySqlClient;
using StudyHub.Database;
using StudyHub.Models;

namespace StudyHub.Services;

public class ModerationService
{
    private readonly ResourceService _resourceService;
    private readonly CommentService _commentService;

    public ModerationService(ResourceService resourceService, CommentService commentService)
    {
        _resourceService = resourceService;
        _commentService = commentService;
    }

    public void SubmitReport(int reporterId, int targetId, string targetType, string reason, string targetSummary = "")
    {
        using var conn = DbConnectionFactory.GetConnection();
        string sql = @"INSERT INTO reports (reporter_id, target_id, target_type, target_snapshot, reason)
                       VALUES (@repId, @tId, @tType, @snap, @reason)";
        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@repId", reporterId);
        cmd.Parameters.AddWithValue("@tId", targetId);
        cmd.Parameters.AddWithValue("@tType", targetType);
        cmd.Parameters.AddWithValue(
            "@snap",
            string.IsNullOrWhiteSpace(targetSummary) ? DBNull.Value : targetSummary.Trim());
        cmd.Parameters.AddWithValue("@reason", reason.Trim());
        cmd.ExecuteNonQuery();
    }

    public List<Report> GetAllReports()
    {
        var list = new List<Report>();
        using var conn = DbConnectionFactory.GetConnection();
        string sql = @"
            SELECT rep.*, u.full_name AS reporter_name,
                   COALESCE(
                       NULLIF(TRIM(rep.target_snapshot), ''),
                       CASE
                           WHEN rep.target_type = 'Resource' THEN (SELECT title FROM resources WHERE resource_id = rep.target_id)
                           WHEN rep.target_type = 'Comment' THEN (SELECT content FROM comments WHERE comment_id = rep.target_id)
                       END,
                       CONCAT(rep.target_type, ' #', rep.target_id)
                   ) AS target_summary
            FROM reports rep
            INNER JOIN users u ON rep.reporter_id = u.user_id
            ORDER BY FIELD(rep.status, 'Pending', 'Resolved', 'Dismissed'), rep.date_reported DESC";
        using var cmd = new MySqlCommand(sql, conn);
        using var reader = cmd.ExecuteReader();
        int summaryOrdinal = reader.GetOrdinal("target_summary");

        while (reader.Read())
        {
            string summary = reader.IsDBNull(summaryOrdinal)
                ? $"{reader.GetString("target_type")} #{reader.GetInt32("target_id")}"
                : reader.GetString(summaryOrdinal);

            list.Add(new Report(
                reader.GetInt32("report_id"),
                reader.GetInt32("reporter_id"),
                reader.GetInt32("target_id"),
                reader.GetString("target_type"),
                reader.GetString("reason"),
                reader.GetString("status"),
                reader.GetDateTime("date_reported"),
                reader.GetString("reporter_name"),
                summary
            ));
        }
        return list;
    }

    public List<Report> GetPendingReports() =>
        GetAllReports().Where(r => r.Status == "Pending").ToList();

    public bool DismissReport(int reportId)
    {
        using var conn = DbConnectionFactory.GetConnection();
        using var cmd = new MySqlCommand("UPDATE reports SET status = 'Dismissed' WHERE report_id = @id", conn);
        cmd.Parameters.AddWithValue("@id", reportId);
        return cmd.ExecuteNonQuery() > 0;
    }

    public bool RemoveReportedResource(int reportId)
    {
        var report = GetPendingReports().FirstOrDefault(r => r.ReportId == reportId && r.TargetType == "Resource");
        if (report == null) return false;
        _resourceService.DeleteResource(report.TargetId);
        MarkReportResolved(reportId);
        return true;
    }

    public bool RemoveReportedComment(int reportId)
    {
        var report = GetPendingReports().FirstOrDefault(r => r.ReportId == reportId && r.TargetType == "Comment");
        if (report == null) return false;
        _commentService.DeleteComment(report.TargetId);
        MarkReportResolved(reportId);
        return true;
    }

    private void MarkReportResolved(int reportId)
    {
        using var conn = DbConnectionFactory.GetConnection();
        using var cmd = new MySqlCommand("UPDATE reports SET status = 'Resolved' WHERE report_id = @id", conn);
        cmd.Parameters.AddWithValue("@id", reportId);
        cmd.ExecuteNonQuery();
    }
}