namespace Api.Facturacion.Models;

public class ProductoProcesado
{
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public DateTime FechaProcesado { get; set; }
}
