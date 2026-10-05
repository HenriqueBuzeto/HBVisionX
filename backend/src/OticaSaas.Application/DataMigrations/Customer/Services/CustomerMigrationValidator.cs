using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Customer.Abstractions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Customer.Services;

public sealed class CustomerMigrationValidator : ICustomerMigrationValidator
{
    public CustomerValidationResult Validate(
        OticaSaas.Domain.Entities.Customer customer, 
        string sourcePrimaryKey,
        AppDbContext dbContext)
    {
        var errors = new List<CustomerValidationError>();

        // 1. Name is required
        if (string.IsNullOrWhiteSpace(customer.Name))
        {
            errors.Add(new CustomerValidationError(
                PropertyName: nameof(customer.Name),
                ErrorCode: "MIG-CUST-002",
                ErrorMessage: "O nome do cliente é obrigatório.",
                MaxLength: null,
                ActualLength: 0,
                OriginalValueMasked: "NULL",
                SuggestedAction: "Preencher nome padrão na origem ou no mapeamento."
            ));
        }

        // Read dynamic column limits from EF Core
        var entityType = dbContext.Model.FindEntityType(typeof(OticaSaas.Domain.Entities.Customer));
        
        int? GetMaxLen(string propertyName)
        {
            var property = entityType?.FindProperty(propertyName);
            return property?.GetMaxLength();
        }

        string? TruncateIfNeeded(string? value, string propertyName)
        {
            if (value == null) return null;
            var max = GetMaxLen(propertyName) ?? 255;
            if (propertyName == nameof(customer.Phone) || propertyName == nameof(customer.Whatsapp) || propertyName == nameof(customer.Rg) || propertyName == nameof(customer.Cpf))
            {
                if (max > 14) max = 14;
            }
            if (value.Length > max)
            {
                return value.Substring(0, max);
            }
            return value;
        }

        customer.Name = TruncateIfNeeded(customer.Name, nameof(customer.Name)) ?? "Sem Nome";
        customer.Phone = TruncateIfNeeded(customer.Phone, nameof(customer.Phone));
        customer.Whatsapp = TruncateIfNeeded(customer.Whatsapp, nameof(customer.Whatsapp));
        customer.Rg = TruncateIfNeeded(customer.Rg, nameof(customer.Rg));
        customer.Email = TruncateIfNeeded(customer.Email, nameof(customer.Email));

        // 2. Validate CPF / CNPJ
        var doc = customer.Cpf; // This contains the document (CPF or CNPJ)
        if (!string.IsNullOrWhiteSpace(doc) && doc != "NULL")
        {
            var docClean = Regex.Replace(doc, @"\D", "");
            
            // Try to pad if leading zeros were stripped, but ONLY if padding results in a valid document
            if (docClean.Length > 0 && docClean.Length < 11)
            {
                var paddedCpf = docClean.PadLeft(11, '0');
                if (IsValidCpf(paddedCpf))
                {
                    docClean = paddedCpf;
                    customer.Cpf = paddedCpf;
                }
            }
            else if (docClean.Length > 11 && docClean.Length < 14)
            {
                var paddedCnpj = docClean.PadLeft(14, '0');
                if (IsValidCnpj(paddedCnpj))
                {
                    docClean = paddedCnpj;
                    customer.Cpf = paddedCnpj;
                }
            }

            // Check validity
            bool isValidDoc = false;
            if (docClean.Length == 11)
            {
                isValidDoc = IsValidCpf(docClean);
            }
            else if (docClean.Length == 14)
            {
                isValidDoc = IsValidCnpj(docClean);
            }

            if (!isValidDoc)
            {
                customer.Cpf = null;
            }
        }
        else
        {
            customer.Cpf = null; // Clean empty document values to NULL
        }

        return new CustomerValidationResult(errors.Count == 0, errors);
    }

    private static bool IsValidCpf(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf)) return false;
        cpf = cpf.Trim().Replace(".", "").Replace("-", "");
        if (cpf.Length != 11) return false;

        if (new string(cpf[0], 11) == cpf) return false;

        var tempCpf = cpf.Substring(0, 9);
        var sum = 0;
        for (var i = 0; i < 9; i++)
            sum += int.Parse(tempCpf[i].ToString()) * (10 - i);
        var remainder = sum % 11;
        var digit1 = remainder < 2 ? 0 : 11 - remainder;
        tempCpf += digit1;

        sum = 0;
        for (var i = 0; i < 10; i++)
            sum += int.Parse(tempCpf[i].ToString()) * (11 - i);
        remainder = sum % 11;
        var digit2 = remainder < 2 ? 0 : 11 - remainder;
        tempCpf += digit2;

        return cpf.EndsWith(tempCpf.Substring(9));
    }

    private static bool IsValidCnpj(string cnpj)
    {
        if (string.IsNullOrWhiteSpace(cnpj)) return false;
        cnpj = cnpj.Trim().Replace(".", "").Replace("-", "").Replace("/", "");
        if (cnpj.Length != 14) return false;

        if (new string(cnpj[0], 14) == cnpj) return false;

        var multiplier1 = new int[] { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
        var multiplier2 = new int[] { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };

        var tempCnpj = cnpj.Substring(0, 12);
        var sum = 0;
        for (var i = 0; i < 12; i++)
            sum += int.Parse(tempCnpj[i].ToString()) * multiplier1[i];
        var remainder = (sum % 11);
        var digit1 = remainder < 2 ? 0 : 11 - remainder;
        tempCnpj += digit1;

        sum = 0;
        for (var i = 0; i < 13; i++)
            sum += int.Parse(tempCnpj[i].ToString()) * multiplier2[i];
        remainder = (sum % 11);
        var digit2 = remainder < 2 ? 0 : 11 - remainder;
        tempCnpj += digit2;

        return cnpj.EndsWith(tempCnpj.Substring(12));
    }
}
