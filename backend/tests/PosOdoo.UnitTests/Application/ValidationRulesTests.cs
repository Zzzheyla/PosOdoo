using PosOdoo.Application.Dtos;
using PosOdoo.Application.Exceptions;
using PosOdoo.Application.UseCases.Login;
using PosOdoo.Application.Validation;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

/// <summary>Las mismas reglas que valida el frontend, repetidas en la API (nunca se confía solo en el navegador).</summary>
public class ValidationRulesTests
{
    static RegisterSaleDto Sale(decimal quantity = 1, decimal price = 10, SaleCustomerDto? customer = null, decimal? cash = null) =>
        new([new RegisterSaleLineDto(1, quantity, price)], 1, CashReceived: cash, Customer: customer);

    static IEnumerable<string> Messages(RegisterSaleDto dto) => new RegisterSaleValidator().Validate(dto).Select(e => e.Message);

    [Theory]
    [InlineData(0, "La cantidad debe ser mayor que cero.")]
    [InlineData(-1, "La cantidad debe ser mayor que cero.")]
    [InlineData(1.5, "La cantidad debe ser un número entero.")]
    [InlineData(10001, "La cantidad máxima por línea es 10 000.")]
    public void Cantidad_invalida_no_permite_guardar(decimal quantity, string message) =>
        Assert.Contains(message, Messages(Sale(quantity)));

    [Fact]
    public void Precio_negativo_se_rechaza_en_espanol() =>
        Assert.Contains("El precio no puede ser negativo.", Messages(Sale(price: -5)));

    [Fact]
    public void Efectivo_fuera_de_rango_se_rechaza() =>
        Assert.Contains("El efectivo recibido no puede superar $100 000.", Messages(Sale(cash: 100_001)));

    [Theory]
    [InlineData("Jo", "El nombre debe tener al menos 3 caracteres.")]
    [InlineData("Juan <script>", "El nombre solo admite letras, números, espacios y . , & ' - (al menos 3 letras).")]
    [InlineData("Juaaaan Pérez", "El nombre no puede repetir la misma letra 4 veces seguidas.")]
    public void Nombre_del_cliente_nuevo_se_valida(string name, string message) =>
        Assert.Contains(message, Messages(Sale(customer: new SaleCustomerDto("cedula", "0926687856", name, null))));

    [Theory]
    [InlineData("maria lopez@correo.com")]
    [InlineData("maria!@correo.com")]
    [InlineData("llllll@correo.com")]
    [InlineData("maria@correo")]
    public void Correo_del_cliente_con_formato_estricto(string email) =>
        Assert.Contains("El correo electrónico no tiene un formato válido, por ejemplo cliente@correo.com.",
            Messages(Sale(customer: new SaleCustomerDto("cedula", "0926687856", "María López", email))));

    [Fact]
    public void Cliente_valido_no_tiene_errores() =>
        Assert.Empty(Messages(Sale(customer: new SaleCustomerDto("ruc", "1790011674001", "Comercial Andina S.A.", "ventas@andina.ec"))));

    [Fact]
    public async Task Login_valida_cada_campo_por_separado()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(() =>
            new LoginInteractor(new FakeUserDirectory(), null!).Handle(new LoginDto("ana@", new string('x', 51))));

        Assert.Equal(["login", "password"], error.Errors.Select(e => e.PropertyName));
        Assert.Equal("Ingrese un correo válido, por ejemplo ana@empresa.com.", error.Errors[0].Message);
        Assert.Equal("La contraseña admite como máximo 50 caracteres.", error.Errors[1].Message);
    }
}
