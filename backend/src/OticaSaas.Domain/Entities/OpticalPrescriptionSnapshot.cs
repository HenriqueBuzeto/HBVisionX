using System;

namespace OticaSaas.Domain.Entities;

public class OpticalPrescriptionSnapshot
{
    public DateOnly? PrescriptionDate { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public string? PrescriberName { get; private set; }
    public string? PrescriberRegistration { get; private set; }
    public string? Notes { get; private set; }
    public Guid? SourcePrescriptionId { get; private set; }

    public OpticalEyePrescription RightEye { get; private set; }
    public OpticalEyePrescription LeftEye { get; private set; }

    protected OpticalPrescriptionSnapshot() 
    { 
        RightEye = null!;
        LeftEye = null!;
    } // EF Core

    public OpticalPrescriptionSnapshot(
        DateOnly? prescriptionDate,
        DateOnly? expiryDate,
        string? prescriberName,
        string? prescriberRegistration,
        string? notes,
        Guid? sourcePrescriptionId,
        OpticalEyePrescription rightEye,
        OpticalEyePrescription leftEye)
    {
        PrescriptionDate = prescriptionDate;
        ExpiryDate = expiryDate;
        PrescriberName = prescriberName;
        PrescriberRegistration = prescriberRegistration;
        Notes = notes;
        SourcePrescriptionId = sourcePrescriptionId;
        RightEye = rightEye ?? throw new ArgumentNullException(nameof(rightEye));
        LeftEye = leftEye ?? throw new ArgumentNullException(nameof(leftEye));
    }
}
