using TDE3_BancoRelacional.Pages;

namespace TDE3_BancoRelacional
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute(nameof(ClientesPage), typeof(ClientesPage));
            Routing.RegisterRoute(nameof(ProdutosPage), typeof(ProdutosPage));
            Routing.RegisterRoute(nameof(CompraPage), typeof(CompraPage));
        }
    }
}