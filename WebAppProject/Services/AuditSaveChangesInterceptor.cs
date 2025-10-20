using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Newtonsoft.Json;
using WebAppProject.Models;

namespace WebAppProject.Services
{
    public class AuditSaveChangesInterceptor : SaveChangesInterceptor
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly List<AuditLog> _pendingAuditLogs = new();
        private bool _savingAuditLogs = false; // Prevent recursion

        public AuditSaveChangesInterceptor(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
        {
            CaptureAuditLogs(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            CaptureAuditLogs(eventData.Context);
            return await base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        {
            SaveAuditLogs(eventData.Context);
            return base.SavedChanges(eventData, result);
        }

        public override async ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData,
            int result,
            CancellationToken cancellationToken = default)
        {
            await SaveAuditLogsAsync(eventData.Context, cancellationToken);
            return await base.SavedChangesAsync(eventData, result, cancellationToken);
        }

        private void CaptureAuditLogs(DbContext? context)
        {
            if (context == null || _savingAuditLogs) return;

            var entries = context.ChangeTracker.Entries()
                .Where(e => e.Entity is not AuditLog &&
                            (e.State == EntityState.Added ||
                             e.State == EntityState.Modified ||
                             e.State == EntityState.Deleted))
                .ToList();

            foreach (var entry in entries)
            {
                var audit = new AuditLog
                {
                    UserId = _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                              ?? "System",
                    Action = entry.State.ToString(),
                    TableName = entry.Metadata.GetTableName() ?? entry.Entity.GetType().Name,
                    RecordId = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue?.ToString() ?? "",
                    OldValues = (entry.State == EntityState.Modified || entry.State == EntityState.Deleted)
                        ? Serialize(entry.OriginalValues)
                        : "",
                    NewValues = (entry.State == EntityState.Added || entry.State == EntityState.Modified)
                        ? Serialize(entry.CurrentValues)
                        : "",
                    Timestamp = DateTime.UtcNow,
                    IpAddress = _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown"
                };

                _pendingAuditLogs.Add(audit);
            }
        }

        private void SaveAuditLogs(DbContext? context)
        {
            if (context == null || !_pendingAuditLogs.Any() || _savingAuditLogs) return;

            try
            {
                _savingAuditLogs = true;
                context.Set<AuditLog>().AddRange(_pendingAuditLogs);
                context.SaveChanges();
            }
            finally
            {
                _pendingAuditLogs.Clear();
                _savingAuditLogs = false;
            }
        }

        private async Task SaveAuditLogsAsync(DbContext? context, CancellationToken cancellationToken)
        {
            if (context == null || !_pendingAuditLogs.Any() || _savingAuditLogs) return;

            try
            {
                _savingAuditLogs = true;
                await context.Set<AuditLog>().AddRangeAsync(_pendingAuditLogs, cancellationToken);
                await context.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                _pendingAuditLogs.Clear();
                _savingAuditLogs = false;
            }
        }

        private string Serialize(PropertyValues? values)
        {
            if (values == null) return "";

            var dict = values.Properties.ToDictionary(p => p.Name, p => values[p]);
            return JsonConvert.SerializeObject(dict, new JsonSerializerSettings
            {
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore
            });
        }
    }
}
