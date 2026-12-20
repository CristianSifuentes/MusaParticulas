// Dominio/Descuentos.cs · una regla por tipo de cliente (polimorfismo).
namespace Musa.Demo.Dominio;

// El contrato de Liskov va escrito: cualquier regla debe poder reemplazar a otra sin sorpresas.
/// <summary>
/// Interfaz = contrato de capacidad, sin estado ni código compartido.
/// Contrato (Liskov): 0 ≤ Calcular(subtotal) ≤ subtotal.
/// </summary>
public interface IReglaDescuento
{
    int TipoClienteId { get; }
    string Descripcion { get; }
    decimal Calcular(decimal subtotal);
}

// Una clase pequeña por regla. ": IReglaDescuento" = la implementa, y debe tener sus 3 miembros.
public sealed class DescuentoRegular : IReglaDescuento
{
    public int TipoClienteId => 1;
    public string Descripcion => "Regular: sin descuento";
    public decimal Calcular(decimal subtotal) => 0m; // la m hace el literal decimal (sin ella sería double)
}

public sealed class DescuentoPremium : IReglaDescuento
{
    public int TipoClienteId => 2;
    public string Descripcion => "Premium: 5 %";
    public decimal Calcular(decimal subtotal) => Math.Round(subtotal * 0.05m, 2); // redondeo a centavos
}

public sealed class DescuentoCorporativo : IReglaDescuento
{
    public int TipoClienteId => 3;
    public string Descripcion => "Corporativo: 10 % desde $2,000";
    // condición ? siVerdadero : siFalso
    public decimal Calcular(decimal subtotal) => subtotal >= 2000m ? Math.Round(subtotal * 0.10m, 2) : 0m;
}
