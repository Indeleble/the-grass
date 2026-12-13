using System;
using System.Collections.Generic;

namespace TheGrass.Presentation.Camera;

/// <summary>One defect of the camera data; the parameter is the key of data it is about.</summary>
public sealed record CameraSettingsError(string Parameter, string Message);

/// <summary>Rejects camera data that contradicts itself (camara-y-controles, start-up validation).</summary>
public static class CameraSettingsValidator
{
    public static IReadOnlyList<CameraSettingsError> Validate(CameraSettings settings, double mapSizeM) =>
        throw new NotImplementedException();
}
