namespace TDE3_BancoRelacional.Models
{
    public class CompraResumo
    {
        public int Id { get; set; }
        public int ClienteId { get; set; }
        public string ClienteNome { get; set; } = "";
        public DateTime Data { get; set; }
        public decimal Total { get; set; }

        public string Descricao => $"#{Id} - {ClienteNome} - {Data:dd/MM/yyyy HH:mm} - {Total:C}";
    }
}