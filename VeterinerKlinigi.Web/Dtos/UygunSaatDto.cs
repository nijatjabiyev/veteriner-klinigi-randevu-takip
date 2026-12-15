namespace VeterinerKlinigi.Web.Dtos;

public class UygunSaatDto
{
    public int VeterinerId { get; set; }

    public int HizmetId { get; set; }

    public DateOnly Tarih { get; set; }

    public List<string> Saatler { get; set; } = new();
}
