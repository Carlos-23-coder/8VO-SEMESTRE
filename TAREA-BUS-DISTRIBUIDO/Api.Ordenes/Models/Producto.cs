namespace Api.Ordenes.Models;

public class Producto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = default!;
    public int Cantidad { get; set; }
    public string Estado { get; set; } = "pendiente";
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaModificacion { get; set; }
}
