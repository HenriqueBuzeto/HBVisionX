using System;
using System.Collections.Generic;
using System.Text.Json;
using OticaSaas.Application.DataMigrations.Customer.Abstractions;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Application.DataMigrations.Customer.Services;

public sealed class CustomerMigrationMapper : ICustomerMigrationMapper
{
    public OticaSaas.Domain.Entities.Customer Map(
        Func<string, string?> getStringVal,
        Guid tenantId,
        Guid branchId)
    {
        string? GetVal(params string[] candidates)
        {
            foreach (var cand in candidates)
            {
                var val = getStringVal(cand);
                if (val != null) return val;
            }
            return null;
        }

        var name = GetVal("nome", "name", "razao_social")?.Trim() ?? "Sem Nome";
        var cpfVal = GetVal("cpf", "documento", "document");
        var cnpjVal = GetVal("cnpj");
        var doc = !string.IsNullOrWhiteSpace(cpfVal) && cpfVal != "NULL" ? cpfVal : cnpjVal;

        var email = GetVal("email", "e_mail", "mail")?.Trim().ToLower();
        
        var phone = GetVal("telefone", "phone", "fone");
        var whatsapp = GetVal("celular", "whatsapp");

        if (phone != null) phone = System.Text.RegularExpressions.Regex.Replace(phone, @"\D", "");
        if (whatsapp != null) whatsapp = System.Text.RegularExpressions.Regex.Replace(whatsapp, @"\D", "");

        var rg = GetVal("rg");
        if (rg != null) rg = System.Text.RegularExpressions.Regex.Replace(rg, @"\D", "");

        var gender = GetVal("sexo", "gender")?.Trim();
        if (gender != null)
        {
            if (gender.StartsWith("M", StringComparison.OrdinalIgnoreCase)) gender = "Masculino";
            else if (gender.StartsWith("F", StringComparison.OrdinalIgnoreCase)) gender = "Feminino";
        }

        var birthStr = GetVal("nascimento", "birth_date", "birthdate");
        DateOnly? birthDate = null;
        if (birthStr != null && DateOnly.TryParse(birthStr, out var parsedBirth))
        {
            birthDate = parsedBirth;
        }

        var street = GetVal("endereco", "street")?.Trim();
        var number = GetVal("numero", "number")?.Trim();
        var complement = GetVal("complemento", "complement")?.Trim();
        var district = GetVal("bairro", "neighborhood")?.Trim();
        var city = GetVal("nome_cidade", "cidade", "city")?.Trim();
        var state = GetVal("nome_estado", "estado", "state")?.Trim();
        var zip = GetVal("cep", "zipcode", "zip")?.Trim();

        var addressObj = new
        {
            cep = zip,
            street = street,
            number = number,
            complement = complement,
            district = district,
            city = city,
            state = state
        };
        var addressJson = JsonSerializer.Serialize(addressObj);

        var obs1 = GetVal("obs", "observacao", "obs1")?.Trim();
        var obs2 = GetVal("obs2")?.Trim();
        var obs3 = GetVal("obs3")?.Trim();
        var obs4 = GetVal("obs4")?.Trim();
        var notesList = new List<string>();
        if (!string.IsNullOrWhiteSpace(obs1)) notesList.Add(obs1);
        if (!string.IsNullOrWhiteSpace(obs2)) notesList.Add(obs2);
        if (!string.IsNullOrWhiteSpace(obs3)) notesList.Add(obs3);
        if (!string.IsNullOrWhiteSpace(obs4)) notesList.Add(obs4);
        var notes = notesList.Count > 0 ? string.Join(" | ", notesList) : null;

        var customerType = "PF";
        var docClean = doc != null ? System.Text.RegularExpressions.Regex.Replace(doc, @"\D", "") : "";
        if (docClean.Length > 11)
        {
            customerType = "PJ";
        }

        return new OticaSaas.Domain.Entities.Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OriginBranchId = branchId,
            Name = name,
            Cpf = doc,
            Rg = rg,
            BirthDate = birthDate,
            Gender = gender,
            Email = email,
            Phone = phone,
            Whatsapp = whatsapp,
            Address = addressJson,
            Notes = notes,
            CustomerType = customerType,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
