using System.ComponentModel.DataAnnotations;

namespace Backend.Tests.Ayudas;

/// <summary>Valida las DataAnnotations de un DTO y devuelve los campos con error.</summary>
public static class Validar
{
    public static List<string> Errores(object dto)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), resultados, validateAllProperties: true);
        return resultados.SelectMany(r => r.MemberNames).ToList();
    }
}
