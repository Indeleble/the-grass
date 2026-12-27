using System;
using TheGrass.Simulation.Preview;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// What one query of the preview answered, for the plan and version it was asked about and the step of the capture
/// it read. A failed query has no evaluation and no fingerprint: its validity is unknown (tools rule 11).
/// </summary>
public sealed record PreviewResult
{
    private PreviewResult(
        string planId,
        long version,
        long captureStep,
        PlanEvaluation? evaluation,
        PlanFingerprint fingerprint,
        string? error)
    {
        PlanId = planId;
        Version = version;
        CaptureStep = captureStep;
        Evaluation = evaluation;
        Fingerprint = fingerprint;
        Error = error;
    }

    public string PlanId { get; }

    public long Version { get; }

    public long CaptureStep { get; }

    /// <summary>Null when the query failed.</summary>
    public PlanEvaluation? Evaluation { get; }

    /// <summary>The missing fingerprint when the query failed.</summary>
    public PlanFingerprint Fingerprint { get; }

    /// <summary>The message of the failure; null when the query was correct.</summary>
    public string? Error { get; }

    public bool Succeeded => Error is null;

    /// <summary>The same answer for a later version of the plan that asks for the same work.</summary>
    public PreviewResult ForVersion(long version) =>
        new(PlanId, version, CaptureStep, Evaluation, Fingerprint, Error);

    public static PreviewResult Success(string planId, long version, long captureStep, PlanEvaluation evaluation)
    {
        ArgumentNullException.ThrowIfNull(evaluation);
        return new PreviewResult(planId, version, captureStep, evaluation, evaluation.Fingerprint(), error: null);
    }

    public static PreviewResult Failure(string planId, long version, long captureStep, string error)
    {
        ArgumentException.ThrowIfNullOrEmpty(error);
        return new PreviewResult(planId, version, captureStep, null, default, error);
    }
}
