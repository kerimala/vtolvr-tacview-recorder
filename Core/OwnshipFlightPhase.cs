namespace VTOLVRTacviewSPRecorder.Core;

/// <summary>
/// Establish a baseline, then confirm sustained changes in native ground
/// contact. Keep the first reading of a transition for the debrief message.
/// </summary>
internal struct OwnshipFlightPhase
{
    private const double BaselineSeconds = 1.0;
    private const double LandingSeconds = 0.3;
    private const double TakeoffSeconds = 0.75;
    private const double MaximumGapSeconds = 0.5;
    // Decimal sample times need a small allowance after subtraction.
    private const double TimeTolerance = 1e-9;

    private OwnshipTelemetry _candidate;
    private double _candidateSince;
    private double _lastObservation;
    private bool? _confirmedGround;

    public bool TryConfirm(double time, in OwnshipTelemetry sample, out OwnshipTelemetry transition)
    {
        transition = default;
        if (sample.ObjectId == 0 || !sample.OnGround.HasValue)
        {
            this = default;
            return false;
        }

        if (_candidate.ObjectId != sample.ObjectId ||
            time < _lastObservation || time - _lastObservation > MaximumGapSeconds + TimeTolerance)
        {
            _confirmedGround = null;
            _candidate = sample;
            _candidateSince = time;
        }
        else if (_candidate.OnGround != sample.OnGround)
        {
            _candidate = sample;
            _candidateSince = time;
        }
        _lastObservation = time;

        double duration = time - _candidateSince + TimeTolerance;
        if (!_confirmedGround.HasValue)
        {
            if (duration >= BaselineSeconds)
            {
                _confirmedGround = sample.OnGround;
            }
            return false;
        }

        double required = sample.OnGround.Value ? LandingSeconds : TakeoffSeconds;
        if (_confirmedGround == sample.OnGround || duration < required)
        {
            return false;
        }

        _confirmedGround = sample.OnGround;
        transition = _candidate;
        return true;
    }
}
