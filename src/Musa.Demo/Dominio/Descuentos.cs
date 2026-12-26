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

    /// <summary>
    /// Escena 26 · R15. Un PORCENTAJE no tiene moneda: el 5 % de 64,000 CLP es 3,200 CLP. Por eso, por defecto, el monto sale
    /// en la moneda del subtotal. Una regla con un umbral o un monto fijo SÍ tiene moneda y redefine este método.
    /// </summary>
    // Un método de interfaz CON cuerpo (C# 8): Regular, Premium y VIP lo heredan sin escribir nada.
    Resultado<Dinero> Calcular(Dinero subtotal) => Resultado<Dinero>.Ok(new Dinero(Calcular(subtotal.Monto), subtotal.Moneda));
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
    /// <summary>R15: el «2,000» era USD sin decirlo. Ahora lo dice, y otra moneda se agrega con <see cref="Umbral.Con"/>.</summary>
    public static readonly Umbral DesdeBase = Umbral.EnBase("Corporativo: 10 % desde", 2000m);
    private readonly Umbral _desde;

    // El constructor público no cambió (lo que ve DI y la escena 10); el umbral en otras monedas entra por la fábrica.
    // : this(DesdeBase): encadena con el constructor privado.
    public DescuentoCorporativo() : this(DesdeBase) { }
    private DescuentoCorporativo(Umbral desde) => _desde = desde;
    public static DescuentoCorporativo ConUmbral(Umbral desde) => new(desde);

    public int TipoClienteId => 3;
    public string Descripcion => "Corporativo: 10 % desde $2,000";

    /// <summary>Lo de siempre: un subtotal en la moneda base.</summary>
    // condición ? siVerdadero : siFalso
    public decimal Calcular(decimal subtotal) => subtotal >= _desde.Base ? Math.Round(subtotal * 0.10m, 2) : 0m;

    public Resultado<Dinero> Calcular(Dinero subtotal)
    {
        var desde = _desde.En(subtotal.Moneda); // sin umbral en esa moneda, falla con nombre
        if (!desde.Exito) return Resultado<Dinero>.Falla(desde.Error!);
        var monto = subtotal.Monto >= desde.Valor!.Monto ? Math.Round(subtotal.Monto * 0.10m, 2) : 0m;
        return Resultado<Dinero>.Ok(new Dinero(monto, subtotal.Moneda));
    }
}

/// <summary>Abierto/cerrado: VIP llegó después. Fue una clase nueva + una línea en el registro; nada existente cambió.</summary>
public sealed class DescuentoVip : IReglaDescuento
{
    public int TipoClienteId => 4;
    public string Descripcion => "VIP: 12 %";
    public decimal Calcular(decimal subtotal) => Math.Round(subtotal * 0.12m, 2);
}

// Anti-ejemplo a propósito: cumple la INTERFAZ (compila) pero no el CONTRATO. No se registra en ningún lado.
/// <summary>✗ Viola Liskov: compila, pero rompe el contrato (puede descontar más que el subtotal).</summary>
public sealed class PromoMalHecha : IReglaDescuento
{
    public int TipoClienteId => 4;
    public string Descripcion => "Promo ✗: $500 fijos";
    public decimal Calcular(decimal subtotal) => 500m;
}

// La calculadora RECIBE las reglas (no las crea con new): quien la arme decide cuáles existen.
/// <summary>Responsabilidad única: solo sabe ELEGIR la regla. Calcular es tarea de cada regla.</summary>
public sealed class CalculadoraDescuentos(IEnumerable<IReglaDescuento> reglas)
{
    // ToDictionary: de una lista a un diccionario por tipo de cliente. Si dos reglas comparten tipo, lanza.
    private readonly Dictionary<int, IReglaDescuento> _porTipo = reglas.ToDictionary(r => r.TipoClienteId);

    // TryGetValue busca sin lanzar; si no hay regla para ese tipo, se usa Regular (sin descuento).
    public IReglaDescuento ReglaPara(int tipoClienteId) =>
        _porTipo.TryGetValue(tipoClienteId, out var regla) ? regla : new DescuentoRegular();
}
