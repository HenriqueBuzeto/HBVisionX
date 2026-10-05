using System;

namespace OticaSaas.Domain.Entities;

public class Prescription : AuditableEntity
{
    public Guid CustomerId { get; set; }
    public Guid DoctorId { get; set; }
    public DateTime ExamDate { get; set; }
    public DateTime? ExpiryDate { get; set; }

    // Right Eye (Olho Direito)
    public decimal? OdSpherical { get; set; }
    public decimal? OdCylinder { get; set; }
    public int? OdAxis { get; set; }
    public decimal? OdAddition { get; set; }
    public decimal? OdPrism { get; set; }

    // Left Eye (Olho Esquerdo)
    public decimal? OeSpherical { get; set; }
    public decimal? OeCylinder { get; set; }
    public int? OeAxis { get; set; }
    public decimal? OeAddition { get; set; }
    public decimal? OePrism { get; set; }

    // Pupillary Distance & Fitting Height
    public decimal? DnpOd { get; set; }
    public decimal? DnpOe { get; set; }
    public decimal? HeightOd { get; set; }
    public decimal? HeightOe { get; set; }

    public string? Notes { get; set; }

    public Customer? Customer { get; set; }
    public Doctor? Doctor { get; set; }

    public void Validate()
    {
        ValidateSpherical(OdSpherical, "Esférico OD");
        ValidateSpherical(OeSpherical, "Esférico OE");

        ValidateCylinder(OdCylinder, "Cilíndrico OD");
        ValidateCylinder(OeCylinder, "Cilíndrico OE");

        ValidateAxis(OdAxis, "Eixo OD");
        ValidateAxis(OeAxis, "Eixo OE");

        ValidateAddition(OdAddition, "Adição OD");
        ValidateAddition(OeAddition, "Adição OE");

        ValidateDnp(DnpOd, "DNP OD");
        ValidateDnp(DnpOe, "DNP OE");

        ValidateHeight(HeightOd, "Altura OD");
        ValidateHeight(HeightOe, "Altura OE");
    }

    private static void ValidateSpherical(decimal? value, string fieldName)
    {
        if (value.HasValue && (value.Value < -30.00m || value.Value > 30.00m))
        {
            throw new ArgumentException($"{fieldName} deve estar entre -30.00 e +30.00.");
        }
    }

    private static void ValidateCylinder(decimal? value, string fieldName)
    {
        if (value.HasValue && (value.Value < -10.00m || value.Value > 10.00m))
        {
            throw new ArgumentException($"{fieldName} deve estar entre -10.00 e +10.00.");
        }
    }

    private static void ValidateAxis(int? value, string fieldName)
    {
        if (value.HasValue && (value.Value < 0 || value.Value > 180))
        {
            throw new ArgumentException($"{fieldName} deve estar entre 0 e 180 graus.");
        }
    }

    private static void ValidateAddition(decimal? value, string fieldName)
    {
        if (value.HasValue && (value.Value < 0m || value.Value > 5.00m))
        {
            throw new ArgumentException($"{fieldName} deve estar entre 0.00 e +5.00.");
        }
    }

    private static void ValidateDnp(decimal? value, string fieldName)
    {
        if (value.HasValue && (value.Value < 20.0m || value.Value > 45.0m))
        {
            throw new ArgumentException($"{fieldName} deve estar entre 20.0 e 45.0 mm.");
        }
    }

    private static void ValidateHeight(decimal? value, string fieldName)
    {
        if (value.HasValue && (value.Value < 5.0m || value.Value > 45.0m))
        {
            throw new ArgumentException($"{fieldName} deve estar entre 5.0 e 45.0 mm.");
        }
    }
}
