namespace VitaLink.Platform.API.ElderCare.Domain.Model.ValueObjects;

/// <summary>
///     Who is asking for the older adults. Decides which older adults they can see.
/// </summary>
public enum PatientViewer
{
    /// <summary>Sees the older adults assigned to them.</summary>
    CareProvider,

    /// <summary>Sees the older adults linked to them.</summary>
    FamilyCaregiver,

    /// <summary>Sees only their own record.</summary>
    OlderAdult
}
