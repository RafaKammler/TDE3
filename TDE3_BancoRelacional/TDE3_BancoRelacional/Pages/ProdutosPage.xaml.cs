using System.Globalization;
using TDE3_BancoRelacional.Data;
using TDE3_BancoRelacional.Models;

namespace TDE3_BancoRelacional.Pages
{
    public partial class ProdutosPage : ContentPage
    {
        private readonly DatabaseService _db;
        private Produto? _selecionado;

        public ProdutosPage(DatabaseService db)
        {
            InitializeComponent();
            _db = db;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CarregarAsync();
        }

        private async Task CarregarAsync() => Lista.ItemsSource = await _db.GetProdutosAsync();

        private async void OnSalvarClicked(object? sender, EventArgs e)
        {
            var nome = NomeEntry.Text?.Trim() ?? "";
            var precoTxt = (PrecoEntry.Text ?? "").Trim().Replace(',', '.');

            string? erro = null;
            decimal preco = 0;
            int estoque = 0;

            if (nome.Length < 2) erro = "O nome deve ter pelo menos 2 caracteres.";
            else if (nome.Length > 100) erro = "O nome pode ter no máximo 100 caracteres.";
            else if (!decimal.TryParse(precoTxt, NumberStyles.Number, CultureInfo.InvariantCulture, out preco) || preco <= 0)
                erro = "Informe um preço válido maior que zero.";
            else if (!int.TryParse(EstoqueEntry.Text, out estoque) || estoque < 0)
                erro = "Informe um estoque válido (número inteiro, zero ou mais).";

            if (erro != null)
            {
                await DisplayAlertAsync("Validação", erro, "OK");
                return;
            }

            var produto = _selecionado ?? new Produto();
            produto.Nome = nome;
            produto.Preco = Math.Round(preco, 2);
            produto.Estoque = estoque;

            await _db.SalvarProdutoAsync(produto);
            Limpar();
            await CarregarAsync();
        }

        private async void OnExcluirClicked(object? sender, EventArgs e)
        {
            if (_selecionado == null)
            {
                await DisplayAlertAsync("Atenção", "Selecione um produto na lista.", "OK");
                return;
            }

            if (await _db.ProdutoEmUsoAsync(_selecionado.Id))
            {
                await DisplayAlertAsync("Não permitido", "Este produto já foi usado em compras.", "OK");
                return;
            }

            if (!await DisplayAlertAsync("Confirmar", $"Excluir {_selecionado.Nome}?", "Sim", "Não")) return;

            await _db.ExcluirProdutoAsync(_selecionado);
            Limpar();
            await CarregarAsync();
        }

        private void OnLimparClicked(object? sender, EventArgs e) => Limpar();

        private void OnSelecionado(object? sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is not Produto p) return;
            _selecionado = p;
            NomeEntry.Text = p.Nome;
            PrecoEntry.Text = p.Preco.ToString("0.00");
            EstoqueEntry.Text = p.Estoque.ToString();
            SalvarBtn.Text = "Atualizar";
        }

        private void Limpar()
        {
            _selecionado = null;
            Lista.SelectedItem = null;
            NomeEntry.Text = PrecoEntry.Text = EstoqueEntry.Text = "";
            SalvarBtn.Text = "Salvar";
        }
    }
}