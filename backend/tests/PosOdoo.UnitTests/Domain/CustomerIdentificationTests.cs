using PosOdoo.Domain.Common;
using PosOdoo.Domain.Customers;

namespace PosOdoo.UnitTests.Domain;

/// <summary>Validación de identificaciones de Ecuador (cédula, RUC y pasaporte).</summary>
public class CustomerIdentificationTests
{
    [Theory]
    [InlineData("1710034065")]
    [InlineData("0926687856")]
    [InlineData("1804567897")]
    public void Acepta_cedulas_validas(string cedula)
    {
        var id = CustomerIdentification.Create(IdentificationType.Cedula, cedula);
        Assert.Equal(cedula, id.Number);
        Assert.False(id.IsCompany);
    }

    [Theory]
    [InlineData("1710034064", "dígito verificador")]   // verificador incorrecto
    [InlineData("171003406", "10 dígitos")]            // corta
    [InlineData("17100340AB", "10 dígitos")]           // letras
    [InlineData("2610034065", "provincia")]            // provincia 26 no existe
    [InlineData("1770034065", "tercer dígito")]        // tercer dígito >= 6
    public void Rechaza_cedulas_invalidas(string cedula, string motivo)
    {
        var ex = Assert.Throws<DomainException>(() => CustomerIdentification.Create(IdentificationType.Cedula, cedula));
        Assert.Contains(motivo, ex.Message);
    }

    [Theory]
    [InlineData("1710034065001", false)] // persona natural
    [InlineData("1790011674001", true)]  // sociedad privada
    [InlineData("0990004196001", true)]  // sociedad privada
    [InlineData("1760001550001", true)]  // entidad pública
    [InlineData("9999999999999", false)] // Consumidor Final
    public void Acepta_RUC_validos(string ruc, bool esEmpresa)
    {
        var id = CustomerIdentification.Create(IdentificationType.Ruc, ruc);
        Assert.Equal(esEmpresa, id.IsCompany);
    }

    [Theory]
    [InlineData("1710034065000")] // establecimiento 000
    [InlineData("1790011675001")] // verificador de sociedad incorrecto
    [InlineData("1760001560001")] // verificador de entidad pública incorrecto
    [InlineData("17100340650")]   // longitud
    public void Rechaza_RUC_invalidos(string ruc) =>
        Assert.Throws<DomainException>(() => CustomerIdentification.Create(IdentificationType.Ruc, ruc));

    [Theory]
    [InlineData("A1234567")]
    [InlineData("pa98765")]
    public void Acepta_pasaportes_alfanumericos(string pasaporte) =>
        Assert.Equal(pasaporte.ToUpperInvariant(), CustomerIdentification.Create(IdentificationType.Pasaporte, pasaporte).Number);

    [Theory]
    [InlineData("1234")]
    [InlineData("AB-12345")]
    public void Rechaza_pasaportes_invalidos(string pasaporte) =>
        Assert.Throws<DomainException>(() => CustomerIdentification.Create(IdentificationType.Pasaporte, pasaporte));

    [Theory]
    [InlineData("1710034065", IdentificationType.Cedula)]
    [InlineData("1710034065001", IdentificationType.Ruc)]
    [InlineData("A1234567", IdentificationType.Pasaporte)]
    public void Detecta_el_tipo_por_el_formato(string numero, IdentificationType tipo) =>
        Assert.Equal(tipo, CustomerIdentification.DetectType(numero));
}
