using PosOdoo.Application.Admin;
using PosOdoo.Application.Exceptions;
using PosOdoo.UnitTests.Fakes;

namespace PosOdoo.UnitTests.Application;

public class ProductAdminTests
{
    readonly FakeProductAdminGateway gateway = new();
    ProductAdminService Service(FakeCurrentUser? user = null) => new(gateway, user ?? FakeCurrentUser.Manager(6));
    static CreateProductRequest Valid() => new("Lapiz azul", "lap-01", "7861000000028", 1.25m, 1, 20);

    [Fact]
    public async Task Un_cajero_no_puede_crear_ni_ajustar()
    {
        var service = Service(FakeCurrentUser.Cashier(7));
        await Assert.ThrowsAsync<ForbiddenException>(() => service.Create(Valid()));
        await Assert.ThrowsAsync<ForbiddenException>(() => service.SetStock(1, new(5)));
        await Assert.ThrowsAsync<ForbiddenException>(() => service.Search("lap"));
        Assert.Empty(gateway.Calls);
    }

    [Fact]
    public async Task Crea_el_producto_con_codigo_en_mayusculas_y_stock_inicial()
    {
        int id = await Service().Create(Valid());

        Assert.Equal(2, id);
        Assert.Equal("create:Lapiz azul:LAP-01:7861000000028:1.25|stock:2:20", string.Join("|", gateway.Calls));
    }

    [Theory]
    [InlineData("Lapiz 2", "LAP-01", "7861000000028", 1.25, "name")]
    [InlineData("ab", "LAP-01", "7861000000028", 1.25, "name")]
    [InlineData("Lapiz azul", "", "7861000000028", 1.25, "code")]
    [InlineData("Lapiz azul", "CODIGO-MUY-LARGO", "7861000000028", 1.25, "code")]
    [InlineData("Lapiz azul", "LAP 01", "7861000000028", 1.25, "code")]
    [InlineData("Lapiz azul", "LAP-01", "78A", 1.25, "barcode")]
    [InlineData("Lapiz azul", "LAP-01", "7861000000028", 0, "price")]
    [InlineData("Lapiz azul", "LAP-01", "7861000000028", 1.255, "price")]
    [InlineData("Lapiz azul", "LAP-01", "7861000000028", 100001, "price")]
    public async Task Rechaza_datos_invalidos(string name, string code, string barcode, double price, string field)
    {
        var error = await Assert.ThrowsAsync<ValidationException>(() =>
            Service().Create(new(name, code, barcode, (decimal)price, 1, 5)));

        Assert.Contains(field, error.Errors.Select(e => e.PropertyName).ToList());
        Assert.Empty(gateway.Calls);
    }

    [Fact]
    public async Task Rechaza_codigo_o_barras_repetidos_y_categoria_inexistente()
    {
        var service = Service();
        await Assert.ThrowsAsync<ValidationException>(() => service.Create(Valid() with { Code = "prod-001" }));
        await Assert.ThrowsAsync<ValidationException>(() => service.Create(Valid() with { Barcode = "7861000000011" }));
        await Assert.ThrowsAsync<ValidationException>(() => service.Create(Valid() with { CategoryId = 99 }));
        Assert.Empty(gateway.Calls);
    }

    [Fact]
    public async Task Edita_un_producto_sin_chocar_con_su_propio_codigo()
    {
        var product = await Service().Update(1, new("Cuaderno azul", "prod-001", "7861000000011", 2.5m, 1));

        Assert.Equal("update:1:Cuaderno azul:PROD-001:7861000000011", string.Join("|", gateway.Calls));
        Assert.Equal(1, product.Id);
    }

    [Fact]
    public async Task Al_editar_rechaza_datos_invalidos_codigos_de_otro_producto_y_productos_inexistentes()
    {
        var service = Service();
        await Assert.ThrowsAsync<ValidationException>(() => service.Update(1, new("Cuaderno 2", "X", null, 1m, null)));
        await Assert.ThrowsAsync<ValidationException>(() => service.Update(2, new("Cuaderno", "PROD-001", null, 1m, null)));
        await Assert.ThrowsAsync<NotFoundException>(() => service.Update(99, new("Cuaderno", "X", null, 1m, null)));
        await Assert.ThrowsAsync<ForbiddenException>(() => Service(FakeCurrentUser.Cashier(7)).Update(1, new("Cuaderno", "X", null, 1m, null)));
        Assert.Empty(gateway.Calls);
    }

    [Fact]
    public async Task Elimina_un_producto_y_traduce_el_rechazo_de_Odoo()
    {
        await Service().Delete(1);
        Assert.Equal("delete:1", string.Join("|", gateway.Calls));

        await Assert.ThrowsAsync<NotFoundException>(() => Service().Delete(99));
        gateway.RejectDelete = true;
        await Assert.ThrowsAsync<ValidationException>(() => Service().Delete(1));
        await Assert.ThrowsAsync<ForbiddenException>(() => Service(FakeCurrentUser.Cashier(7)).Delete(1));
    }

    [Fact]
    public async Task Ajusta_el_stock_y_valida_la_cantidad_y_el_producto()
    {
        var service = Service();
        var product = await service.SetStock(1, new(25));
        Assert.Equal(25m, product.Stock);

        await Assert.ThrowsAsync<ValidationException>(() => service.SetStock(1, new(-1)));
        await Assert.ThrowsAsync<ValidationException>(() => service.SetStock(1, new(null)));
        await Assert.ThrowsAsync<NotFoundException>(() => service.SetStock(99, new(3)));
    }

    [Fact]
    public async Task Sin_texto_lista_los_primeros_productos_y_recorta_los_espacios()
    {
        await Service().Search(null);
        await Service().Search(" la ");
        await Assert.ThrowsAsync<ValidationException>(() => Service().Search(new string('a', 61)));
        Assert.Equal("search:|search:la", string.Join("|", gateway.Calls));
    }
}
