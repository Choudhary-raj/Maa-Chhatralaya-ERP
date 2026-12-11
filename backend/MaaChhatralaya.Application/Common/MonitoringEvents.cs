using Microsoft.Extensions.Logging;

namespace MaaChhatralaya.Application.Common;

// Stable event names used by log-based alert rules and dashboards.
// Rename only together with the alert queries in DEPLOYMENT_GUIDE.md.
public static class MonitoringEvents
{
    public static readonly EventId ApplicationStarted = new(1000, "app.started");
    public static readonly EventId ApplicationStopping = new(1001, "app.stopping");
    public static readonly EventId StartupFailed = new(1002, "app.startup_failed");

    public static readonly EventId HttpRequestCompleted = new(1100, "http.request");
    public static readonly EventId UnhandledException = new(1101, "http.unhandled_exception");

    public static readonly EventId LoginFailed = new(1200, "security.login_failed");
    public static readonly EventId AccountLockedOut = new(1201, "security.account_locked");
    public static readonly EventId RateLimitRejected = new(1202, "security.rate_limited");

    public static readonly EventId DatabaseUnhealthy = new(1300, "health.database_unhealthy");

    public static readonly EventId EmailAccepted = new(1400, "email.accepted");
    public static readonly EventId EmailDeliveryFailed = new(1401, "email.delivery_failed");

    public static readonly EventId WorkerStarted = new(1500, "worker.started");
    public static readonly EventId WorkerCompleted = new(1501, "worker.completed");
    public static readonly EventId WorkerFailed = new(1502, "worker.failed");
    public static readonly EventId WorkersDisabled = new(1503, "worker.disabled");
    public static readonly EventId WorkersEnabled = new(1504, "worker.enabled");
}
