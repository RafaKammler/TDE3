namespace TDE3_BancoRelacional.Models
{
    public class ItemCarrinho
    {
        public int ProdutoId { get; set; }
        public string ProdutoNome { get; set; } = "";
        public int Quantidade { get; set; }
        public decimal PrecoUnitario { get; set; }

        public decimal Subtotal => Quantidade * PrecoUnitario;
        public string Descricao => $"{ProdutoNome}  x{Quantidade}  =  {Subtotal:C}";
    }
}